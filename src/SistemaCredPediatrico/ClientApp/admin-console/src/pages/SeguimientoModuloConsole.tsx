import { useCallback, useEffect, useMemo, useState } from 'react';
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

interface Props {
  modulo: SeguimientoModulo;
  titulo: string;
  subtitulo: string;
}

export function SeguimientoModuloConsole({ modulo, titulo, subtitulo }: Props) {
  const hoy = new Date();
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

  const notify = (msg: string, type: 'ok' | 'err' = 'ok') => {
    setToast({ type, msg });
    setTimeout(() => setToast(null), 4000);
  };

  const cargarContexto = useCallback(async (filtroMicro?: number) => {
    try {
      const res = await seguimientoApi.contexto(modulo, { tab: tab || undefined, filtroMicro });
      setCtx(res);
      return res;
    } catch {
      return null;
    }
  }, [modulo, tab]);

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
      const res = await seguimientoApi.listar(modulo, {
        anio: applied.anio,
        mes: applied.mes,
        dia: applied.dia,
        tab: tab || undefined,
        q: applied.busqueda || undefined,
        pagina,
        tamano: 30,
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
    const url = seguimientoApi.urlExportar(modulo, {
      anio: applied.anio,
      mes: applied.mes,
      dia: applied.dia,
      tab: tab || undefined,
      q: applied.busqueda || undefined,
      filtroMicro: applied.filtroMicro,
      filtroIpress: applied.filtroIpress
    });
    window.location.href = url;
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
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <p className="text-xs font-medium text-slate-800">{titulo}</p>
            <p className="mt-0.5 text-[11px] text-slate-500">
              {subtitulo} · Esquema COQUITO / SYMAD · {ctx?.alcanceTexto ?? '…'}
            </p>
          </div>
          <div className="flex shrink-0 flex-wrap items-center gap-1.5">
            <WhatsAppShareMenu options={opcionesWhatsApp} disabled={loading} />
            <button
              type="button"
              className="cred-btn-success shrink-0"
              onClick={exportarExcel}
              title="Exportar listado a Excel"
            >
              <i className="fas fa-file-excel" aria-hidden /> Excel
            </button>
          </div>
        </div>
      </div>

      <MetricStrip
        items={[
          { label: 'Atenciones', value: loading ? '…' : (data?.total ?? 0) },
          { label: 'Desde HIS', value: loading ? '…' : (data?.totalDesdeHis ?? data?.totalNominal ?? 0) },
          { label: 'Grupo edad', value: grupoLabel }
        ]}
      />

      <div className="cred-panel cred-panel-pad space-y-2">
        <TabBar
          tabs={tabs.length ? tabs : [{ id: '', label: 'Todos' }]}
          active={tab}
          onChange={onTabChange}
        />

        <div className="flex flex-wrap items-end gap-2 border-t border-slate-100 pt-2">
          <label className="flex flex-col gap-0.5">
            <span className="text-[10px] font-medium uppercase tracking-wide text-slate-400">Buscar</span>
            <input
              type="search"
              placeholder="DNI o nombre"
              className="w-36 rounded border border-slate-200 px-2 py-1 text-xs sm:w-44"
              value={draft.busqueda}
              onKeyDown={(e) => e.key === 'Enter' && (e.preventDefault(), aplicar())}
              onChange={(e) => setDraft((d) => ({ ...d, busqueda: e.target.value }))}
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

        <div className="cred-scroll rounded border border-slate-100" style={{ maxHeight: 'min(62vh, 560px)' }}>
          <table className="cred-table min-w-[900px] text-[11px]">
            <thead>
              <tr>
                <th className="sticky left-0 z-[2] bg-slate-50">Paciente</th>
                <th>Edad</th>
                <th>IPRESS</th>
                <th>Lot-P-R</th>
                {columnas.map((c) => (
                  <th key={c.clave} className="text-center" title={c.clave}>
                    {c.etiqueta}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {!data?.items.length && (
                <tr>
                  <td colSpan={4 + columnas.length} className="py-12 text-center text-slate-400">
                    {loading ? 'Cargando…' : 'Sin niños en este periodo / filtro. Importe nominal HIS.'}
                  </td>
                </tr>
              )}
              {data?.items.map((f) => (
                <FilaSeguimiento key={f.idPacienteHis} fila={f} columnas={columnas.map((c) => c.clave)} />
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

function FilaSeguimiento({ fila, columnas }: { fila: SeguimientoFila; columnas: string[] }) {
  return (
    <tr className="border-t border-slate-100 hover:bg-slate-50/80">
      <td className="sticky left-0 z-[1] bg-white py-1 pr-2">
        <span className="block text-xs font-medium leading-tight">{fila.nombreCompleto}</span>
        <span className="text-[10px] text-slate-400">{fila.dni ?? '—'}</span>
      </td>
      <td className="whitespace-nowrap tabular-nums">{fila.edadTexto}</td>
      <td className="cred-cell-clip max-w-[6rem] text-[10px]" title={fila.ipress}>
        {fila.ipress ?? '—'}
      </td>
      <td className="font-mono text-[10px] text-slate-500">{fila.trazabilidad ?? '—'}</td>
      {columnas.map((clave) => {
        const c = fila.celdas[clave];
        const sinLab = c?.valor === 's/LAB';
        return (
          <td key={clave} className="p-0.5 text-center">
            {c?.realizado ? (
              <span
                className={`inline-flex min-w-[1.5rem] items-center justify-center rounded px-1 py-0.5 text-[10px] font-medium ${
                  sinLab
                    ? 'bg-amber-100 text-amber-800'
                    : 'bg-emerald-100 text-emerald-800'
                }`}
                title={
                  c.fecha
                    ? `${c.valor ?? '✓'} · ${c.fecha}${sinLab ? ' — falta Valor_Lab (COQUITO: VA1/VA2)' : ''}`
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
