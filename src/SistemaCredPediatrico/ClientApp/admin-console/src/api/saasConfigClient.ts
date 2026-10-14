import type { SaasConfiguracionPago, SaasConfiguracionPagoGuardar } from '../types';
import { apiRequest } from './http';

export const saasConfigApi = {
  obtener: () => apiRequest<SaasConfiguracionPago>('/api/saas/configuracion'),
  guardar: (body: SaasConfiguracionPagoGuardar) =>
    apiRequest<{ ok: boolean; mensaje: string; configuracion: SaasConfiguracionPago }>('/api/saas/configuracion', {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body)
    })
};
