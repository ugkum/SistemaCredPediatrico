import type { SeguimientoModuloContexto, SeguimientoModuloPagina } from '../types';
import { apiRequest, buildQuery } from './http';

export type SeguimientoModulo = 'vacunas' | 'anemia' | 'suplementacion';

export interface SeguimientoListarParams {
  anio: number;
  mes: number;
  dia?: number;
  tab?: string;
  q?: string;
  pagina?: number;
  tamano?: number;
  filtroMicro?: number;
  filtroIpress?: number;
}

export const seguimientoApi = {
  contexto: (
    modulo: SeguimientoModulo,
    params?: { tab?: string; filtroMicro?: number; filtroIpress?: number }
  ) =>
    apiRequest<SeguimientoModuloContexto>(
      `/api/cred/seguimiento/${modulo}/contexto${buildQuery(params ?? {})}`
    ),

  listar: (modulo: SeguimientoModulo, params: SeguimientoListarParams) =>
    apiRequest<SeguimientoModuloPagina>(`/api/cred/seguimiento/${modulo}${buildQuery(params)}`),

  urlExportar: (modulo: SeguimientoModulo, params: Omit<SeguimientoListarParams, 'pagina' | 'tamano'>) => {
    const q = buildQuery(params);
    return `/api/cred/seguimiento/${modulo}/export${q}`;
  }
};
