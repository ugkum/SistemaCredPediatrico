import type { ControlCredContexto, ControlCredPagina } from '../types';
import { apiRequest, buildQuery } from './http';

export interface ControlCredFiltros {
  q?: string;
  fnacDesde?: string;
  fnacHasta?: string;
  pagina?: number;
  tamano?: number;
  filtroMicro?: number;
  filtroIpress?: number;
}

export const controlCredApi = {
  contexto: (filtroMicro?: number, filtroIpress?: number) =>
    apiRequest<ControlCredContexto>(
      `/api/cred/control-seguimiento/contexto${buildQuery({ filtroMicro, filtroIpress })}`
    ),

  listar: (params: ControlCredFiltros) =>
    apiRequest<ControlCredPagina>(
      `/api/cred/control-seguimiento${buildQuery({
        q: params.q?.trim() || undefined,
        fnacDesde: params.fnacDesde,
        fnacHasta: params.fnacHasta,
        pagina: params.pagina,
        tamano: params.tamano,
        filtroMicro: params.filtroMicro,
        filtroIpress: params.filtroIpress
      })}`
    ),

  urlExportar: (params: ControlCredFiltros) =>
    `/api/cred/control-seguimiento/export${buildQuery({
      q: params.q?.trim() || undefined,
      fnacDesde: params.fnacDesde,
      fnacHasta: params.fnacHasta,
      filtroMicro: params.filtroMicro,
      filtroIpress: params.filtroIpress
    })}`
};
