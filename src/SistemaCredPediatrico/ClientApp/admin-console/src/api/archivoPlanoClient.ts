import type { ArchivoPlanoConteo, ArchivoPlanoContexto } from '../types';
import { apiRequest, buildQuery } from './http';

export interface ArchivoPlanoFiltros {
  fechaInicio: string;
  fechaFin: string;
  q?: string;
  filtroMicro?: number;
  filtroIpress?: number;
}

export const archivoPlanoApi = {
  contexto: (filtroMicro?: number) =>
    apiRequest<ArchivoPlanoContexto>(`/api/cred/archivo-plano/contexto${buildQuery({ filtroMicro })}`),

  contar: (params: ArchivoPlanoFiltros) =>
    apiRequest<ArchivoPlanoConteo>(`/api/cred/archivo-plano/contar${buildQuery({
      fechaInicio: params.fechaInicio,
      fechaFin: params.fechaFin,
      q: params.q,
      filtroMicro: params.filtroMicro,
      filtroIpress: params.filtroIpress
    })}`),

  urlExportar: (params: ArchivoPlanoFiltros, formato: 'txt' | 'excel') =>
    `/api/cred/archivo-plano/export${buildQuery({
      fechaInicio: params.fechaInicio,
      fechaFin: params.fechaFin,
      formato,
      q: params.q,
      filtroMicro: params.filtroMicro,
      filtroIpress: params.filtroIpress
    })}`
};
