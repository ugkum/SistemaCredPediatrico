import type { RegistroCredContexto, RegistroCredPagina } from '../types';
import { apiRequest, buildQuery } from './http';

export const registroCredApi = {
  contexto: (filtroMicro?: number) =>
    apiRequest<RegistroCredContexto>(`/api/cred/registro/contexto${buildQuery({ filtroMicro })}`),

  listar: (params: {
    pagina?: number;
    grupoEdad?: string;
    buscar?: string;
    filtroMicro?: number;
    filtroIpress?: number;
    filtroAnio?: number;
    filtroMes?: number;
    filtroDia?: number;
    tamano?: number;
  }) =>
    apiRequest<RegistroCredPagina>(
      `/api/cred/registro${buildQuery({
        pagina: params.pagina ?? 1,
        grupoEdad: params.grupoEdad,
        buscar: params.buscar,
        filtroMicro: params.filtroMicro,
        filtroIpress: params.filtroIpress,
        filtroAnio: params.filtroAnio,
        filtroMes: params.filtroMes,
        filtroDia: params.filtroDia,
        tamano: params.tamano ?? 25
      })}`
    ),

  urlExportar: (params: {
    filtroMicro?: number;
    filtroIpress?: number;
    filtroAnio?: number;
    filtroMes?: number;
    filtroDia?: number;
  }) => `/api/cred/registro/export${buildQuery(params)}`
};
