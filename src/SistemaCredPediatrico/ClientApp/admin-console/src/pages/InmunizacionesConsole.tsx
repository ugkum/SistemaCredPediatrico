import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { seguimientoApi } from '../api/seguimientoClient';
import { MetricStrip } from '../components/MetricStrip';
import { PaginacionBar } from '../components/PaginacionBar';
import { Toast } from '../components/Toast';
import { WhatsAppShareMenu } from '../components/WhatsAppShareMenu';
import type {
  SeguimientoColumna,
  SeguimientoFila,
  SeguimientoModuloContexto,
  SeguimientoModuloPagina
} from '../types';
import { alcanceLabel, periodoLabel, reporteSeguimientoModulo } from '../utils/reporteBuilders';
import { SeguimientoModuloConsole } from './SeguimientoModuloConsole';

const MESES = [
  'Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio',
  'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'
];

const TAB_MONITOREO = 'monitoreo';

type VistaVacunas = 'monitoreo' | 'edad';

export function InmunizacionesConsole() {
  const [vista, setVista] = useState<VistaVacunas>('monitoreo');

  if (vista === 'edad') {
    return (
      <div>
        <VistaToggle vista={vista} onChange={setVista} />
        <SeguimientoModuloConsole
          modulo="vacunas"
          titulo="Inmunizaciones"
          subtitulo="Esquema por grupo etario COQUITO"
          icon="fas fa-syringe"
          accent="teal"
          leyenda="Celdas verdes = dosis aplicada. Lote ACT en esquema pediátrico MINSA."
        />
      </div>
    );
  }

  return (
    <div>
      <VistaToggle vista={vista} onChange={setVista} />
      <InmunizacionesMonitoreoView />
    </div>
  );
}

function VistaToggle({ vista, onChange }: { vista: VistaVacunas; onChange: (v: VistaVacunas) => void }) {
  return (
    <div className="cred-shell pb-0">
      <div className="flex gap-1 rounded-lg border border-slate-200 bg-white p-1 shadow-sm">
        <button
          type="button"
          className={`rounded-md px-3 py-1 text-[11px] font-medium ${vista === 'monitoreo' ? 'bg-teal-600 text-white' : 'text-slate-600 hover:bg-slate-50'}`}
          onClick={() => onChange('monitoreo')}
        >
          Monitoreo matriz
        </button>
        <button
          type="button"
          className={`rounded-md px-3 py-1 text-[11px] font-medium ${vista === 'edad' ? 'bg-teal-600 text-white' : 'text-slate-600 hover:bg-slate-50'}`}
          onClick={() => onChange('edad')}
        >
          Por grupo etario
        </button>
      </div>
    </div>
  );
}

