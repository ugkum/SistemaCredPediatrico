import type { MaestrosNacionalContexto, MaestrosNacionalProgreso, SyncOrganizacionEstado } from '../types';

export const maestrosNacionalApi = {
  contexto: () => apiRequest<MaestrosNacionalContexto>('/api/his/maestros-nacional/contexto'),
  progreso: (id: number) =>
    apiRequest<MaestrosNacionalProgreso>(`/api/his/maestros-nacional/progreso/${id}`),
  cargarTodos: () =>
    apiRequest<{ id: number; mensaje: string }>('/api/his/maestros-nacional/cargar-todos', { method: 'POST' }),
  subirYCargar: async (archivos: FileList) => {
    const fd = new FormData();
    let count = 0;
    for (let i = 0; i < archivos.length; i++) {
      const f = archivos[i];
      if (!f.name.toLowerCase().endsWith('.csv')) continue;
      fd.append('archivos', f, f.name);
      count++;
    }
    if (count === 0) throw new Error('La carpeta no contiene archivos CSV.');
    const res = await fetch('/api/his/maestros-nacional/subir-y-cargar', {
      method: 'POST',
      credentials: 'include',
      body: fd
    });
    const body = await res.json().catch(() => ({}));
    if (!res.ok) {
      const b = body as { error?: string; detalle?: string };
      throw new Error(b.detalle ? `${b.error ?? 'Error'}: ${b.detalle}` : (b.error ?? `Error ${res.status}`));
    }
    return body as { id: number; mensaje: string };
  },
  sincronizarOrganizacion: async () => {
    const res = await fetch('/api/his/maestros-nacional/sincronizar-organizacion', {
      method: 'POST',
      credentials: 'include',
      headers: { Accept: 'application/json; charset=utf-8' }
    });
    const body = await res.json().catch(() => ({}));
    if (!res.ok && res.status !== 202) {
      const b = body as { error?: string; detalle?: string };
      throw new Error(b.detalle ? `${b.error ?? 'Error'}: ${b.detalle}` : (b.error ?? `Error ${res.status}`));
    }
    return body as { mensaje: string };
  },
  syncEstado: () =>
    apiRequest<SyncOrganizacionEstado>('/api/his/maestros-nacional/sync-organizacion/estado'),
  cancelarCarga: () =>
    apiRequest<{ mensaje: string }>('/api/his/maestros-nacional/cancelar-carga', { method: 'POST' })
};

async function apiRequest<T>(url: string, init?: RequestInit): Promise<T> {
  const headers = new Headers(init?.headers);
  if (!headers.has('Accept')) headers.set('Accept', 'application/json; charset=utf-8');
  const res = await fetch(url, { credentials: 'include', ...init, headers });
  if (!res.ok) {
    const body = await res.json().catch(() => ({}));
    const b = body as { error?: string; detalle?: string };
    throw new Error(b.detalle ? `${b.error ?? 'Error'}: ${b.detalle}` : (b.error ?? `Error ${res.status}`));
  }
  return res.json() as Promise<T>;
}
