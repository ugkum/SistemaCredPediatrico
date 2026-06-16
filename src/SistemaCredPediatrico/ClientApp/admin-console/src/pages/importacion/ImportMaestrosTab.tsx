import { HistorialTable } from '../../components/HistorialTable';
import { SplitPanel } from '../../components/SplitPanel';
import { SyncCredPanel } from '../../components/SyncCredPanel';
import { UploadRow } from '../../components/UploadRow';
import type { HistorialItem, ImportacionContexto } from '../../types';
import { filtrarHistorial, jobBusy, MAESTROS } from './importacionUtils';

interface Props {
  ctx: ImportacionContexto;
  historial: HistorialItem[];
  onSync: () => Promise<void>;
  onUploadMaestro: (api: (typeof MAESTROS)[number]['api'], label: string, file: File) => Promise<void>;
}

export function ImportMaestrosTab({ ctx, historial, onSync, onUploadMaestro }: Props) {
  const busyUpload =
    jobBusy(ctx.cargas.maestroPaciente) ||
    jobBusy(ctx.cargas.maestroPersonal) ||
    jobBusy(ctx.cargas.maestroRegistrador) ||
    jobBusy(ctx.cargas.nominal);

  return (
    <div className="space-y-2">
      <SyncCredPanel
        staging={ctx.staging}
        job={ctx.cargas.sincronizarCred}
        busyUpload={busyUpload}
        onSync={onSync}
      />
      <SplitPanel
        sideTitle="Historial maestros"
        main={
          <div className="cred-panel h-full">
            <p className="border-b border-slate-100 px-3 py-1.5 text-[10px] font-medium uppercase tracking-wide text-slate-400">
              Subir CSV maestros
            </p>
            {MAESTROS.map((m) => {
              const job = ctx.cargas[m.ctxKey];
              return (
                <UploadRow
                  key={m.api}
                  label={m.label}
                  hint={m.hint}
                  busy={jobBusy(job)}
                  fase={job?.faseActual}
                  pct={job?.progresoPorcentaje ?? 0}
                  error={job?.estado === 'Error' ? job.mensajeError : undefined}
                  color={m.color}
                  onUpload={(file) => onUploadMaestro(m.api, m.label, file)}
                />
              );
            })}
          </div>
        }
        side={<HistorialTable items={filtrarHistorial(historial, 'maestros')} maxHeight="min(42vh, 380px)" />}
      />
    </div>
  );
}
