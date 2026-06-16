import type { MaestrosNacionalContexto, MaestrosNacionalProgreso } from '../types';
import { apiRequest } from './http';

export const maestrosNacionalApi = {
  contexto: () => apiRequest<MaestrosNacionalContexto>('/api/his/maestros-nacional/contexto'),
  progreso: (id: number) =>
    apiRequest<MaestrosNacionalProgreso>(`/api/his/maestros-nacional/progreso/${id}`),
  cargarTodos: () =>
    apiRequest<{ id: number; mensaje: string }>('/api/his/maestros-nacional/cargar-todos', { method: 'POST' }),
  sincronizarOrganizacion: () =>
    apiRequest<{ mensaje: string }>('/api/his/maestros-nacional/sincronizar-organizacion', { method: 'POST' })
};
