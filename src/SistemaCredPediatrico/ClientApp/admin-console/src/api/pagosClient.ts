import type { PagoOpciones, RedPago, RegistrarPagoManual, CulqiIniciarPago } from '../types';

import { apiRequest } from './http';



export const pagosApi = {

  opciones: () => apiRequest<PagoOpciones>('/api/saas/pagos/opciones'),

  registrarManual: (body: RegistrarPagoManual) =>

    apiRequest<{ ok: boolean; mensaje: string; pago: RedPago }>('/api/saas/pagos/registrar-manual', {

      method: 'POST',

      headers: { 'Content-Type': 'application/json' },

      body: JSON.stringify(body)

    }),

  pendientes: () => apiRequest<RedPago[]>('/api/saas/pagos/pendientes'),
  misPagos: () => apiRequest<RedPago[]>('/api/saas/pagos/mis-pagos'),
  culqiIniciar: (meses: number, usarOrden: boolean) =>
    apiRequest<CulqiIniciarPago>('/api/saas/pagos/culqi/iniciar', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ meses, usarOrden })
    }),
  culqiCargo: (tokenId: string, meses: number, email?: string) =>
    apiRequest<{ ok: boolean; mensaje: string }>('/api/saas/pagos/culqi/cargo', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ tokenId, meses, email })
    }),
  culqiOrden: (orderId: string, meses: number) =>
    apiRequest<{ ok: boolean; mensaje: string }>('/api/saas/pagos/culqi/orden', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ orderId, meses })
    }),

  aprobar: (idPago: number, notas?: string) =>

    apiRequest<{ ok: boolean; mensaje: string }>(`/api/saas/pagos/${idPago}/aprobar`, {

      method: 'POST',

      headers: { 'Content-Type': 'application/json' },

      body: JSON.stringify({ notas })

    }),

  rechazar: (idPago: number, notas?: string) =>

    apiRequest<{ ok: boolean; mensaje: string }>(`/api/saas/pagos/${idPago}/rechazar`, {

      method: 'POST',

      headers: { 'Content-Type': 'application/json' },

      body: JSON.stringify({ notas })

    })

};

