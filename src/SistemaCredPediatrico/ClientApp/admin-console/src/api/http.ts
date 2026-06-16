export const JSON_ACCEPT = 'application/json; charset=utf-8';

export async function apiRequest<T>(url: string, init?: RequestInit): Promise<T> {
  const headers = new Headers(init?.headers);
  if (!headers.has('Accept')) headers.set('Accept', JSON_ACCEPT);

  const res = await fetch(url, { credentials: 'include', ...init, headers });
  if (!res.ok) {
    const body = await res.json().catch(() => ({}));
    const b = body as { error?: string; detalle?: string };
    throw new Error(b.detalle ? `${b.error ?? 'Error'}: ${b.detalle}` : (b.error ?? `Error ${res.status}`));
  }
  return res.json() as Promise<T>;
}

export function buildQuery(params: Record<string, string | number | boolean | undefined | null>) {
  const q = new URLSearchParams();
  Object.entries(params).forEach(([k, v]) => {
    if (v !== undefined && v !== null && v !== '') q.set(k, String(v));
  });
  const s = q.toString();
  return s ? `?${s}` : '';
}
