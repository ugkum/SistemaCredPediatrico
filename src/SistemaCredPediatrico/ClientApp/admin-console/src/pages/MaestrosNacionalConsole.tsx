import { useCallback, useEffect, useState } from 'react';
import { maestrosNacionalApi } from '../api/client';
import { JobProgress } from '../components/JobProgress';
import { MetricStrip } from '../components/MetricStrip';
import { Toast } from '../components/Toast';
import type { MaestrosNacionalContexto, MaestrosNacionalProgreso } from '../types';

export function MaestrosNacionalConsole() {
  const [ctx, setCtx] = useState<MaestrosNacionalContexto | null>(null);
  const [progreso, setProgreso] = useState<MaestrosNacionalProgreso | null>(null);
  const [loading, setLoading] = useState(false);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);

  const refresh = useCallback(async () => {
    const c = await maestrosNacionalApi.contexto();
    setCtx(c);
    if (c.cargaActivaId) setProgreso(await maestrosNacionalApi.progreso(c.cargaActivaId));
    else setProgreso(null);
  }, []);

  useEffect(() => {
    refresh().catch((e) => setToast({ type: 'err', msg: e.message }));
  }, [refresh]);

  useEffect(() => {
    if (!ctx?.cargaActivaId) return;
    const id = setInterval(() => refresh().catch(() => {}), 2500);
    return () => clearInterval(id);
  }, [ctx?.cargaActivaId, refresh]);

  const notify = (msg: string, type: 'ok' | 'err' = 'ok') => {
    setToast({ type, msg });
    setTimeout(() => setToast(null), 4000);
  };

  const busy = !!ctx?.cargaActivaId && progreso && !progreso.completado;

  const run = async (fn: () => Promise<{ mensaje: string }>) => {
    setLoading(true);
    try {
      notify((await fn()).mensaje);
      await refresh();
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error', 'err');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      {ctx && (
        <MetricStrip
          items={[
            { label: 'IPRESS', value: ctx.ultimaCarga?.establecimientos ?? '—' },
            { label: 'UPS', value: ctx.ultimaCarga?.ups ?? '—' },
            { label: 'CPMS', value: ctx.ultimaCarga?.cpms ?? '—' },
            { label: 'Catálogos', value: ctx.ultimaCarga?.catalogos ?? '—' },
            { label: 'Estado', value: ctx.cargados ? 'OK' : 'Pend.' }
          ]}
        />
      )}

      <div className="cred-panel cred-panel-pad space-y-2">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <p className="truncate text-[11px] text-slate-500">
            Carpeta: <code className="text-slate-600">{ctx?.carpeta ?? '…'}</code>
          </p>
          <div className="flex gap-1">
            <button
              type="button"
              className="cred-btn-primary"
              disabled={loading || !!busy}
              onClick={() => run(async () => maestrosNacionalApi.cargarTodos())}
            >
              {busy ? 'Cargando…' : 'Cargar maestros'}
            </button>
            <button
              type="button"
              className="cred-btn-ghost"
              disabled={loading || !!busy}
              onClick={() => run(maestrosNacionalApi.sincronizarOrganizacion)}
            >
              Sync organización
            </button>
          </div>
        </div>

        {progreso && (
          <>
            <JobProgress
              fase={progreso.faseActual}
              pct={progreso.progresoPorcentaje}
              error={progreso.estado === 'Error' ? progreso.mensajeError : undefined}
              active={!!busy}
              color="blue"
            />
            {busy && (
              <div className="flex flex-wrap gap-3 text-[10px] text-slate-500">
                <span>Est: {progreso.establecimientos}</span>
                <span>UPS: {progreso.ups}</span>
                <span>CPMS: {progreso.cpms}</span>
                <span>Cat: {progreso.catalogos}</span>
              </div>
            )}
          </>
        )}
      </div>

      {ctx && ctx.archivos.length > 0 && (
        <div className="cred-panel cred-scroll cred-panel-pad" style={{ maxHeight: 'min(35vh, 280px)' }}>
          <p className="mb-1 text-[10px] font-medium uppercase tracking-wide text-slate-400">
            CSV detectados ({ctx.archivos.length})
          </p>
          <ul className="space-y-0.5 font-mono text-[11px] text-slate-600">
            {ctx.archivos.map((f) => (
              <li key={f} className="truncate">
                {f}
              </li>
            ))}
          </ul>
        </div>
      )}
    </div>
  );
}
