import type {
  HistorialItem,
  ImportacionContexto,
  ImportacionTab,
  JobProgreso,
  MaestroUploadConfig,
  StagingResumen
} from '../../types';

export const MAESTROS: MaestroUploadConfig[] = [
  {
    api: 'maestro-paciente',
    label: 'Paciente',
    hint: 'MAESTRO_PACIENTE.csv',
    ctxKey: 'maestroPaciente',
    color: 'blue'
  },
  {
    api: 'maestro-personal',
    label: 'Personal',
    hint: 'MAESTRO_PERSONAL.csv',
    ctxKey: 'maestroPersonal',
    color: 'teal'
  },
  {
    api: 'maestro-registrador',
    label: 'Registrador',
    hint: 'MAESTRO_REGISTRADOR.csv',
    ctxKey: 'maestroRegistrador',
    color: 'amber'
  }
];

export const IMPORT_TABS: { id: ImportacionTab; label: string }[] = [
  { id: 'maestros', label: 'Maestros' },
  { id: 'nominal', label: 'Nominal' },
  { id: 'limpieza', label: 'Limpieza' },
  { id: 'historial', label: 'Historial' }
];

export function jobBusy(j?: JobProgreso | null): boolean {
  return !!j?.activo && !j.completado && j.estado !== 'Cancelado';
}

export function anyJobBusy(ctx: ImportacionContexto | null): boolean {
  if (!ctx) return false;
  const { cargas } = ctx;
  return (
    jobBusy(cargas.maestroPaciente) ||
    jobBusy(cargas.maestroPersonal) ||
    jobBusy(cargas.maestroRegistrador) ||
    jobBusy(cargas.nominal) ||
    jobBusy(cargas.sincronizarCred)
  );
}

export function filtrarHistorial(
  items: HistorialItem[],
  tipo: 'maestros' | 'nominal' | 'all'
): HistorialItem[] {
  if (tipo === 'all') return items;
  if (tipo === 'nominal') return items.filter((h) => h.tipoCarga?.includes('Nominal'));
  return items.filter((h) => h.tipoCarga?.startsWith('Maestro'));
}

export function parseImportTabFromUrl(): ImportacionTab | null {
  const t = new URLSearchParams(window.location.search).get('tab');
  if (t === 'limpieza' || t === 'nominal' || t === 'historial' || t === 'maestros') return t;
  return null;
}

export function syncImportTabToUrl(tab: ImportacionTab) {
  const url = new URL(window.location.href);
  url.searchParams.set('tab', tab);
  window.history.replaceState({}, '', url);
}

export interface FlowStep {
  id: number;
  label: string;
  done: boolean;
  active: boolean;
}

export function buildFlowSteps(staging: StagingResumen): FlowStep[] {
  const maestrosOk =
    staging.pacientes > 0 && staging.personal > 0 && staging.registradores > 0;
  const nominalOk = staging.nominal > 0 || staging.nominalPendiente > 0;
  const syncReady = maestrosOk && staging.nominalPendiente > 0;

  return [
    {
      id: 1,
      label: 'Maestros',
      done: maestrosOk,
      active: !maestrosOk
    },
    {
      id: 2,
      label: 'Nominal',
      done: nominalOk,
      active: maestrosOk && !nominalOk
    },
    {
      id: 3,
      label: 'Sincronizar',
      done: false,
      active: syncReady
    }
  ];
}

export function stagingTotal(panel: { stagingPacientes: number; stagingPersonal: number; stagingRegistradores: number; stagingNominal: number }) {
  return panel.stagingPacientes + panel.stagingPersonal + panel.stagingRegistradores + panel.stagingNominal;
}
