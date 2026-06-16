import { AsyncProgressBar } from './AsyncProgressBar';
import type { JobProgreso, StagingResumen } from '../types';

interface Props {
  staging: StagingResumen;
  job?: JobProgreso | null;
  onSync: () => Promise<void>;
  busyUpload: boolean;
}

interface CheckItem {
  label: string;
  ok: boolean;
  count: number;
}

export function SyncCredPanel({ staging, job, onSync, busyUpload }: Props) {
  const syncBusy = !!job?.activo && !job.completado;
  const syncDone = job?.estado === 'Completado';
  const syncError = job?.estado === 'Error';

  const checks: CheckItem[] = [
    { label: 'Paciente', ok: staging.pacientes > 0, count: staging.pacientes },
    { label: 'Personal', ok: staging.personal > 0, count: staging.personal },
    { label: 'Registrador', ok: staging.registradores > 0, count: staging.registradores },
    { label: 'Nominal pend.', ok: staging.nominalPendiente > 0, count: staging.nominalPendiente }
  ];

  const listo =
    staging.pacientes > 0 && staging.nominalPendiente > 0 && !syncBusy && !busyUpload;

  const hint = !checks[0].ok
    ? 'Suba MAESTRO_PACIENTE primero.'
    : !checks[3].ok
      ? 'Suba al menos un NOMINAL en la pestaña Nominal.'
      : 'Ejecute la sincronización cuando termine de subir todo.';

  return (
    <div className="cred-panel cred-panel-pad border-emerald-100 bg-gradient-to-br from-emerald-50/50 to-white">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0 flex-1">
          <p className="text-xs font-medium text-slate-800">Sincronizar CRED al sistema</p>
          <p className="mt-0.5 text-[11px] text-slate-500">{hint}</p>

          <ul className="mt-2 flex flex-wrap gap-1.5">
            {checks.map((c) => (
              <li
                key={c.label}
                className={`inline-flex items-center gap-1 rounded px-1.5 py-0.5 text-[10px] font-medium tabular-nums ${
                  c.ok ? 'bg-emerald-100 text-emerald-800' : 'bg-slate-100 text-slate-500'
                }`}
                title={`${c.label}: ${c.count.toLocaleString('es-PE')}`}
              >
                <span className={c.ok ? 'text-emerald-600' : 'text-slate-400'}>{c.ok ? '✓' : '○'}</span>
                {c.label}
                <span className="opacity-70">({c.count.toLocaleString('es-PE')})</span>
              </li>
            ))}
          </ul>

          <p className="mt-1.5 text-[10px] text-slate-400">
            {staging.pacientesSistema.toLocaleString('es-PE')} pacientes ya en sistema clínico · auto-sync cada 2 h si hay pendiente
          </p>
        </div>
        <button
          type="button"
          className="cred-btn-primary px-4 py-2 text-xs shadow-sm"
          disabled={!listo}
          title={listo ? 'Procesar staging → CRED' : 'Complete maestros y nominal primero'}
          onClick={() => onSync().catch(() => {})}
        >
          {syncBusy ? (
            <>
              <i className="fas fa-circle-notch fa-spin mr-1" aria-hidden /> Sincronizando…
            </>
          ) : (
            <>
              <i className="fas fa-sync-alt mr-1" aria-hidden /> Sincronizar CRED
            </>
          )}
        </button>
      </div>

      {(syncBusy || syncDone || syncError) && job && (
        <div className="mt-2 border-t border-emerald-100/80 pt-2">
          <AsyncProgressBar
            label={job.faseActual ?? 'Sincronizando CRED…'}
            pct={job.progresoPorcentaje ?? 0}
            active={syncBusy}
            done={syncDone}
            tone="primary"
          />
          {syncError && job.mensajeError && (
            <p className="mt-1 text-[10px] text-red-600">{job.mensajeError}</p>
          )}
          {syncDone && (
            <p className="mt-1 text-[10px] text-emerald-700">
              Listo — {job.pacientesProcesados ?? 0} pacientes, {job.controlesProcesados ?? 0} controles.
            </p>
          )}
        </div>
      )}
    </div>
  );
}
