import type {
  CalidadAnalisis,
  CalidadContexto,
  CalidadObservacionesPagina,
  CalidadResumen
} from '../types';
import { apiRequest, buildQuery } from './http';

export const calidadApi = {
  contexto: (filtroMicro?: number, filtroIpress?: number) =>
    apiRequest<CalidadContexto>(
      `/api/cred/calidad/contexto${buildQuery({ filtroMicro, filtroIpress })}`
    ),
  analizar: (params: {
    anio: number;
    mes: number;
    categoria?: string;
    q?: string;
    pagina?: number;
    tamano?: number;
    filtroMicro?: number;
    filtroIpress?: number;
  }) =>
    apiRequest<CalidadAnalisis>(
      `/api/cred/calidad/analizar${buildQuery({
        anio: params.anio,
        mes: params.mes,
        categoria: params.categoria,
        q: params.q,
        pagina: params.pagina ?? 1,
        tamano: params.tamano ?? 40,
        filtroMicro: params.filtroMicro,
        filtroIpress: params.filtroIpress
      })}`
    ),
  resumen: (anio: number, mes: number, filtroMicro?: number, filtroIpress?: number) =>
    apiRequest<CalidadResumen>(
      `/api/cred/calidad/resumen${buildQuery({ anio, mes, filtroMicro, filtroIpress })}`
    ),
  observaciones: (params: {
    anio: number;
    mes: number;
    categoria?: string;
    q?: string;
    pagina?: number;
    tamano?: number;
    filtroMicro?: number;
    filtroIpress?: number;
  }) =>
    apiRequest<CalidadObservacionesPagina>(
      `/api/cred/calidad/observaciones${buildQuery({
        anio: params.anio,
        mes: params.mes,
        categoria: params.categoria,
        q: params.q,
        pagina: params.pagina ?? 1,
        tamano: params.tamano ?? 40,
        filtroMicro: params.filtroMicro,
        filtroIpress: params.filtroIpress
      })}`
    ),

  urlExportar: (params: {
    anio: number;
    mes: number;
    categoria?: string;
    q?: string;
    filtroMicro?: number;
    filtroIpress?: number;
  }) => `/api/cred/calidad/export${buildQuery(params)}`
};
