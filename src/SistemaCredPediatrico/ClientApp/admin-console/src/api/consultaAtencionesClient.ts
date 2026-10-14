import type {
  ConsultaAtencionesContexto,
  ConsultaAtencionesResultado
} from '../types';
import { apiRequest, buildQuery } from './http';

export interface ConsultaAtencionesFiltros {
  dni?: string;
  apellido?: string;
  filtroMicro?: number;
  filtroIpress?: number;
}

export const consultaAtencionesApi = {
  contexto: (filtroMicro?: number) =>
    apiRequest<ConsultaAtencionesContexto>(
      `/api/cred/consulta-atenciones/contexto${buildQuery({ filtroMicro })}`
    ),

  buscar: (params: ConsultaAtencionesFiltros) =>
    apiRequest<ConsultaAtencionesResultado>(
      `/api/cred/consulta-atenciones/buscar${buildQuery({
        dni: params.dni,
        apellido: params.apellido,
        filtroMicro: params.filtroMicro,
        filtroIpress: params.filtroIpress
      })}`
    )
};
