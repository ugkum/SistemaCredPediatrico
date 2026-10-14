import { useCallback, useEffect, useState } from 'react';
import { archivoPlanoApi, type ArchivoPlanoFiltros } from '../api/archivoPlanoClient';
import { Toast } from '../components/Toast';
import type { ArchivoPlanoConteo, ArchivoPlanoContexto } from '../types';

function fmtDate(d: Date) {
  return d.toISOString().slice(0, 10);
}

function primerDiaMes(d: Date) {
  return fmtDate(new Date(d.getFullYear(), d.getMonth(), 1));
}

function ultimoDiaMes(d: Date) {
  return fmtDate(new Date(d.getFullYear(), d.getMonth() + 1, 0));
}

export function ArchivoPlanoConsole() {
  const hoy = new Date();
  const [ctx, setCtx] = useState<ArchivoPlanoContexto | null>(null);
  const [conteo, setConteo] = useState<ArchivoPlanoConteo | null>(null);
  const [loading, setLoading] = useState(false);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);

  const [draft, setDraft] = useState<ArchivoPlanoFiltros>({
    fechaInicio: primerDiaMes(hoy),
    fechaFin: ultimoDiaMes(hoy),
    q: ''
  });
  const [applied, setApplied] = useState<ArchivoPlanoFiltros>(draft);

  const notify = (msg: string, type: 'ok' | 'err' = 'ok') => {
    setToast({ type, msg });
    setTimeout(() => setToast(null), 5000);
  };

  useEffect(() => {
    archivoPlanoApi.contexto(draft.filtroMicro).then(setCtx).catch(() => {});
  }, [draft.filtroMicro]);

  const contar = useCallback(async (filtros: ArchivoPlanoFiltros) => {
    setLoading(true);
    try {
      const res = await archivoPlanoApi.contar(filtros);
      setConteo(res);
      return res;
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error al contar', 'err');
      setConteo(null);
      return null;
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    if (ctx) contar(applied);
  }, [applied, ctx, contar]);

  const mostrarMicro = (ctx?.rol === 'JefeRed' || ctx?.rol === 'ConsultaUgel') && (ctx.microredes?.length ?? 0) > 0;
  const mostrarIpress =
    (ctx?.rol === 'JefeRed' || ctx?.rol === 'JefeMicrored' || ctx?.rol === 'ConsultaUgel') &&
    (ctx.ipress?.length ?? 0) > 0;

  const aplicar = () => setApplied({ ...draft });

  const exportar = (formato: 'txt' | 'excel') => {
    if (conteo && !conteo.puedeExportar) {
      notify(
        conteo.total === 0
          ? 'No hay registros con estos filtros'
          : `Demasiadas filas (${conteo.total.toLocaleString('es-PE')}). Acote el rango.`,
        'err'
      );
      return;
    }
    window.location.href = archivoPlanoApi.urlExportar(applied, formato);
  };

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <p className="text-xs font-medium text-slate-800">Exportar archivo plano — nominal HIS</p>
            <p className="mt-0.5 text-[11px] text-slate-500">
              Misma estructura que consulta ARCHIVO_PLANO (consolidado nominal). Alcance: {ctx?.alcanceTexto ?? '…'}
              {ctx?.maestroPacientesStaging != null && (
                <span className="ml-1 text-slate-400">
                  · Maestro pacientes: {ctx.maestroPacientesStaging.toLocaleString('es-PE')}
                </span>
              )}
            </p>
            {ctx?.avisoMaestro && (
              <p className="mt-1 text-[11px] text-amber-700">{ctx.avisoMaestro}</p>
            )}
          </div>
          <div className="flex shrink-0 flex-wrap gap-2">
            <button
              type="button"
              className="cred-btn-primary text-xs"
              disabled={loading || !conteo?.puedeExportar}
              onClick={() => exportar('txt')}
              title="Archivo plano tabulado (.txt)"
            >
              <i className="fas fa-file-alt" aria-hidden /> Archivo plano
            </button>
            <button
              type="button"
              className="cred-btn-success text-xs"
              disabled={loading || !conteo?.puedeExportar}
              onClick={() => exportar('excel')}
              title="Excel para otros análisis"
            >
              <i className="fas fa-file-excel" aria-hidden /> Excel
            </button>
          </div>
        </div>
      </div>

      <div className="cred-panel cred-panel-pad space-y-3">
        <div className="flex flex-wrap items-end gap-2">
          <label className="flex flex-col gap-0.5">
            <span className="text-[10px] font-medium uppercase tracking-wide text-slate-400">Fecha inicio</span>
            <input
              type="date"
              className="rounded border border-slate-200 px-2 py-1 text-xs"
              value={draft.fechaInicio}
              onChange={(e) => setDraft((d) => ({ ...d, fechaInicio: e.target.value }))}
            />
          </label>
          <label className="flex flex-col gap-0.5">
            <span className="text-[10px] font-medium uppercase tracking-wide text-slate-400">Fecha final</span>
            <input
              type="date"
              className="rounded border border-slate-200 px-2 py-1 text-xs"
              value={draft.fechaFin}
              onChange={(e) => setDraft((d) => ({ ...d, fechaFin: e.target.value }))}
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

          <label className="flex min-w-[10rem] flex-1 flex-col gap-0.5">
            <span className="text-[10px] font-medium uppercase tracking-wide text-slate-400">Paciente (DNI o nombre)</span>
            <input
              type="search"
              placeholder="Opcional — filtra un niño"
              className="rounded border border-slate-200 px-2 py-1 text-xs"
              value={draft.q ?? ''}
              onKeyDown={(e) => e.key === 'Enter' && (e.preventDefault(), aplicar())}
              onChange={(e) => setDraft((d) => ({ ...d, q: e.target.value }))}
            />
          </label>

          <div className="cred-filter-actions">
            <button type="button" className="cred-btn-primary text-xs" disabled={loading} onClick={aplicar}>
              {loading ? '…' : 'Aplicar'}
            </button>
          </div>
        </div>

        <div className="rounded border border-slate-100 bg-slate-50/80 px-3 py-2 text-[11px] text-slate-600">
          {loading && 'Contando registros…'}
          {!loading && conteo && (
            <>
              <strong className="tabular-nums">{conteo.total.toLocaleString('es-PE')}</strong> filas en el rango
              {conteo.total > conteo.maxPermitido && (
                <span className="ml-1 text-amber-700">
                  — acote fechas o IPRESS (máx. {conteo.maxPermitido.toLocaleString('es-PE')})
                </span>
              )}
              {conteo.total === 0 && (
                <span className="ml-1 text-slate-400">— verifique fechas o importe nominal en staging</span>
              )}
            </>
          )}
        </div>

        <p className="text-[10px] leading-relaxed text-slate-400">
          Columnas: microred, establecimiento, fecha, paciente, DX/LAB, lote-página-registro, personal, etc.
          Use <strong>Archivo plano</strong> para reenviar a digitadores; <strong>Excel</strong> para otros cruces.
        </p>
      </div>
    </div>
  );
}
