import type { IndicadoresMaternoDashboard } from '../types';
import { apiRequest, buildQuery } from './http';

export type MaternoAgrupar = 'mes' | 'ipress' | 'microred';

export interface MaternoFiltrosQuery {
  anio?: number;
  mes?: number;
  filtroMicro?: number;
  filtroIpress?: number;
  agrupar?: MaternoAgrupar;
}

export const indicadoresMaternoApi = {
  dashboard: (f: MaternoFiltrosQuery) =>
    apiRequest<IndicadoresMaternoDashboard>(`/api/indicadores-materno/dashboard${buildQuery(f)}`)
};
