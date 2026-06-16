import { useCallback, useEffect, useMemo, useState } from 'react';
import { registroCredApi } from '../api/registroCredClient';
import { MetricStrip } from '../components/MetricStrip';
import { PaginacionBar } from '../components/PaginacionBar';
import { TabBar } from '../components/TabBar';
import { Toast } from '../components/Toast';
import type { RegistroCredContexto, RegistroCredFila, RegistroCredPagina, RegistroCoquitoObservacion } from '../types';

const MESES = [
  'Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio',
  'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'
];

const TABS_GRUPO = [
  { clave: 'rn', etiqueta: 'Recién Nacido' },
  { clave: 'm1', etiqueta: 'Menor 1 año' },
  { clave: '1', etiqueta: '1 año' },
  { clave: '2', etiqueta: '2 años' },
  { clave: '3', etiqueta: '3 años' },
  { clave: '4', etiqueta: '4 años' },
  { clave: '5', etiqueta: '5 años' }
];

interface FiltrosRegistro {
  anio: number;
  mes: number;
  dia?: number;
  buscar: string;
  filtroMicro?: number;
  filtroIpress?: number;
}

function fmtFecha(iso: string) {
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return '—';
  return d.toLocaleDateString('es-PE', { day: '2-digit', month: '2-digit', year: '2-digit' });
}

function etiquetaGrupo(clave: string) {
  if (!clave) return 'Todos';
  return TABS_GRUPO.find((t) => t.clave === clave)?.etiqueta ?? clave;
}

