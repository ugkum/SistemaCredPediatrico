import { useState } from 'react';
import { AsyncProgressBar } from './AsyncProgressBar';
import type { JobProgreso } from '../types';

interface Props {
  job: JobProgreso;
  onCancel: () => Promise<void>;
}

export function ActiveJobBanner({ job, onCancel }: Props) {
  const [cancelling, setCancelling] = useState(false);

  return (
    <div className="cred-panel cred-panel-pad border-amber-200 bg-amber-50/60">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="min-w-0 flex-1">
          <p className="text-xs font-medium text-amber-900">
            Proceso en curso #{job.idImportacion} — {job.tipo ?? 'Importación'}
          </p>
          <p className="text-[10px] text-amber-800/80">
            Si lleva mucho tiempo en 95%, cancele y use solo staging + Sincronizar CRED.
          </p>
        </div>
        <button
          type="button"
          className="cred-btn-danger px-3 py-1.5 text-xs"
          disabled={cancelling}
          onClick={async () => {
            if (!window.confirm('¿Cancelar este proceso?')) return;
            setCancelling(true);
            try {
              await onCancel();
            } finally {
              setCancelling(false);
            }
          }}
        >
          {cancelling ? 'Cancelando…' : 'Cancelar proceso'}
        </button>
      </div>
      <div className="mt-2">
        <AsyncProgressBar
          label={job.faseActual ?? 'En proceso…'}
          pct={job.progresoPorcentaje ?? 0}
          active
          tone="primary"
        />
      </div>
    </div>
  );
}
