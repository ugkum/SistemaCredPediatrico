import type { CalendarioContexto, CalendarioEvento, CalendarioEventosRespuesta } from '../types';
import { apiRequest, buildQuery } from './http';

export const calendarioApi = {
  contexto: (filtroMicro?: number) =>
    apiRequest<CalendarioContexto>(`/api/cred/calendario/contexto${buildQuery({ filtroMicro })}`),

  eventos: (
    params: {
      anio: number;
      mes: number;
      filtroMicro?: number;
      filtroIpress?: number;
    },
    signal?: AbortSignal
  ) =>
    apiRequest<CalendarioEventosRespuesta>(
      `/api/cred/calendario/eventos${buildQuery(params)}`,
      { signal }
    ),

  detalle: (id: number) => apiRequest<CalendarioEvento>(`/api/cred/calendario/eventos/${id}`)
};