export function RegistroCredConsole() {
  const hoy = new Date();
  const [ctx, setCtx] = useState<RegistroCredContexto | null>(null);
  const [grupoEdad, setGrupoEdad] = useState('');
  const [pagina, setPagina] = useState(1);
  const [data, setData] = useState<RegistroCredPagina | null>(null);
  const [loading, setLoading] = useState(false);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);

  const [draft, setDraft] = useState<FiltrosRegistro>({
    anio: hoy.getFullYear(),
    mes: hoy.getMonth() + 1,
    buscar: ''
  });
  const [applied, setApplied] = useState<FiltrosRegistro>(draft);

  const notify = (msg: string, type: 'ok' | 'err' = 'ok') => {
    setToast({ type, msg });
    setTimeout(() => setToast(null), 4000);
  };

  const cargarContexto = useCallback(async (filtroMicro?: number) => {
    try {
      const res = await registroCredApi.contexto(filtroMicro);
      setCtx(res);
      return res;
    } catch {
      return null;
    }
  }, []);

  useEffect(() => {
    cargarContexto(draft.filtroMicro);
  }, [cargarContexto, draft.filtroMicro]);

  useEffect(() => {
    if (ctx) {
      setDraft((d) => ({ ...d, anio: ctx.anioDefault, mes: ctx.mesDefault }));
      setApplied((a) => ({ ...a, anio: ctx.anioDefault, mes: ctx.mesDefault }));
    }
  }, [ctx?.anioDefault, ctx?.mesDefault]);

  const cargar = useCallback(async () => {
    setLoading(true);
    try {
      const res = await registroCredApi.listar({
        pagina,
        grupoEdad: grupoEdad || undefined,
        buscar: applied.buscar || undefined,
        filtroMicro: applied.filtroMicro,
        filtroIpress: applied.filtroIpress,
        filtroAnio: ctx?.mostrarFiltrosFecha !== false ? applied.anio : undefined,
        filtroMes: ctx?.mostrarFiltrosFecha !== false ? applied.mes : undefined,
        filtroDia: ctx?.mostrarFiltrosFecha !== false ? applied.dia : undefined
      });
      setData(res);
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error al cargar', 'err');
    } finally {
      setLoading(false);
    }
  }, [applied, ctx?.mostrarFiltrosFecha, grupoEdad, pagina]);

  useEffect(() => {
    if (ctx) cargar();
  }, [cargar, ctx]);

  const diasEnMes = useMemo(
    () => new Date(draft.anio, draft.mes, 0).getDate(),
    [draft.anio, draft.mes]
  );

  const conteos = data?.conteosGrupo ?? {};
  const tabs = [
    { id: '', label: `Todos (${conteos[''] ?? 0})` },
    ...TABS_GRUPO.map((t) => ({
      id: t.clave,
      label: `${t.etiqueta} (${conteos[t.clave] ?? 0})`
    }))
  ];

  const maxCtrl = data?.maxControles ?? 7;
  const mesLabel = MESES[(applied.mes || 1) - 1] ?? '';

  const mostrarMicro = ctx?.rol === 'JefeRed' && (ctx.microredes?.length ?? 0) > 0;
  const mostrarIpress =
    (ctx?.rol === 'JefeRed' || ctx?.rol === 'JefeMicrored') && (ctx?.ipress?.length ?? 0) > 0;

  const aplicar = () => {
    setApplied({ ...draft });
    setPagina(1);
  };

  const onTabChange = (id: string) => {
    setGrupoEdad(id);
    setPagina(1);
  };

  const exportarExcel = () => {
    window.location.href = registroCredApi.urlExportar({
      filtroMicro: applied.filtroMicro,
      filtroIpress: applied.filtroIpress,
      filtroAnio: ctx?.mostrarFiltrosFecha !== false ? applied.anio : undefined,
      filtroMes: ctx?.mostrarFiltrosFecha !== false ? applied.mes : undefined,
      filtroDia: ctx?.mostrarFiltrosFecha !== false ? applied.dia : undefined
    });
  };

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <p className="text-xs font-medium text-slate-800">Registro Diario CRED</p>
            <p className="mt-0.5 text-[11px] text-slate-500">
              {mesLabel} {applied.anio} · HIS · {ctx?.alcanceTexto ?? '…'}
            </p>
          </div>
          <div className="flex shrink-0 flex-wrap gap-2">
            <a
              href="/Calendario/Index"
              className="cred-btn-ghost text-xs"
              title="Ver calendario de citas"
            >
              <i className="fas fa-calendar-alt" aria-hidden /> Calendario
            </a>
            <button
              type="button"
              className="cred-btn-success text-xs"
              onClick={exportarExcel}
              title="Exportar formatos CRED a Excel"
            >
              <i className="fas fa-file-excel" aria-hidden /> Excel
            </button>
          </div>
        </div>
      </div>

      <MetricStrip
        items={[
          { label: 'Atenciones', value: loading ? '…' : (data?.total ?? 0) },
          { label: 'Desde HIS', value: loading ? '…' : (data?.totalImportados ?? 0) },
          {
            label: 'Obs. COQUITO',
            value: loading ? '…' : (data?.totalConObservacionesCoquito ?? 0)
          },
          { label: 'Grupo edad', value: etiquetaGrupo(grupoEdad) }
        ]}
      />

      <div className="cred-panel cred-panel-pad space-y-2">
        <TabBar tabs={tabs} active={grupoEdad} onChange={onTabChange} />

        <div className="flex flex-wrap items-end gap-2 border-t border-slate-100 pt-2">
          <label className="flex flex-col gap-0.5">
            <span className="text-[10px] font-medium uppercase tracking-wide text-slate-400">Buscar</span>
            <input
              type="search"
              placeholder="DNI o nombre"
              className="w-36 rounded border border-slate-200 px-2 py-1 text-xs sm:w-44"
              value={draft.buscar}
              onKeyDown={(e) => e.key === 'Enter' && (e.preventDefault(), aplicar())}
              onChange={(e) => setDraft((d) => ({ ...d, buscar: e.target.value }))}
            />
          </label>

          {mostrarMicro && (
            <label className="flex flex-col gap-0.5">
              <span className="text-[10px] font-medium uppercase tracking-wide text-slate-400">Microred</span>
              <select
                className="max-w-[9rem] rounded border border-slate-200 px-2 py-1 text-xs"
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
            <label className="flex flex-col gap-0.5">
              <span className="text-[10px] font-medium uppercase tracking-wide text-slate-400">IPRESS</span>
              <select
                className="max-w-[9rem] rounded border border-slate-200 px-2 py-1 text-xs"
                value={draft.filtroIpress ?? ''}
                onChange={(e) =>
                  setDraft((d) => ({
                    ...d,
                    filtroIpress: e.target.value ? Number(e.target.value) : undefined
                  }))
                }
              >
                <option value="">Todas</option>
                {ctx!.ipress.map((i) => (
                  <option key={i.id} value={i.id}>{i.nombre}</option>
                ))}
              </select>
            </label>
          )}

          {ctx?.mostrarFiltrosFecha !== false && (
            <>
              <label className="flex flex-col gap-0.5">
                <span className="text-[10px] font-medium uppercase tracking-wide text-slate-400">Año</span>
                <select
                  className="w-16 rounded border border-slate-200 px-1 py-1 text-xs"
                  value={draft.anio}
                  onChange={(e) => setDraft((d) => ({ ...d, anio: Number(e.target.value) }))}
                >
                  {Array.from({ length: 4 }, (_, i) => hoy.getFullYear() - i).map((y) => (
                    <option key={y} value={y}>{y}</option>
                  ))}
                </select>
              </label>
              <label className="flex flex-col gap-0.5">
                <span className="text-[10px] font-medium uppercase tracking-wide text-slate-400">Mes</span>
                <select
                  className="rounded border border-slate-200 px-1 py-1 text-xs"
                  value={draft.mes}
                  onChange={(e) => setDraft((d) => ({ ...d, mes: Number(e.target.value), dia: undefined }))}
                >
                  {MESES.map((nombre, i) => (
                    <option key={i + 1} value={i + 1}>{nombre}</option>
                  ))}
                </select>
              </label>
              <label className="flex flex-col gap-0.5">
                <span className="text-[10px] font-medium uppercase tracking-wide text-slate-400">Día</span>
                <select
                  className="w-12 rounded border border-slate-200 px-1 py-1 text-xs"
                  value={draft.dia ?? ''}
                  onChange={(e) =>
                    setDraft((d) => ({
                      ...d,
                      dia: e.target.value ? Number(e.target.value) : undefined
                    }))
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

          <div className="cred-filter-actions">
            <button
              type="button"
              className="cred-btn-primary text-xs"
              disabled={loading}
              onClick={aplicar}
            >
              {loading ? '…' : 'Aplicar'}
            </button>
          </div>
        </div>

        <div className="cred-scroll cred-registro-table-wrap rounded border border-slate-100" style={{ maxHeight: 'min(68vh, 620px)' }}>
          <table className="cred-table cred-table-dense cred-registro-table min-w-[1180px] text-[11px]">
            <thead>
              <tr>
                <th rowSpan={2}>Fecha</th>
                <th rowSpan={2} title="Observaciones COQUITO en esta cita (IdCita)">COQ</th>
                <th rowSpan={2}>DNI</th>
                <th rowSpan={2}>HC</th>
                <th rowSpan={2} title="Lote nominal SYMAD">Lote</th>
                <th rowSpan={2} title="Página">Pag</th>
                <th rowSpan={2} title="Registro">Reg</th>
                <th rowSpan={2}>Niño</th>
                <th rowSpan={2}>F.Nac</th>
                <th colSpan={2} className="text-center">Edad</th>
                <th colSpan={3} className="cred-col-antro text-center">Antropometría</th>
                <th colSpan={2} className="cred-col-lab text-center">Dx</th>
                <th rowSpan={2} className="cred-col-lab">Hb</th>
                <th colSpan={3} className="cred-col-lab text-center">Supl.</th>
                <th colSpan={maxCtrl} className="cred-col-ctrl text-center">CRED</th>
                <th rowSpan={2} />
              </tr>
              <tr>
                <th className="text-center">M</th>
                <th className="text-center">F</th>
                <th className="cred-col-antro text-center">Peso</th>
                <th className="cred-col-antro text-center">Talla</th>
                <th className="cred-col-antro text-center">PC</th>
                <th className="cred-col-lab text-center">Nut</th>
                <th className="cred-col-lab text-center">Des</th>
                <th className="cred-col-lab text-center">VA</th>
                <th className="cred-col-lab text-center">PO</th>
                <th className="cred-col-lab text-center">SF</th>
                {Array.from({ length: maxCtrl }, (_, i) => (
                  <th key={i + 1} className="cred-col-ctrl text-center">{i + 1}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              {!data?.items.length && (
                <tr>
                  <td colSpan={21 + maxCtrl} className="py-12 text-center text-slate-400">
                    {loading ? 'Cargando…' : 'Sin atenciones · ajuste filtros o importe nominal'}
                  </td>
                </tr>
              )}
              {data?.items.map((f) => (
                <FilaRegistro key={f.idControl} fila={f} maxCtrl={maxCtrl} />
              ))}
            </tbody>
          </table>
        </div>

        {data && data.total > 0 && (
          <PaginacionBar pagina={pagina} total={data.total} tamano={data.tamano} onChange={setPagina} />
        )}
      </div>
    </div>
  );
}

function IndicadorCoquito({ fila }: { fila: RegistroCredFila }) {
  if (!fila.hisIdCita) {
    return <span className="text-slate-300" title="Sin IdCita HIS — no evaluable COQUITO">—</span>;
  }

  if (!fila.tieneObservacionCoquito) {
    return (
      <span
        className="inline-flex h-5 w-5 items-center justify-center rounded-full bg-emerald-50 text-[10px] text-emerald-600"
        title={`Cita ${fila.hisIdCita} — sin observaciones COQUITO`}
      >
        ✓
      </span>
    );
  }

  const n = fila.cantidadObservacionesCoquito ?? fila.observacionesCoquito?.length ?? 0;
  const tooltip = formatearTooltipCoquito(fila.observacionesCoquito ?? []);

  return (
    <a
      href={`/CalidadDatos/Index${fila.dni ? `?buscar=${encodeURIComponent(fila.dni)}` : ''}`}
      className="inline-flex min-w-[1.25rem] items-center justify-center rounded bg-red-100 px-1 py-0.5 text-[10px] font-bold tabular-nums text-red-700 hover:bg-red-200"
      title={tooltip}
    >
      {n}
    </a>
  );
}

function formatearTooltipCoquito(obs: RegistroCoquitoObservacion[]) {
  if (obs.length === 0) return 'Observaciones COQUITO';
  return obs
    .slice(0, 8)
    .map((o) => `[${o.codigoError}] ${o.mensaje}${o.esperadoCoquito ? ` → ${o.esperadoCoquito}` : ''}`)
    .join('\n')
    .concat(obs.length > 8 ? `\n… +${obs.length - 8} más` : '');
}

function FilaRegistro({ fila: f, maxCtrl }: { fila: RegistroCredFila; maxCtrl: number }) {
  return (
    <tr className={f.tieneObservacionCoquito ? 'bg-red-50/40' : undefined}>
      <td className="tabular-nums">{fmtFecha(f.fechaAtencion)}</td>
      <td className="text-center">
        <IndicadorCoquito fila={f} />
      </td>
      <td>{f.dni ?? '—'}</td>
      <td className="text-slate-400">{f.historiaClinica ?? '—'}</td>
      <td className="font-mono text-[10px] text-slate-600" title={f.trazabilidad ?? undefined}>
        {f.codigoLote ?? '—'}
      </td>
      <td className="text-center tabular-nums text-slate-600">{f.paginaNominal ?? '—'}</td>
      <td className="text-center tabular-nums text-slate-600">{f.registroNominal ?? '—'}</td>
      <td>
        <span className="font-medium">{f.nombreCompleto}</span>
        {f.importadoHis && <span className="cred-his-dot ml-1" title="HIS" />}
      </td>
      <td className="tabular-nums">{fmtFecha(f.fechaNacimiento)}</td>
      <td className="text-center">{f.sexo === 'M' ? f.edadTexto : ''}</td>
      <td className="text-center">{f.sexo === 'F' ? f.edadTexto : ''}</td>
      <td className="cred-col-antro text-center tabular-nums">{f.peso?.toFixed(1) ?? '—'}</td>
      <td className="cred-col-antro text-center tabular-nums">{f.talla?.toFixed(1) ?? '—'}</td>
      <td className="cred-col-antro text-center tabular-nums">{f.perimetroCefalico?.toFixed(1) ?? '—'}</td>
      <td className="cred-col-lab text-center">
        {f.dxNut ? (
          <span className={`cred-badge ${f.dxNut === 'N' ? 'cred-badge-ok' : 'cred-badge-warn'}`}>{f.dxNut}</span>
        ) : null}
      </td>
      <td className="cred-col-lab text-center">
        {f.dxDes ? (
          <span className={`cred-badge ${f.dxDes === 'N' ? 'cred-badge-ok' : 'cred-badge-warn'}`}>{f.dxDes}</span>
        ) : null}
      </td>
      <td className={`cred-col-lab text-center tabular-nums ${f.hemoglobina != null && f.hemoglobina < 11 ? 'font-semibold text-red-600' : ''}`}>
        {f.hemoglobina?.toFixed(1) ?? ''}
      </td>
      <td className="cred-col-lab text-center text-slate-400">{f.vitaminaA ?? ''}</td>
      <td className="cred-col-lab text-center text-slate-400">{f.polimaltosado ?? ''}</td>
      <td className="cred-col-lab text-center text-slate-400">{f.sulfatoFerroso ?? ''}</td>
      {Array.from({ length: maxCtrl }, (_, i) => (
        <td key={i + 1} className="cred-col-ctrl text-center">
          {f.numeroControl === i + 1 ? <span className="cred-mark-x">X</span> : null}
        </td>
      ))}
      <td className="p-0.5 text-center">
        <a
          href={`/ControlIntegrado/Ficha?idPaciente=${f.idPaciente}`}
          className="inline-flex h-6 w-6 items-center justify-center rounded border border-slate-200 text-slate-500 hover:bg-slate-50"
          title="Ficha CRED"
        >
          <i className="fas fa-folder-open text-[10px]" aria-hidden />
        </a>
      </td>
    </tr>
  );
}
