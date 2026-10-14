import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { seguimientoApi, type SeguimientoModulo } from '../api/seguimientoClient';
import { MetricStrip } from '../components/MetricStrip';
import { PaginacionBar } from '../components/PaginacionBar';
import { TabBar } from '../components/TabBar';
import { Toast } from '../components/Toast';
import { WhatsAppShareMenu } from '../components/WhatsAppShareMenu';
import type { SeguimientoFila, SeguimientoModuloContexto, SeguimientoModuloPagina } from '../types';
import { alcanceLabel, periodoLabel, reporteSeguimientoModulo } from '../utils/reporteBuilders';

const MESES = [
  'Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio',
  'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'
];

interface FiltrosSeguimiento {
  anio: number;
  mes: number;
  dia?: number;
  busqueda: string;
  filtroMicro?: number;
  filtroIpress?: number;
}

export interface SeguimientoModuloProps {
  modulo: SeguimientoModulo;
  titulo: string;
  subtitulo: string;
  icon?: string;
  accent?: 'teal' | 'rose' | 'amber';
  leyenda?: string;
}

export function SeguimientoModuloConsole({
  modulo,
  titulo,
  subtitulo,
  icon = 'fas fa-clipboard-list',
  accent = 'teal',
  leyenda
}: SeguimientoModuloProps) {
  const hoy = new Date();
  const periodoInicializado = useRef(false);
  const [ctx, setCtx] = useState<SeguimientoModuloContexto | null>(null);
  const [tab, setTab] = useState('');
  const [pagina, setPagina] = useState(1);
  const [data, setData] = useState<SeguimientoModuloPagina | null>(null);
  const [loading, setLoading] = useState(false);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);

  const [draft, setDraft] = useState<FiltrosSeguimiento>({
    anio: hoy.getFullYear(),
    mes: hoy.getMonth() + 1,
    busqueda: ''
  });
  const [applied, setApplied] = useState<FiltrosSeguimiento>(draft);

  const accentCls = accent === 'rose'
    ? { icon: 'text-rose-600', hover: 'hover:bg-rose-50/40', header: 'from-slate-50 to-rose-50/40', group: 'border-rose-100 bg-rose-50/80 text-rose-900' }
    : accent === 'amber'
      ? { icon: 'text-amber-600', hover: 'hover:bg-amber-50/40', header: 'from-slate-50 to-amber-50/40', group: 'border-amber-100 bg-amber-50/80 text-amber-900' }
      : { icon: 'text-teal-600', hover: 'hover:bg-teal-50/40', header: 'from-slate-50 to-teal-50/40', group: 'border-teal-100 bg-teal-50/80 text-teal-900' };

  const notify = (msg: string, type: 'ok' | 'err' = 'ok') => {
    setToast({ type, msg });
    setTimeout(() => setToast(null), 4000);
  };

  const cargarContexto = useCallback(async (filtroMicro?: number, filtroIpress?: number) => {
    try {
      const res = await seguimientoApi.contexto(modulo, {
        tab: tab || undefined,
        filtroMicro,
        filtroIpress
      });
      setCtx(res);
      if (!periodoInicializado.current) {
        periodoInicializado.current = true;
        setDraft((d) => ({ ...d, anio: res.anioDefault, mes: res.mesDefault }));
        setApplied((a) => ({ ...a, anio: res.anioDefault, mes: res.mesDefault }));
      }
      return res;
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error al cargar contexto', 'err');
      return null;
    }
  }, [modulo, tab]);

  useEffect(() => {
    cargarContexto(draft.filtroMicro, draft.filtroIpress);
  }, [cargarContexto, draft.filtroMicro, draft.filtroIpress]);

  const cargar = useCallback(async () => {
    setLoading(true);
    try {
      const res = await seguimientoApi.listar(modulo, {
        anio: applied.anio,
        mes: applied.mes,
        dia: applied.dia,
        tab: tab || undefined,
        q: applied.busqueda || undefined,
        pagina,
        tamano: 40,
        filtroMicro: applied.filtroMicro,
        filtroIpress: applied.filtroIpress
      });
      setData(res);
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error al cargar', 'err');
    } finally {
      setLoading(false);
    }
  }, [modulo, applied, tab, pagina]);

  useEffect(() => {
    if (ctx) cargar();
  }, [cargar, ctx]);

  const diasEnMes = useMemo(
    () => new Date(draft.anio, draft.mes, 0).getDate(),
    [draft.anio, draft.mes]
  );

  const tabs = (data?.conteosTabs ?? ctx?.tabs ?? []).map((t) => ({
    id: t.clave,
    label: `${t.etiqueta} ${t.cantidad}`
  }));

  const grupoLabel = tabs.find((t) => t.id === tab)?.label.replace(/\s+\d+$/, '') ?? 'Todos';
  const columnas = data?.columnas ?? ctx?.columnas ?? [];
  const grupos = useMemo(() => agruparColumnas(columnas), [columnas]);

  const mostrarMicro = ctx?.rol === 'JefeRed' && (ctx.microredes?.length ?? 0) > 0;
  const mostrarIpress =
    (ctx?.rol === 'JefeRed' || ctx?.rol === 'JefeMicrored') && (ctx?.ipress?.length ?? 0) > 0;

  const aplicar = () => {
    setApplied({ ...draft });
    setPagina(1);
  };

  const onTabChange = (id: string) => {
    setTab(id);
    setPagina(1);
  };

  const exportarExcel = () => {
    window.location.href = seguimientoApi.urlExportar(modulo, {
      anio: applied.anio,
      mes: applied.mes,
      dia: applied.dia,
      tab: tab || undefined,
      q: applied.busqueda || undefined,
      filtroMicro: applied.filtroMicro,
      filtroIpress: applied.filtroIpress
    });
  };

  const alcance = useMemo(
    () =>
      alcanceLabel({
        alcanceTexto: ctx?.alcanceTexto,
        microredes: ctx?.microredes,
        ipress: ctx?.ipress,
        filtroMicro: applied.filtroMicro,
        filtroIpress: applied.filtroIpress
      }),
    [ctx, applied.filtroMicro, applied.filtroIpress]
  );

  const periodoTxt = `${MESES[(applied.mes || 1) - 1]?.slice(0, 3) ?? ''} ${applied.anio}`;

  const opcionesWhatsApp = useMemo(
    () => [
      {
        id: 'listado',
        label: `Compartir ${grupoLabel.trim() || 'listado'}`,
        disabled: !data?.total,
        getReport: () =>
          reporteSeguimientoModulo({
            tituloModulo: titulo,
            alcance,
            periodo: periodoLabel(applied.anio, applied.mes, applied.dia),
            tabLabel: grupoLabel.trim() || 'Todos',
            total: data?.total ?? 0,
            conteosTabs: (data?.conteosTabs ?? ctx?.tabs ?? []).map((t) => ({
              etiqueta: t.etiqueta,
              cantidad: t.cantidad
            })),
            filas: data?.items ?? []
          })
      }
    ],
    [titulo, alcance, applied, grupoLabel, data, ctx?.tabs]
  );

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <p className="text-sm font-bold text-slate-800">
              <i className={`${icon} mr-1 ${accentCls.icon}`} />
              {titulo}
            </p>
            <p className="mt-0.5 text-[11px] text-slate-500">
              {subtitulo} · {ctx?.alcanceTexto ?? '…'}
            </p>
          </div>
          <div className="flex flex-wrap gap-1.5">
            <WhatsAppShareMenu options={opcionesWhatsApp} disabled={loading} />
            <button type="button" className="cred-btn-success text-[11px]" onClick={exportarExcel}>
              <i className="fas fa-file-excel" /> Excel
            </button>
          </div>
        </div>
      </div>

      <MetricStrip
        items={[
          { label: 'Niños', value: loading ? '…' : (data?.total ?? 0) },
          { label: 'Registros HIS', value: loading ? '…' : (data?.totalNominal ?? 0) },
          { label: 'Periodo', value: periodoTxt },
          { label: 'Grupo', value: grupoLabel.trim() || 'Todos' }
        ]}
      />

      <div className="cred-panel cred-panel-pad space-y-3">
        <TabBar
          tabs={tabs.length ? tabs : [{ id: '', label: 'Todos' }]}
          active={tab}
          onChange={onTabChange}
        />

        <div className={`flex flex-wrap items-end gap-2 rounded-lg border border-slate-100 bg-gradient-to-r p-2 ${accentCls.header}`}>
          <label className="text-[10px] text-slate-500">
            Buscar
            <input
              type="search"
              placeholder="DNI, nombre o IPRESS"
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
                  {Array.from({ length: diasEnMes }, (_, i) => i + 1).map((d) => (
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

        <div className="cred-scroll rounded-lg border border-slate-200 shadow-inner" style={{ maxHeight: 'min(68vh, 640px)' }}>
          <table className="cred-table min-w-max text-[10px]">
            <thead className="sticky top-0 z-20 bg-white shadow-sm">
              {grupos.length > 1 ? (
                <>
                  <tr>
                    <th rowSpan={2} className="sticky left-0 z-30 bg-slate-50 px-2">DNI</th>
                    <th rowSpan={2} className="sticky left-[5.5rem] z-30 bg-slate-50 px-1">HC</th>
                    <th rowSpan={2} className="sticky left-[7.5rem] z-30 min-w-[9rem] bg-slate-50 px-2 text-left">Nombre</th>
                    <th rowSpan={2} className="bg-slate-50">Edad</th>
                    <th rowSpan={2} className="max-w-[7rem] bg-slate-50">IPRESS</th>
                    {grupos.map((g) => (
                      <th
                        key={g.grupo}
                        colSpan={g.cols.length}
                        className={`border-l px-1 text-center text-[9px] font-bold uppercase ${accentCls.group}`}
                      >
                        {g.grupo}
                      </th>
                    ))}
                  </tr>
                  <tr>
                    {columnas.map((c) => (
                      <th key={c.clave} className="border-l border-slate-100 bg-slate-50 px-1 text-center font-medium">
                        {c.etiqueta}
                      </th>
                    ))}
                  </tr>
                </>
              ) : (
                <tr>
                  <th className="sticky left-0 z-30 bg-slate-50 px-2">DNI</th>
                  <th className="sticky left-[5.5rem] z-30 bg-slate-50 px-1">HC</th>
                  <th className="sticky left-[7.5rem] z-30 min-w-[9rem] bg-slate-50 px-2 text-left">Nombre</th>
                  <th className="bg-slate-50">Edad</th>
                  <th className="max-w-[7rem] bg-slate-50">IPRESS</th>
                  <th className="bg-slate-50 font-mono text-[9px]">Lot-P-R</th>
                  {columnas.map((c) => (
                    <th key={c.clave} className="text-center font-medium" title={c.clave}>
                      {c.etiqueta}
                    </th>
                  ))}
                </tr>
              )}
            </thead>
            <tbody>
              {!data?.items.length && (
                <tr>
                  <td colSpan={6 + columnas.length} className="py-16 text-center text-slate-400">
                    {loading ? 'Cargando…' : 'Sin datos — importe nominal HIS y pulse Aplicar'}
                  </td>
                </tr>
              )}
              {data?.items.map((f) => (
                <FilaSeguimiento
                  key={f.idPacienteHis}
                  fila={f}
                  columnas={columnas.map((c) => c.clave)}
                  compact={grupos.length <= 1}
                  hoverCls={accentCls.hover}
                />
              ))}
            </tbody>
          </table>
        </div>

        {data && data.total > 0 && (
          <PaginacionBar pagina={pagina} total={data.total} tamano={data.tamano} onChange={setPagina} />
        )}

        {leyenda && (
          <p className="text-[10px] text-slate-400">{leyenda}</p>
        )}
      </div>
    </div>
  );
}

function FilaSeguimiento({
  fila,
  columnas,
  compact,
  hoverCls
}: {
  fila: SeguimientoFila;
  columnas: string[];
  compact: boolean;
  hoverCls: string;
}) {
  const edad = fila.edadAnios != null
    ? `${fila.edadAnios}a ${fila.edadMeses ?? 0}m ${fila.edadDias ?? 0}d`
    : fila.edadTexto;

  return (
    <tr className={`border-t border-slate-100 ${hoverCls}`}>
      <td className="sticky left-0 z-10 bg-white px-2 tabular-nums">{fila.dni ?? '—'}</td>
      <td className="sticky left-[5.5rem] z-10 bg-white px-1 tabular-nums text-[9px]">{fila.historiaClinica ?? '—'}</td>
      <td className="sticky left-[7.5rem] z-10 max-w-[9rem] truncate bg-white px-2 font-medium" title={fila.nombreCompleto}>
        {fila.nombreCompleto}
      </td>
      <td className="whitespace-nowrap tabular-nums text-slate-600">{edad}</td>
      <td className="max-w-[7rem] truncate text-slate-500" title={fila.ipress}>{fila.ipress ?? '—'}</td>
      {compact && (
        <td className="font-mono text-[9px] text-slate-400">{fila.trazabilidad ?? '—'}</td>
      )}
      {columnas.map((clave) => {
        const c = fila.celdas[clave];
        const sinLab = c?.valor === 's/LAB';
        return (
          <td key={clave} className="border-l border-slate-50 p-0.5 text-center">
            {c?.realizado ? (
              <span
                className={`inline-block min-w-[2.5rem] rounded px-0.5 py-0.5 text-[9px] font-medium tabular-nums ${
                  sinLab ? 'bg-amber-100 text-amber-900 ring-1 ring-amber-200' : ''
                }`}
                style={sinLab ? undefined : { backgroundColor: 'rgba(16, 185, 129, 0.18)', color: '#047857' }}
                title={
                  c.fecha
                    ? `${c.valor ?? '✓'} · ${c.fecha}${sinLab ? ' — falta Valor_Lab' : ''}`
                    : c.valor
                }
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

function agruparColumnas(cols: { clave: string; etiqueta: string; grupo?: string }[]) {
  const conGrupo = cols.filter((c) => c.grupo);
  if (conGrupo.length === 0) return [];
  const map = new Map<string, typeof cols>();
  for (const c of conGrupo) {
    const g = c.grupo!;
    if (!map.has(g)) map.set(g, []);
    map.get(g)!.push(c);
  }
  return Array.from(map.entries()).map(([grupo, colsGrupo]) => ({ grupo, cols: colsGrupo }));
}
