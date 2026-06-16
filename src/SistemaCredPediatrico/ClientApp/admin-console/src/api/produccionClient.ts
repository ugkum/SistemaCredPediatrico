import type { ProduccionDashboard } from '../types';
import { apiRequest, buildQuery } from './http';

export type ProduccionTipo = 'personal' | 'registrador';
export type ProduccionGranularidad = 'dia' | 'semana' | 'mes' | 'turno';

export interface ProduccionFiltrosQuery {
  tipo: ProduccionTipo;
  filtroMicro?: number;
  filtroIpress?: number;
  filtroAnio?: number;
  filtroMes?: number;
  filtroDia?: number;
  granularidad?: ProduccionGranularidad;
}

export const produccionApi = {
  dashboard: (f: ProduccionFiltrosQuery) =>
    apiRequest<ProduccionDashboard>(`/api/produccion/dashboard${buildQuery(f)}`),

  sincronizar: () =>
    apiRequest<{ ok: boolean; mensaje: string; nuevas: number }>('/api/produccion/sincronizar', {
      method: 'POST'
    })
};