function InmunizacionesMonitoreoView() {
  const hoy = new Date();
  const periodoInicializado = useRef(false);
  const [ctx, setCtx] = useState<SeguimientoModuloContexto | null>(null);
  const [pagina, setPagina] = useState(1);
  const [data, setData] = useState<SeguimientoModuloPagina | null>(null);
  const [loading, setLoading] = useState(false);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);

  const [draft, setDraft] = useState({
    anio: hoy.getFullYear(),
    mes: hoy.getMonth() + 1,
    dia: undefined as number | undefined,
    busqueda: '',
    filtroMicro: undefined as number | undefined,
    filtroIpress: undefined as number | undefined
  });
  const [applied, setApplied] = useState(draft);

  const cargarContexto = useCallback(async () => {
    try {
      const res = await seguimientoApi.contexto('vacunas', {
        tab: TAB_MONITOREO,
        filtroMicro: draft.filtroMicro,
        filtroIpress: draft.filtroIpress
      });
      setCtx(res);
      if (!periodoInicializado.current) {
        periodoInicializado.current = true;
        setDraft((d) => ({ ...d, anio: res.anioDefault, mes: res.mesDefault }));
        setApplied((a) => ({ ...a, anio: res.anioDefault, mes: res.mesDefault }));
      }
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error al cargar contexto' });
    }
  }, [draft.filtroMicro, draft.filtroIpress]);

  useEffect(() => {
    cargarContexto();
  }, [cargarContexto]);

  const cargar = useCallback(async () => {
    setLoading(true);
    try {
      const res = await seguimientoApi.listar('vacunas', {
        anio: applied.anio,
        mes: applied.mes,
        dia: applied.dia,
        tab: TAB_MONITOREO,
        q: applied.busqueda || undefined,
        pagina,
        tamano: 40,
        filtroMicro: applied.filtroMicro,
        filtroIpress: applied.filtroIpress
      });
      setData(res);
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error al cargar' });
    } finally {
      setLoading(false);
    }
  }, [applied, pagina]);

  useEffect(() => {
    if (ctx) cargar();
  }, [cargar, ctx]);

  const columnas = data?.columnas ?? ctx?.columnas ?? [];
  const grupos = useMemo(() => agruparColumnas(columnas), [columnas]);
  const resumenMap = useMemo(
    () => new Map((data?.resumenColumnas ?? []).map((r) => [r.clave, r.total])),
    [data?.resumenColumnas]
  );

  const mostrarMicro = ctx?.rol === 'JefeRed' && (ctx.microredes?.length ?? 0) > 0;
  const mostrarIpress =
    (ctx?.rol === 'JefeRed' || ctx?.rol === 'JefeMicrored') && (ctx?.ipress?.length ?? 0) > 0;

  const diasMes = useMemo(
    () => new Date(draft.anio, draft.mes, 0).getDate(),
    [draft.anio, draft.mes]
  );

  const aplicar = () => {
    setApplied({ ...draft });
    setPagina(1);
  };

  const exportar = () => {
    window.location.href = seguimientoApi.urlExportar('vacunas', {
      anio: applied.anio,
      mes: applied.mes,
      dia: applied.dia,
      tab: TAB_MONITOREO,
      q: applied.busqueda || undefined,
      filtroMicro: applied.filtroMicro,
      filtroIpress: applied.filtroIpress
    });
  };

  const alcance = alcanceLabel({
    alcanceTexto: ctx?.alcanceTexto,
    microredes: ctx?.microredes,
    ipress: ctx?.ipress,
    filtroMicro: applied.filtroMicro,
    filtroIpress: applied.filtroIpress
  });

  const opcionesWhatsApp = useMemo(
    () => [
      {
        id: 'vacunas',
        label: 'Compartir matriz vacunas',
        disabled: !data?.total,
        getReport: () =>
          reporteSeguimientoModulo({
            tituloModulo: 'Inmunizaciones — monitoreo',
            alcance,
            periodo: periodoLabel(applied.anio, applied.mes, applied.dia),
            tabLabel: 'Monitoreo',
            total: data?.total ?? 0,
            conteosTabs: (data?.conteosTabs ?? ctx?.tabs ?? []).map((t) => ({
              etiqueta: t.etiqueta,
              cantidad: t.cantidad
            })),
            filas: data?.items ?? []
          })
      }
    ],
    [data, alcance, applied]
  );

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <p className="text-sm font-bold text-slate-800">
              <i className="fas fa-syringe mr-1 text-teal-600" />
              Inmunizaciones — Monitoreo
            </p>
            <p className="mt-0.5 text-[11px] text-slate-500">
              Matriz estilo Power BI · Lote ACT · {ctx?.alcanceTexto ?? '…'}
            </p>
          </div>
          <div className="flex flex-wrap gap-1.5">
            <WhatsAppShareMenu options={opcionesWhatsApp} disabled={loading} />
            <button type="button" className="cred-btn-success text-[11px]" onClick={exportar}>
              <i className="fas fa-file-excel" /> Excel
            </button>
          </div>
        </div>
      </div>

      <MetricStrip
        items={[
          { label: 'Niños', value: loading ? '…' : (data?.total ?? 0) },
          { label: 'Registros HIS', value: loading ? '…' : (data?.totalNominal ?? 0) },
          { label: 'Periodo', value: `${MESES[(applied.mes || 1) - 1]?.slice(0, 3) ?? ''} ${applied.anio}` },
          { label: 'Columnas', value: columnas.length }
        ]}
      />

      <div className="cred-panel cred-panel-pad space-y-3">
        <div className="flex flex-wrap items-end gap-2 rounded-lg border border-slate-100 bg-gradient-to-r from-slate-50 to-teal-50/40 p-2">
          <label className="text-[10px] text-slate-500">
            Buscar
            <input
              type="search"
              placeholder="DNI o nombre"
              className="field-input mt-0.5 w-36"
              value={draft.busqueda}
              onKeyDown={(e) => e.key === 'Enter' && (e.preventDefault(), aplicar())}
              onChange={(e) => setDraft((d) => ({ ...d, busqueda: e.target.value }))}
            />
          </label>
          {mostrarMicro && (
            <label className="text-[10px] text-slate-500">
              Microred
              <select
                className="field-input mt-0.5 min-w-[130px]"
                value={draft.filtroMicro ?? ''}
                onChange={(e) => {
                  const v = e.target.value ? Number(e.target.value) : undefined;
                  setDraft((d) => ({ ...d, filtroMicro: v, filtroIpress: undefined }));
                }}
              >
                <option value="">Todas</option>
                {ctx!.microredes.map((m) => (
                  <option key={m.id} value={m.id}>{m.nombre}</option>
                ))}
              </select>
            </label>
          )}
          {mostrarIpress && (
            <label className="text-[10px] text-slate-500">
              Establecimiento
              <select
                className="field-input mt-0.5 min-w-[160px]"
                value={draft.filtroIpress ?? ''}
                onChange={(e) =>
                  setDraft((d) => ({
                    ...d,
                    filtroIpress: e.target.value ? Number(e.target.value) : undefined
                  }))
                }
              >
                <option value="">Todos</option>
                {ctx!.ipress.map((i) => (
                  <option key={i.id} value={i.id}>{i.nombre}</option>
                ))}
              </select>
            </label>
          )}
          {ctx?.mostrarFiltrosFecha !== false && (
            <>
              <label className="text-[10px] text-slate-500">
                Año
            <select
              className="field-input mt-0.5 w-16"
              value={draft.anio}
              onChange={(e) => setDraft((d) => ({ ...d, anio: Number(e.target.value) }))}
            >
              {Array.from({ length: 4 }, (_, i) => hoy.getFullYear() - i).map((y) => (
                <option key={y} value={y}>{y}</option>
              ))}
            </select>
          </label>
          <label className="text-[10px] text-slate-500">
            Mes
            <select
              className="field-input mt-0.5"
              value={draft.mes}
              onChange={(e) => setDraft((d) => ({ ...d, mes: Number(e.target.value), dia: undefined }))}
            >
              {MESES.map((n, i) => (
                <option key={n} value={i + 1}>{n}</option>
              ))}
            </select>
          </label>
          <label className="text-[10px] text-slate-500">
            Día
            <select
              className="field-input mt-0.5 w-14"
              value={draft.dia ?? ''}
              onChange={(e) =>
                setDraft((d) => ({ ...d, dia: e.target.value ? Number(e.target.value) : undefined }))
              }
            >
              <option value="">—</option>
              {Array.from({ length: diasMes }, (_, i) => i + 1).map((d) => (
                <option key={d} value={d}>{d}</option>
              ))}
            </select>
              </label>
            </>
          )}
          <button type="button" className="cred-btn-primary text-[11px]" disabled={loading} onClick={aplicar}>
            {loading ? '…' : 'Aplicar'}
          </button>
        </div>

        {grupos.length > 0 && (
          <div className="overflow-x-auto rounded-lg border border-slate-200 bg-slate-800 text-white">
            <table className="min-w-full text-[10px]">
              <thead>
                <tr className="border-b border-slate-600">
                  <th colSpan={7} className="px-2 py-1 text-left font-medium text-slate-300">
                    Resumen del periodo (conteo por vacuna × lab)
                  </th>
                  {grupos.map((g) => (
                    <th key={g.grupo} colSpan={g.cols.length} className="border-l border-slate-600 px-1 py-1 text-center text-[9px] font-semibold uppercase tracking-wide">
                      {g.grupo}
                    </th>
                  ))}
                </tr>
                <tr className="bg-slate-700/80">
                  <th colSpan={7} />
                  {columnas.map((c) => (
                    <th key={c.clave} className="px-1 py-1 text-center tabular-nums font-bold">
                      {resumenMap.get(c.clave) ?? 0}
                    </th>
                  ))}
                </tr>
              </thead>
            </table>
          </div>
        )}

        <div className="cred-scroll rounded-lg border border-slate-200 shadow-inner" style={{ maxHeight: 'min(68vh, 640px)' }}>
          <table className="cred-table min-w-max text-[10px]">
            <thead className="sticky top-0 z-20 bg-white shadow-sm">
              <tr>
                <th rowSpan={2} className="sticky left-0 z-30 bg-slate-50 px-2">DNI</th>
                <th rowSpan={2} className="sticky left-[5.5rem] z-30 bg-slate-50 px-1">HC</th>
                <th rowSpan={2} className="sticky left-[7.5rem] z-30 min-w-[10rem] bg-slate-50 px-2 text-left">
                  Apellidos y nombres
                </th>
                <th rowSpan={2} className="bg-slate-50">F.Nac</th>
                <th colSpan={3} className="bg-slate-50 text-center">Edad</th>
                <th rowSpan={2} className="max-w-[7rem] bg-slate-50">IPRESS</th>
                {grupos.map((g) => (
                  <th
                    key={g.grupo}
                    colSpan={g.cols.length}
                    className="border-l border-teal-100 bg-teal-50/80 px-1 text-center text-[9px] font-bold uppercase text-teal-900"
                  >
                    {g.grupo}
                  </th>
                ))}
              </tr>
              <tr>
                <th className="bg-slate-50 text-center">A</th>
                <th className="bg-slate-50 text-center">M</th>
                <th className="bg-slate-50 text-center">D</th>
                {columnas.map((c) => (
                  <th key={c.clave} className="border-l border-slate-100 bg-slate-50 px-1 text-center font-medium">
                    {c.etiqueta}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {!data?.items.length && (
                <tr>
                  <td colSpan={8 + columnas.length} className="py-16 text-center text-slate-400">
                    {loading ? 'Cargando matriz…' : 'Sin datos — importe nominal HIS y pulse Aplicar'}
                  </td>
                </tr>
              )}
              {data?.items.map((f) => (
                <FilaVacuna key={f.idPacienteHis} fila={f} columnas={columnas.map((c) => c.clave)} />
              ))}
            </tbody>
          </table>
        </div>

        {data && data.total > 0 && (
          <PaginacionBar pagina={pagina} total={data.total} tamano={data.tamano} onChange={setPagina} />
        )}

        <p className="text-[10px] text-slate-400">
          Celdas verdes = fecha de aplicación (Fecha_Atención). Solo lote ACT en esquema pediátrico.
          Basado en pestaña VACUNAS de DATA_ETL / Power BI.
        </p>
      </div>
    </div>
  );
}

function FilaVacuna({ fila, columnas }: { fila: SeguimientoFila; columnas: string[] }) {
  const fnac = fila.fechaNacimiento
    ? new Date(fila.fechaNacimiento + 'T12:00:00').toLocaleDateString('es-PE', { day: '2-digit', month: 'short', year: '2-digit' })
    : '—';

  return (
    <tr className="border-t border-slate-100 hover:bg-teal-50/30">
      <td className="sticky left-0 z-10 bg-white px-2 tabular-nums">{fila.dni ?? '—'}</td>
      <td className="sticky left-[5.5rem] z-10 bg-white px-1 tabular-nums">{fila.historiaClinica ?? '—'}</td>
      <td className="sticky left-[7.5rem] z-10 max-w-[10rem] truncate bg-white px-2 font-medium" title={fila.nombreCompleto}>
        {fila.nombreCompleto}
      </td>
      <td className="whitespace-nowrap tabular-nums text-slate-600">{fnac}</td>
      <td className="text-center tabular-nums">{fila.edadAnios ?? '—'}</td>
      <td className="text-center tabular-nums">{fila.edadMeses ?? '—'}</td>
      <td className="text-center tabular-nums">{fila.edadDias ?? '—'}</td>
      <td className="max-w-[7rem] truncate text-slate-500" title={fila.ipress}>{fila.ipress ?? '—'}</td>
      {columnas.map((clave) => {
        const c = fila.celdas[clave];
        return (
          <td key={clave} className="border-l border-slate-50 p-0.5 text-center">
            {c?.realizado ? (
              <span
                className="inline-block min-w-[3.2rem] rounded px-0.5 py-0.5 text-[9px] font-medium tabular-nums"
                style={{ backgroundColor: 'rgba(16, 185, 129, 0.18)', color: '#047857' }}
                title={c.fecha ? `Aplicada: ${c.fecha}` : c.valor ?? ''}
              >
                {c.valor ?? '✓'}
              </span>
            ) : (
              <span className="text-slate-200">·</span>
            )}
          </td>
        );
      })}
    </tr>
  );
}

function agruparColumnas(cols: SeguimientoColumna[]) {
  const map = new Map<string, SeguimientoColumna[]>();
  for (const c of cols) {
    const g = c.grupo ?? 'Vacuna';
    if (!map.has(g)) map.set(g, []);
    map.get(g)!.push(c);
  }
  return Array.from(map.entries()).map(([grupo, colsGrupo]) => ({ grupo, cols: colsGrupo }));
}

export function AnemiaConsole() {
  return (
    <SeguimientoModuloConsole
      modulo="anemia"
      titulo="Anemia"
      subtitulo="Tamizaje Hb y tratamiento · COQUITO"
      icon="fas fa-droplet"
      accent="rose"
      leyenda="Verde = Hb registrada en edad COQUITO (6, 9, 12, 15, 18, 21, 24–36M). Incluye D509 y D649."
    />
  );
}

export function SuplementacionConsole() {
  return (
    <SeguimientoModuloConsole
      modulo="suplementacion"
      titulo="Suplementación"
      subtitulo="SF / PO / TA / Vitamina A · COQUITO"
      icon="fas fa-capsules"
      accent="amber"
      leyenda="Verde = entrega registrada. Ámbar = s/LAB (falta Valor_Lab en HIS). VA1 a 6M, VA2 a 12M."
    />
  );
}
