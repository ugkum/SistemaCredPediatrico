import type { IndicadoresBucalDashboard } from '../types';
import { apiRequest, buildQuery, JSON_ACCEPT } from './http';

export interface BucalFiltrosQuery {
  anio?: number;
  mes?: number;
  filtroMicro?: number;
  filtroIpress?: number;
}

export const indicadoresBucalApi = {
  dashboard: (f: BucalFiltrosQuery) =>
    apiRequest<IndicadoresBucalDashboard>(`/api/indicadores-bucal/dashboard${buildQuery(f)}`)
};

export interface BucalMetaItem {
  id: number;
  anio: number;
  idIndicador: string;
  idMeta: string;
  claveGrafico: string;
  claveCategoria: string;
  descripcion: string;
  valorMeta: number;
  indicadorTitulo?: string;
}

export interface BucalMetaImportResult {
  anio: number;
  insertadas: number;
  actualizadas: number;
  omitidas: number;
  advertencias: string[];
  items: BucalMetaItem[];
}

export const indicadoresBucalMetaApi = {
  listar: (anio: number) =>
    apiRequest<{ anio: number; items: BucalMetaItem[] }>(`/api/indicadores-bucal/metas${buildQuery({ anio })}`),

  guardar: (anio: number, items: { idMeta: string; valorMeta: number }[]) =>
    apiRequest<{ ok: boolean; items: BucalMetaItem[] }>('/api/indicadores-bucal/metas', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Accept: JSON_ACCEPT },
      body: JSON.stringify({ anio, items })
    }),

  importar: async (file: File, anio: number): Promise<BucalMetaImportResult> => {
    const fd = new FormData();
    fd.append('archivo', file);
    const res = await fetch(`/api/indicadores-bucal/metas/importar${buildQuery({ anio })}`, {
      method: 'POST',
      credentials: 'include',
      body: fd
    });
    if (!res.ok) {
      const body = await res.json().catch(() => ({}));
      throw new Error((body as { error?: string }).error ?? `Error ${res.status}`);
    }
    return res.json();
  },

  plantillaUrl: (anio: number) => `/api/indicadores-bucal/metas/plantilla${buildQuery({ anio })}`
};
