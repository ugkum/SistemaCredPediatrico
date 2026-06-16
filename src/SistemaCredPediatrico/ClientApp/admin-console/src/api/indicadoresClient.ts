import type { HisIndicadoresDashboard } from '../types';
import { apiRequest } from './http';

export const indicadoresApi = {
  obtener: () => apiRequest<HisIndicadoresDashboard>('/api/his/dashboard')
};
