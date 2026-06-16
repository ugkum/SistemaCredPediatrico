import { useCallback, useEffect, useState } from 'react';
import { calidadApi } from '../api/calidadClient';
import { MetricStrip } from '../components/MetricStrip';
import { TabBar } from '../components/TabBar';
import { Toast } from '../components/Toast';
import type { CalidadContexto, CalidadObservacion, CalidadResumen } from '../types';

const MESES = [
  'Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio',
  'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'
];

const CATEGORIA_TODAS = '';

interface FiltrosCalidad {
  anio: number;
  mes: number;
  busqueda: string;
  filtroMicro?: number;
  filtroIpress?: number;
}

export function CalidadDatosConsole() {
  const hoy = new Date();
  const [ctx, setCtx] = useState<CalidadContexto | null>(null);
  const [categoria, setCategoria] = useState(CATEGORIA_TODAS);
  const [pagina, setPagina] = useState(1);
  const [resumen, setResumen] = useState<CalidadResumen | null>(null);
  const [items, setItems] = useState<CalidadObservacion[]>([]);
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(false);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);

  const [draft, setDraft] = useState<FiltrosCalidad>({
    anio: hoy.getFullYear(),
    mes: hoy.getMonth() + 1,
    busqueda: ''
  });
  const [applied, setApplied] = useState<FiltrosCalidad>(draft);

  const notify = (msg: string, type: 'ok' | 'err' = 'ok') => {
    setToast({ type, msg });
    setTimeout(() => setToast(null), 4000);
  };

  const cargarContexto = useCallback(async (filtroMicro?: number) => {
    try {
      const res = await calidadApi.contexto(filtroMicro);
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
      const analisis = await calidadApi.analizar({
        anio: applied.anio,
        mes: applied.mes,
        categoria: categoria || undefined,
        q: applied.busqueda || undefined,
        pagina,
        filtroMicro: applied.filtroMicro,
        filtroIpress: applied.filtroIpress
      });
      setResumen(analisis.resumen);
      setItems(analisis.observaciones.items);
      setTotal(analisis.observaciones.total);
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error al cargar', 'err');
    } finally {
      setLoading(false);
    }
  }, [applied, categoria, pagina]);

  useEffect(() => {
    if (ctx) cargar();
  }, [cargar, ctx]);

  const mostrarMicro = ctx?.rol === 'JefeRed' && (ctx.microredes?.length ?? 0) > 0;
  const mostrarIpress =
    (ctx?.rol === 'JefeRed' || ctx?.rol === 'JefeMicrored') && (ctx.ipress?.length ?? 0) > 0;

  const aplicar = () => {
    setApplied({ ...draft });
    setPagina(1);
  };

  const exportarExcel = () => {
    window.location.href = calidadApi.urlExportar({
      anio: applied.anio,
      mes: applied.mes,
      categoria: categoria || undefined,
      q: applied.busqueda || undefined,
      filtroMicro: applied.filtroMicro,
      filtroIpress: applied.filtroIpress
    });
  };

  const tabs = [
    { id: CATEGORIA_TODAS, label: `Todas (${resumen?.totalObservaciones ?? 0})` },
    ...(resumen?.porCategoria ?? []).map((c) => ({
      id: c.categoria,
      label: `${c.categoriaLabel} (${c.cantidad})`
    }))
  ];

  const totalPaginas = Math.max(1, Math.ceil(total / 40));
  const mesNominal = ctx?.mesesDisponibles.find((m) => m.anio === applied.anio && m.mes === applied.mes);

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <p className="text-xs font-medium text-slate-800">Calidad de datos CRED — COQUITO / UGKUM INNOVA</p>
            <p className="mt-0.5 text-[11px] text-slate-500">
              Evalúa DX, LAB y edad según COQUITO. Lote / página / registro ubican la fila en la trama nominal.
              Alcance: {ctx?.alcanceTexto ?? '…'}
            </p>
          </div>
          <button
            type="button"
            className="cred-btn-success shrink-0"
            onClick={exportarExcel}
            title="Exportar observaciones a Excel"
          >
            <i className="fas fa-file-excel" aria-hidden /> Excel
          </button>
        </div>
      </div>

      {resumen && (
        <MetricStrip
          items={[
            { label: 'Filas nominal', value: resumen.totalFilasNominal },
            { label: 'Citas', value: resumen.totalCitas },
            { label: 'Observaciones', value: resumen.totalObservaciones },
            { label: 'Periodo', value: resumen.periodoTexto }
          ]}
        />
      )}

      {resumen && resumen.totalFilasNominal === 0 && (
        <div className="cred-panel cred-panel-pad text-[11px] text-amber-800 bg-amber-50/50">
          No hay nominal en staging para este mes{filtroLabel(applied, ctx)}. Suba el NOMINAL en Importar tramas → pestaña Nominal.
        </div>
      )}

      <TabBar
        tabs={tabs}
        active={categoria}
        onChange={(id) => {
          setCategoria(id);
          setPagina(1);
        }}
      />

      <div className="cred-panel cred-panel-pad space-y-2">
        <div className="flex flex-wrap items-end gap-2 border-b border-slate-100 pb-2">
          <label className="flex flex-col gap-0.5">
            <span className="text-[10px] font-medium uppercase tracking-wide text-slate-400">Buscar</span>
            <input
              type="search"
              placeholder="DNI, paciente, lote…"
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
                {ctx!.microredes!.map((m) => (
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
                {ctx!.ipress!.map((i) => (
                  <option key={i.id} value={i.id}>{i.nombre}</option>
                ))}
              </select>
            </label>
          )}

          <label className="flex flex-col gap-0.5">
            <span className="text-[10px] font-medium uppercase tracking-wide text-slate-400">Año</span>
            <select
              className="w-16 rounded border border-slate-200 px-1 py-1 text-xs"
              value={draft.anio}
              onChange={(e) => setDraft((d) => ({ ...d, anio: Number(e.target.value) }))}
            >
              {Array.from({ length: 5 }, (_, i) => hoy.getFullYear() - i).map((y) => (
                <option key={y} value={y}>{y}</option>
              ))}
            </select>
          </label>

          <label className="flex flex-col gap-0.5">
            <span className="text-[10px] font-medium uppercase tracking-wide text-slate-400">Mes</span>
            <select
              className="rounded border border-slate-200 px-1 py-1 text-xs"
              value={draft.mes}
              onChange={(e) => setDraft((d) => ({ ...d, mes: Number(e.target.value) }))}
            >
              {MESES.map((nombre, i) => (
                <option key={i + 1} value={i + 1}>{nombre}</option>
              ))}
            </select>
          </label>

          {mesNominal && (
            <span className="self-center text-[10px] text-slate-400">
              {mesNominal.filasNominal.toLocaleString('es-PE')} filas nominal
            </span>
          )}

          <div className="cred-filter-actions">
            <button type="button" className="cred-btn-primary text-xs" disabled={loading} onClick={aplicar}>
              {loading ? '…' : 'Aplicar'}
            </button>
          </div>
        </div>

        <div className="cred-scroll rounded border border-slate-100" style={{ maxHeight: 'min(58vh, 520px)' }}>
          <table className="cred-table cred-table-wrap cred-table-dense min-w-[820px]">
            <colgroup>
              <col className="w-[26%]" />
              <col className="w-[20%]" />
              <col style={{ width: '4.5rem' }} />
              <col className="w-[14%]" />
              <col className="w-[6%]" />
              <col className="w-[4%]" />
              <col className="w-[6%]" />
              <col className="w-[8%]" />
            </colgroup>
            <thead>
              <tr>
                <th>Observación</th>
                <th>COQUITO / esperado</th>
                <th className="cred-cell-traza px-0.5" title="Lote - Página - Registro (SYMAD)">
                  Lot-P-R
                </th>
                <th>Paciente</th>
                <th>DX</th>
                <th>LAB</th>
                <th>Edad</th>
                <th>IPRESS</th>
              </tr>
            </thead>
            <tbody>
              {items.length === 0 && (
                <tr>
                  <td colSpan={8} className="py-10 text-center text-slate-400">
                    {loading ? 'Analizando…' : 'Sin observaciones en este filtro'}
                  </td>
                </tr>
              )}
              {items.map((o) => (
                <tr key={o.id}>
                  <td className="pr-2 py-1">
                    <span className="block text-[11px] font-medium leading-tight text-red-700">{o.mensaje}</span>
                    <span className="mt-0.5 block text-[10px] leading-tight text-slate-400">{o.codigoError}</span>
                  </td>
                  <td className="pr-2 text-[10px] leading-snug text-emerald-700">{o.esperadoCoquito ?? '—'}</td>
                  <td className="cred-cell-traza-wide font-mono text-[10px]" title={o.trazabilidad ?? undefined}>
                    {o.trazabilidad ?? '—'}
                  </td>
                  <td className="py-1">
                    <span className="block text-xs leading-snug">{o.paciente ?? '—'}</span>
                    <span className="mt-0.5 block text-[10px] text-slate-400">{o.dni}</span>
                  </td>
                  <td className="font-mono text-[11px]">{o.dx}</td>
                  <td className="font-mono text-[11px]">{o.lab ?? '—'}</td>
                  <td className="text-[11px]">{o.edadTexto}</td>
                  <td
                    className="cred-cell-clip text-[10px]"
                    title={[o.establecimiento, o.microred].filter(Boolean).join(' · ') || undefined}
                  >
                    {o.establecimiento ?? o.microred ?? '—'}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        {total > 0 && (
          <div className="flex items-center justify-between text-[11px] text-slate-500">
            <span>
              {total.toLocaleString('es-PE')} observaciones — página {pagina} de {totalPaginas}
            </span>
            <div className="flex gap-1">
              <button
                type="button"
                className="cred-btn-ghost text-xs"
                disabled={pagina <= 1}
                onClick={() => setPagina((p) => Math.max(1, p - 1))}
              >
                Anterior
              </button>
              <button
                type="button"
                className="cred-btn-ghost text-xs"
                disabled={pagina >= totalPaginas}
                onClick={() => setPagina((p) => p + 1)}
              >
                Siguiente
              </button>
            </div>
          </div>
        )}
      </div>

      {resumen && resumen.topErrores.length > 0 && (
        <div className="cred-panel cred-panel-pad">
          <p className="cred-section-title">Top observaciones del mes</p>
          <div className="space-y-1">
            {resumen.topErrores.map((e) => (
              <div
                key={e.codigo}
                className="flex cursor-pointer items-center justify-between rounded border border-slate-100 px-2 py-1.5 text-[11px] hover:bg-slate-50"
                onClick={() => {
                  setCategoria(e.categoria);
                  setPagina(1);
                }}
              >
                <span className="text-slate-700">{e.mensaje}</span>
                <span className="cred-chip-warn tabular-nums">{e.cantidad}</span>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}

function filtroLabel(applied: FiltrosCalidad, ctx: CalidadContexto | null): string {
  if (applied.filtroIpress) {
    const ip = ctx?.ipress?.find((i) => i.id === applied.filtroIpress);
    return ip ? ` en ${ip.nombre}` : '';
  }
  if (applied.filtroMicro) {
    const mr = ctx?.microredes?.find((m) => m.id === applied.filtroMicro);
    return mr ? ` en microred ${mr.nombre}` : '';
  }
  return '';
}
