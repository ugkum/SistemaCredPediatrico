import type {
  CrearUsuarioContexto,
  CrearUsuarioPayload,
  EditarUsuarioDetalle,
  EditarUsuarioPayload,
  OrgContexto,
  PaginaIpress,
  PaginaMicroredes,
  PaginaRedes,
  PaginaUsuarios,
  UsuariosContexto
} from '../types';
import { apiRequest, buildQuery } from './http';

export const gestionApi = {
  usuarios: {
    contexto: () => apiRequest<UsuariosContexto>('/api/gestion/usuarios/contexto'),
    crearContexto: () => apiRequest<CrearUsuarioContexto>('/api/gestion/usuarios/crear/contexto'),
    listar: (params: {
      pagina?: number;
      tamano?: number;
      q?: string;
      rol?: string;
      activo?: boolean;
    }) => apiRequest<PaginaUsuarios>(`/api/gestion/usuarios${buildQuery(params)}`),
    obtener: (id: string) => apiRequest<EditarUsuarioDetalle>(`/api/gestion/usuarios/${id}`),
    crear: (body: CrearUsuarioPayload) =>
      apiRequest<{
        ok: boolean;
        mensaje: string;
        correoEnviado: boolean;
        avisoCorreo?: string;
        passwordTemporal?: string;
      }>('/api/gestion/usuarios', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body)
      }),
    actualizar: (id: string, body: EditarUsuarioPayload) =>
      apiRequest<{ ok: boolean; mensaje: string }>(`/api/gestion/usuarios/${id}`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body)
      }),
    cambiarActivo: (id: string, activo: boolean) =>
      apiRequest<{ ok: boolean; mensaje: string }>(`/api/gestion/usuarios/${id}/activo`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ activo })
      }),
    restablecerClave: (id: string) =>
      apiRequest<{
        ok: boolean;
        mensaje: string;
        correoEnviado: boolean;
        avisoCorreo?: string;
        passwordTemporal?: string;
      }>(`/api/gestion/usuarios/${id}/restablecer-clave`, { method: 'POST' }),
    hisRedes: (disa: string) => apiRequest<string[]>(`/api/gestion/usuarios/his/redes${buildQuery({ disa })}`),
    hisMicroredes: (disa: string, red: string) =>
      apiRequest<string[]>(`/api/gestion/usuarios/his/microredes${buildQuery({ disa, red })}`),
    hisEstablecimientos: (disa: string, red: string, microRed: string) =>
      apiRequest<{ idEstablecimientoHis: number; nombre: string; renipress?: string }[]>(
        `/api/gestion/usuarios/his/establecimientos${buildQuery({ disa, red, microRed })}`
      ),
    hisResolver: (p: { disa: string; red: string; microRed?: string; idEstablecimientoHis?: number }) =>
      apiRequest<{ idRed?: number; idMicrored?: number; idIpress?: number }>(
        `/api/gestion/usuarios/his/resolver${buildQuery(p)}`
      )
  },
  organizacion: {
    contexto: () => apiRequest<OrgContexto>('/api/gestion/organizacion/contexto'),
    redes: (params: { pagina?: number; tamano?: number; q?: string }) =>
      apiRequest<PaginaRedes>(`/api/gestion/organizacion/redes${buildQuery(params)}`),
    microredes: (params: { pagina?: number; tamano?: number; idRed?: number; q?: string }) =>
      apiRequest<PaginaMicroredes>(`/api/gestion/organizacion/microredes${buildQuery(params)}`),
    ipress: (params: { pagina?: number; tamano?: number; idMicrored?: number; q?: string }) =>
      apiRequest<PaginaIpress>(`/api/gestion/organizacion/ipress${buildQuery(params)}`),
    microredesOpciones: (idRed?: number) =>
      apiRequest<{ id: number; nombre: string; idRed: number }[]>(
        `/api/gestion/organizacion/microredes-opciones${buildQuery({ idRed })}`
      ),
    ipressOpciones: (idMicrored?: number) =>
      apiRequest<{ id: number; nombre: string; idMicrored: number }[]>(
        `/api/gestion/organizacion/ipress-opciones${buildQuery({ idMicrored })}`
      ),
    eliminarRed: (id: number) =>
      apiRequest<{ ok: boolean }>(`/api/gestion/organizacion/redes/${id}/eliminar`, { method: 'POST' }),
    eliminarMicrored: (id: number) =>
      apiRequest<{ ok: boolean }>(`/api/gestion/organizacion/microredes/${id}/eliminar`, { method: 'POST' }),
    eliminarIpress: (id: number) =>
      apiRequest<{ ok: boolean }>(`/api/gestion/organizacion/ipress/${id}/eliminar`, { method: 'POST' })
  }
};
