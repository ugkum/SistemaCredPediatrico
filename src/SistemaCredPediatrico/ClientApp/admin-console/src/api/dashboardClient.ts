import type { CredDashboard } from '../types';
import { apiRequest, buildQuery } from './http';

export const dashboardApi = {
  obtener: (filtroMicro?: number, filtroIpress?: number) =>
    apiRequest<CredDashboard>(
      `/api/cred/dashboard${buildQuery({ filtroMicro, filtroIpress })}`
    )
};
