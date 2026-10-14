import type { LicenciaAcceso, RedLicencia, RedLicenciaGuardar } from '../types';
import { apiRequest, buildQuery } from './http';

export const licenciasApi = {
  miRed: () => apiRequest<LicenciaAcceso>('/api/saas/licencia/mi-red'),
  listar: (q?: string) => apiRequest<RedLicencia[]>(`/api/saas/licencias${buildQuery({ q })}`),
  guardar: (idRed: number, body: RedLicenciaGuardar) =>
    apiRequest<{ ok: boolean; mensaje: string }>(`/api/saas/licencias/${idRed}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body)
    }),
  extender: (idRed: number, meses: number) =>
    apiRequest<{ ok: boolean; mensaje: string; fechaFin?: string }>(`/api/saas/licencias/${idRed}/extender`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ meses })
    }),
  suspender: (idRed: number, suspendido: boolean) =>
    apiRequest<{ ok: boolean; mensaje: string; estado: string }>(`/api/saas/licencias/${idRed}/suspender`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ suspendido })
    })
};
