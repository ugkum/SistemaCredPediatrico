import type {
  GestionPanel,
  HistorialItem,
  ImportacionContexto,
  JobProgreso,
  MaestroApiSlug,
  MensajeApi
} from '../types';
import { apiRequest } from './http';

export type GestionLimpiarAccion =
  | 'maestros-staging'
  | 'pacientes-staging'
  | 'personal-staging'
  | 'registradores-staging'
  | 'pacientes-importados'
  | 'nominal-mes';

export interface LimpiarNominalMesBody {
  anio: number;
  mes: number;
}

export const importacionApi = {
  contexto: () => apiRequest<ImportacionContexto>('/api/his/importacion/contexto'),

  historial: () => apiRequest<HistorialItem[]>('/api/his/importacion/historial'),

  progresoTipo: (tipo: string) =>
    apiRequest<JobProgreso & { activo: boolean }>(`/api/his/importacion/progreso/tipo/${tipo}`),

  subirMaestro: (tipo: MaestroApiSlug, file: File) => {
    const fd = new FormData();
    fd.append('archivo', file);
    return apiRequest<MensajeApi & { idImportacion: number }>(`/api/his/importacion/${tipo}`, {
      method: 'POST',
      body: fd
    });
  },

  subirNominal: (file: File) => {
    const fd = new FormData();
    fd.append('archivo', file);
    return apiRequest<MensajeApi & { idImportacion: number }>(
      '/api/his/importacion/nominal?procesar=false',
      { method: 'POST', body: fd }
    );
  },

  sincronizarCred: () =>
    apiRequest<MensajeApi & { idImportacion: number }>('/api/his/importacion/sincronizar-cred', {
      method: 'POST'
    }),

  cancelar: (id?: number, tipo?: string) => {
    const q = new URLSearchParams();
    if (id) q.set('id', String(id));
    if (tipo) q.set('tipo', tipo);
    const qs = q.toString();
    return apiRequest<MensajeApi>(`/api/his/importacion/cancelar${qs ? `?${qs}` : ''}`, {
      method: 'POST'
    });
  },

  panel: () => apiRequest<GestionPanel>('/api/his/gestion/panel'),

  limpiar: (accion: GestionLimpiarAccion, body?: LimpiarNominalMesBody) =>
    apiRequest<MensajeApi>(`/api/his/gestion/limpiar/${accion}`, {
      method: 'POST',
      headers: body ? { 'Content-Type': 'application/json' } : undefined,
      body: body ? JSON.stringify(body) : undefined
    })
};
