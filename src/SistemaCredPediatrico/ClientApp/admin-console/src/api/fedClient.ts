import type {
  FedConveniosContexto,
  FedPadronHisComparePagina,
  FedPadronResumen,
  FedQuintilImportResult,
  FedQuintilResumen,
  FedSi02Pagina
} from '../types';
import { apiRequest, buildQuery } from './http';

export const fedApi = {
  contexto: (filtroMicro?: number) =>
    apiRequest<FedConveniosContexto>(`/api/fed/contexto${buildQuery({ filtroMicro })}`),

  padrones: () => apiRequest<FedPadronResumen[]>('/api/fed/padrones'),

  importarPadron: async (file: File) => {
    const fd = new FormData();
    fd.append('archivo', file);
    const res = await fetch('/api/fed/padron/importar', {
      method: 'POST',
      credentials: 'include',
      body: fd
    });
    if (!res.ok) {
      const body = await res.json().catch(() => ({}));
      throw new Error((body as { error?: string }).error ?? `Error ${res.status}`);
    }
    return res.json() as Promise<FedPadronResumen>;
  },

  activarPadron: (id: number) =>
    apiRequest<{ ok: boolean }>(`/api/fed/padron/${id}/activar`, { method: 'POST' }),

  evaluarSi02: (params: {
    ficha: string;
    anio: number;
    mes: number;
    idPadron?: number;
    filtroMicro?: number;
    filtroIpress?: number;
    pagina?: number;
    tamano?: number;
  }) =>
    apiRequest<FedSi02Pagina>(
      `/api/fed/si-02/${encodeURIComponent(params.ficha)}${buildQuery({
        anio: params.anio,
        mes: params.mes,
        idPadron: params.idPadron,
        filtroMicro: params.filtroMicro,
        filtroIpress: params.filtroIpress,
        pagina: params.pagina ?? 1,
        tamano: params.tamano ?? 50
      })}`
    ),

  exportarSi02: (params: {
    ficha: string;
    anio: number;
    mes: number;
    idPadron?: number;
    filtroMicro?: number;
    filtroIpress?: number;
  }) => {
    const q = buildQuery({
      anio: params.anio,
      mes: params.mes,
      idPadron: params.idPadron,
      filtroMicro: params.filtroMicro,
      filtroIpress: params.filtroIpress
    });
    return `/api/fed/si-02/${encodeURIComponent(params.ficha)}/export${q}`;
  },

  evaluarMc03: (params: {
    anio: number;
    mes: number;
    idPadron?: number;
    filtroMicro?: number;
    filtroIpress?: number;
    pagina?: number;
    tamano?: number;
  }) =>
    apiRequest<FedSi02Pagina>(
      `/api/fed/mc-03${buildQuery({
        anio: params.anio,
        mes: params.mes,
        idPadron: params.idPadron,
        filtroMicro: params.filtroMicro,
        filtroIpress: params.filtroIpress,
        pagina: params.pagina ?? 1,
        tamano: params.tamano ?? 50
      })}`
    ),

  exportarMc03: (params: {
    anio: number;
    mes: number;
    idPadron?: number;
    filtroMicro?: number;
    filtroIpress?: number;
  }) => {
    const q = buildQuery({
      anio: params.anio,
      mes: params.mes,
      idPadron: params.idPadron,
      filtroMicro: params.filtroMicro,
      filtroIpress: params.filtroIpress
    });
    return `/api/fed/mc-03/export${q}`;
  },

  evaluarMc02: (params: {
    anio: number;
    mes: number;
    idPadron?: number;
    filtroMicro?: number;
    filtroIpress?: number;
    pagina?: number;
    tamano?: number;
  }) =>
    apiRequest<FedSi02Pagina>(
      `/api/fed/mc-02${buildQuery({
        anio: params.anio,
        mes: params.mes,
        idPadron: params.idPadron,
        filtroMicro: params.filtroMicro,
        filtroIpress: params.filtroIpress,
        pagina: params.pagina ?? 1,
        tamano: params.tamano ?? 50
      })}`
    ),

  exportarMc02: (params: {
    anio: number;
    mes: number;
    idPadron?: number;
    filtroMicro?: number;
    filtroIpress?: number;
  }) => {
    const q = buildQuery({
      anio: params.anio,
      mes: params.mes,
      idPadron: params.idPadron,
      filtroMicro: params.filtroMicro,
      filtroIpress: params.filtroIpress
    });
    return `/api/fed/mc-02/export${q}`;
  },

  evaluarMc01: (params: {
    anio: number;
    mes: number;
    variante?: 'depto' | 'q1q2';
    filtroMicro?: number;
    filtroIpress?: number;
    pagina?: number;
    tamano?: number;
  }) =>
    apiRequest<FedSi02Pagina>(
      `/api/fed/mc-01${buildQuery({
        anio: params.anio,
        mes: params.mes,
        variante: params.variante ?? 'depto',
        filtroMicro: params.filtroMicro,
        filtroIpress: params.filtroIpress,
        pagina: params.pagina ?? 1,
        tamano: params.tamano ?? 50
      })}`
    ),

  exportarMc01: (params: {
    anio: number;
    mes: number;
    variante?: 'depto' | 'q1q2';
    filtroMicro?: number;
    filtroIpress?: number;
  }) => {
    const q = buildQuery({
      anio: params.anio,
      mes: params.mes,
      variante: params.variante ?? 'depto',
      filtroMicro: params.filtroMicro,
      filtroIpress: params.filtroIpress
    });
    return `/api/fed/mc-01/export${q}`;
  },

  evaluarSi01: (params: {
    ficha: string;
    anio: number;
    mes: number;
    filtroMicro?: number;
    filtroIpress?: number;
    pagina?: number;
    tamano?: number;
  }) =>
    apiRequest<FedSi02Pagina>(
      `/api/fed/si-01/${encodeURIComponent(params.ficha)}${buildQuery({
        anio: params.anio,
        mes: params.mes,
        filtroMicro: params.filtroMicro,
        filtroIpress: params.filtroIpress,
        pagina: params.pagina ?? 1,
        tamano: params.tamano ?? 50
      })}`
    ),

  exportarSi01: (params: {
    ficha: string;
    anio: number;
    mes: number;
    filtroMicro?: number;
    filtroIpress?: number;
  }) => {
    const q = buildQuery({
      anio: params.anio,
      mes: params.mes,
      filtroMicro: params.filtroMicro,
      filtroIpress: params.filtroIpress
    });
    return `/api/fed/si-01/${encodeURIComponent(params.ficha)}/export${q}`;
  },

  evaluarSi03: (params: {
    ficha: string;
    anio: number;
    mes: number;
    filtroMicro?: number;
    filtroIpress?: number;
    pagina?: number;
    tamano?: number;
  }) =>
    apiRequest<FedSi02Pagina>(
      `/api/fed/si-03/${encodeURIComponent(params.ficha)}${buildQuery({
        anio: params.anio,
        mes: params.mes,
        filtroMicro: params.filtroMicro,
        filtroIpress: params.filtroIpress,
        pagina: params.pagina ?? 1,
        tamano: params.tamano ?? 50
      })}`
    ),

  exportarSi03: (params: {
    ficha: string;
    anio: number;
    mes: number;
    filtroMicro?: number;
    filtroIpress?: number;
  }) => {
    const q = buildQuery({
      anio: params.anio,
      mes: params.mes,
      filtroMicro: params.filtroMicro,
      filtroIpress: params.filtroIpress
    });
    return `/api/fed/si-03/${encodeURIComponent(params.ficha)}/export${q}`;
  },

  evaluarVi01: (params: {
    ficha: string;
    anio: number;
    mes: number;
    filtroMicro?: number;
    filtroIpress?: number;
    pagina?: number;
    tamano?: number;
  }) =>
    apiRequest<FedSi02Pagina>(
      `/api/fed/vi-01/${encodeURIComponent(params.ficha)}${buildQuery({
        anio: params.anio,
        mes: params.mes,
        filtroMicro: params.filtroMicro,
        filtroIpress: params.filtroIpress,
        pagina: params.pagina ?? 1,
        tamano: params.tamano ?? 50
      })}`
    ),

  exportarVi01: (params: {
    ficha: string;
    anio: number;
    mes: number;
    filtroMicro?: number;
    filtroIpress?: number;
  }) => {
    const q = buildQuery({
      anio: params.anio,
      mes: params.mes,
      filtroMicro: params.filtroMicro,
      filtroIpress: params.filtroIpress
    });
    return `/api/fed/vi-01/${encodeURIComponent(params.ficha)}/export${q}`;
  },

  resumenQuintiles: () => apiRequest<FedQuintilResumen>('/api/fed/quintiles/resumen'),

  importarQuintiles: async (file: File) => {
    const fd = new FormData();
    fd.append('archivo', file);
    const res = await fetch('/api/fed/quintiles/importar', {
      method: 'POST',
      credentials: 'include',
      body: fd
    });
    if (!res.ok) {
      const body = await res.json().catch(() => ({}));
      throw new Error((body as { error?: string }).error ?? `Error ${res.status}`);
    }
    return res.json() as Promise<FedQuintilImportResult>;
  },

  compararPadronHis: (params: {
    idPadron?: number;
    filtroMicro?: number;
    filtroIpress?: number;
    estado?: string;
    pagina?: number;
    tamano?: number;
  }) =>
    apiRequest<FedPadronHisComparePagina>(
      `/api/fed/padron/compare${buildQuery({
        idPadron: params.idPadron,
        filtroMicro: params.filtroMicro,
        filtroIpress: params.filtroIpress,
        estado: params.estado,
        pagina: params.pagina ?? 1,
        tamano: params.tamano ?? 50
      })}`
    ),

  exportarCompare: (params: {
    idPadron?: number;
    filtroMicro?: number;
    filtroIpress?: number;
    estado?: string;
  }) => {
    const q = buildQuery({
      idPadron: params.idPadron,
      filtroMicro: params.filtroMicro,
      filtroIpress: params.filtroIpress,
      estado: params.estado
    });
    return `/api/fed/padron/compare/export${q}`;
  }
};
