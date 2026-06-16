import { HistorialTable } from '../../components/HistorialTable';
import { SplitPanel } from '../../components/SplitPanel';
import { SyncCredPanel } from '../../components/SyncCredPanel';
import { UploadRow } from '../../components/UploadRow';
import type { HistorialItem, ImportacionContexto } from '../../types';
import { filtrarHistorial, jobBusy } from './importacionUtils';

interface Props {
  ctx: ImportacionContexto;
  historial: HistorialItem[];
  onSync: () => Promise<void>;
  onUploadNominal: (file: File) => Promise<void>;
}

export function ImportNominalTab({ ctx, historial, onSync, onUploadNominal }: Props) {
  const nominalJob = ctx.cargas.nominal;

  return (
    <div className="space-y-2">
      <SyncCredPanel
        staging={ctx.staging}
        job={ctx.cargas.sincronizarCred}
        busyUpload={jobBusy(nominalJob)}
        onSync={onSync}
      />
      <SplitPanel
        sideTitle="Historial nominal"
        main={
          <div className="cred-panel h-full">
            <p className="border-b border-slate-100 px-3 py-1.5 text-[10px] font-medium uppercase tracking-wide text-slate-400">
              Nominal del periodo
            </p>
            <UploadRow
              label="Nominal del mes"
              hint="NOMINAL_*.csv — solo staging; sincronice con el botón verde"
              busy={jobBusy(nominalJob)}
              fase={nominalJob?.faseActual}
              pct={nominalJob?.progresoPorcentaje ?? 0}
              error={
                nominalJob?.estado === 'Error'
                  ? nominalJob.mensajeError
                  : nominalJob?.completado && nominalJob.estado === 'Completado' && (nominalJob.nominalCargado ?? 0) === 0
                    ? 'La carga terminó pero no se importó ningún registro nominal. Revise el archivo CSV.'
                    : undefined
              }
              color="green"
              onUpload={onUploadNominal}
            />
          </div>
        }
        side={<HistorialTable items={filtrarHistorial(historial, 'nominal')} maxHeight="min(42vh, 380px)" variant="nominal" />}
      />
    </div>
  );
}
