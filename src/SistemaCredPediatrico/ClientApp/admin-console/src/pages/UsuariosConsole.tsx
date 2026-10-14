import { useCallback, useEffect, useState } from 'react';
import { gestionApi } from '../api/gestionClient';
import { MetricStrip } from '../components/MetricStrip';
import { PaginacionBar } from '../components/PaginacionBar';
import { Toast } from '../components/Toast';
import type { PaginaUsuarios, UsuarioFila, UsuariosContexto } from '../types';

const ROLES_FILTRO = ['', 'SuperAdmin', 'Informatica', 'JefeRed', 'JefeMicrored', 'Enfermero', 'Tecnico'];
const TAMANO = 15;

export function UsuariosConsole() {
  const [ctx, setCtx] = useState<UsuariosContexto | null>(null);
  const [data, setData] = useState<PaginaUsuarios | null>(null);
  const [pagina, setPagina] = useState(1);
  const [q, setQ] = useState('');
  const [qDebounced, setQDebounced] = useState('');
  const [filtroRol, setFiltroRol] = useState('');
  const [filtroActivo, setFiltroActivo] = useState<'todos' | 'activos' | 'inactivos'>('todos');
  const [loading, setLoading] = useState(true);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);
  const [claveModal, setClaveModal] = useState<{ nombre: string; email: string; clave: string } | null>(null);

  useEffect(() => {
    gestionApi.usuarios.contexto().then(setCtx).catch(() => {});
  }, []);

  useEffect(() => {
    const t = setTimeout(() => setQDebounced(q.trim()), 350);
    return () => clearTimeout(t);
  }, [q]);

  const cargar = useCallback(async () => {
    setLoading(true);
    try {
      const activo =
        filtroActivo === 'activos' ? true : filtroActivo === 'inactivos' ? false : undefined;
      const r = await gestionApi.usuarios.listar({
        pagina,
        tamano: TAMANO,
        q: qDebounced || undefined,
        rol: filtroRol || undefined,
        activo
      });
      setData(r);
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error al cargar usuarios' });
    } finally {
      setLoading(false);
    }
  }, [pagina, qDebounced, filtroRol, filtroActivo]);

  useEffect(() => {
    cargar();
  }, [cargar]);

  useEffect(() => {
    setPagina(1);
  }, [qDebounced, filtroRol, filtroActivo]);

  const toggleActivo = async (u: UsuarioFila) => {
    if (!confirm(u.activo ? '¿Desactivar este usuario?' : '¿Activar este usuario?')) return;
    try {
      const r = await gestionApi.usuarios.cambiarActivo(u.id, !u.activo);
      setToast({ type: 'ok', msg: r.mensaje });
      cargar();
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error' });
    }
  };

  const restablecerClave = async (u: UsuarioFila) => {
    if (!confirm(`¿Generar nueva clave para ${u.apellido}, ${u.nombre}?`)) return;
    try {
      const r = await gestionApi.usuarios.restablecerClave(u.id);
      if (r.correoEnviado) {
        setToast({ type: 'ok', msg: r.avisoCorreo ?? 'Nueva clave enviada por correo.' });
      } else if (r.passwordTemporal) {
        setClaveModal({ nombre: `${u.apellido}, ${u.nombre}`, email: u.email, clave: r.passwordTemporal });
      } else {
        setToast({ type: 'ok', msg: r.mensaje });
      }
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error' });
    }
  };

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      {claveModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4">
          <div className="w-full max-w-md rounded-lg border-2 border-amber-300 bg-white p-4 shadow-lg space-y-2">
            <p className="text-sm font-semibold text-amber-900">Nueva clave temporal</p>
            <p className="text-[11px] text-slate-600">{claveModal.nombre} · {claveModal.email}</p>
            <p className="font-mono text-base font-bold text-slate-900 select-all break-all">{claveModal.clave}</p>
            <p className="text-[11px] text-slate-500">Copie y comparta esta clave. El correo no está configurado en Azure.</p>
            <button type="button" className="cred-btn-primary w-full" onClick={() => setClaveModal(null)}>
              Entendido
            </button>
          </div>
        </div>
      )}

      <div className="cred-panel cred-panel-pad">
        <div className="flex flex-wrap items-end justify-between gap-2">
          <div>
            <p className="text-xs font-semibold text-slate-800">Usuarios</p>
            <p className="text-[11px] text-slate-500">Gestión de cuentas, roles y estados</p>
          </div>
          {ctx?.puedeCrear && (
            <a href={ctx.urlCrear} className="cred-btn-primary">
              + Nuevo usuario
            </a>
          )}
        </div>
      </div>

      {data && (
        <MetricStrip
          items={[
            { label: 'Total', value: data.total.toLocaleString('es-PE') },
            { label: 'Activos', value: data.activos },
            { label: 'Inactivos', value: data.inactivos }
          ]}
        />
      )}

      <div className="cred-panel cred-panel-pad space-y-2">
        <div className="flex flex-wrap items-end gap-2">
          <div className="min-w-[140px] flex-1">
            <label className="mb-0.5 block text-[10px] uppercase tracking-wide text-slate-400">Buscar</label>
            <input
              type="search"
              className="w-full rounded border border-slate-200 px-2 py-1 text-[11px]"
              placeholder="DNI, nombre, correo…"
              value={q}
              onChange={(e) => setQ(e.target.value)}
            />
          </div>
          <div>
            <label className="mb-0.5 block text-[10px] uppercase tracking-wide text-slate-400">Rol</label>
            <select
              className="rounded border border-slate-200 px-2 py-1 text-[11px]"
              value={filtroRol}
              onChange={(e) => setFiltroRol(e.target.value)}
            >
              <option value="">Todos</option>
              {ROLES_FILTRO.filter(Boolean).map((r) => (
                <option key={r} value={r}>{r}</option>
              ))}
            </select>
          </div>
          <div>
            <label className="mb-0.5 block text-[10px] uppercase tracking-wide text-slate-400">Estado</label>
            <select
              className="rounded border border-slate-200 px-2 py-1 text-[11px]"
              value={filtroActivo}
              onChange={(e) => setFiltroActivo(e.target.value as typeof filtroActivo)}
            >
              <option value="todos">Todos</option>
              <option value="activos">Activos</option>
              <option value="inactivos">Inactivos</option>
            </select>
          </div>
          <button type="button" className="cred-btn-ghost" disabled={loading} onClick={cargar}>
            {loading ? '…' : 'Actualizar'}
          </button>
        </div>

        <div className={`cred-scroll rounded border border-slate-100 ${loading ? 'opacity-60' : ''}`} style={{ maxHeight: 'min(58vh, 520px)' }}>
          <table className="cred-table cred-table-wrap min-w-[640px]">
            <thead>
              <tr>
                <th>DNI</th>
                <th>Usuario</th>
                <th className="hidden md:table-cell">Correo</th>
                <th>Rol</th>
                <th className="hidden sm:table-cell">Asignación</th>
                <th>Estado</th>
                <th className="text-right">Acción</th>
              </tr>
            </thead>
            <tbody>
              {!loading && (data?.items.length ?? 0) === 0 && (
                <tr>
                  <td colSpan={7} className="py-10 text-center text-slate-400">
                    Sin usuarios en este filtro
                  </td>
                </tr>
              )}
              {data?.items.map((u) => (
                <tr key={u.id}>
                  <td><code className="text-[10px]">{u.dni}</code></td>
                  <td>
                    <span className="block text-[11px] font-medium text-slate-800">
                      {u.apellido}, {u.nombre}
                    </span>
                    <span className="md:hidden text-[10px] text-slate-400">{u.email}</span>
                  </td>
                  <td className="hidden md:table-cell text-[10px] text-slate-500">{u.email}</td>
                  <td><RolBadge rol={u.rol} /></td>
                  <td className="hidden sm:table-cell text-[10px] text-slate-500">{u.asignacion}</td>
                  <td>
                    {u.activo ? (
                      <span className="cred-chip-ok">Activo</span>
                    ) : (
                      <span className="cred-chip-muted">Inactivo</span>
                    )}
                  </td>
                  <td className="text-right">
                    <div className="flex justify-end gap-1">
                      <a href={`/Usuario/Editar?id=${u.id}`} className="cred-btn-ghost px-1.5 py-0.5">
                        Editar
                      </a>
                      <button
                        type="button"
                        className="cred-btn-ghost text-blue-700"
                        onClick={() => restablecerClave(u)}
                      >
                        Nueva clave
                      </button>
                      <button
                        type="button"
                        className={u.activo ? 'cred-btn-ghost text-amber-700' : 'cred-btn-ghost text-emerald-700'}
                        onClick={() => toggleActivo(u)}
                      >
                        {u.activo ? 'Desactivar' : 'Activar'}
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        {data && (
          <PaginacionBar
            pagina={data.pagina}
            total={data.total}
            tamano={data.tamano}
            onChange={setPagina}
          />
        )}
      </div>
    </div>
  );
}

function RolBadge({ rol }: { rol: string }) {
  const cls =
    rol === 'SuperAdmin' ? 'bg-slate-800 text-white' :
    rol === 'JefeRed' ? 'bg-blue-50 text-blue-700' :
    rol === 'JefeMicrored' ? 'bg-cyan-50 text-cyan-800' :
    rol === 'Informatica' ? 'bg-violet-50 text-violet-700' :
    'bg-emerald-50 text-emerald-700';
  return <span className={`cred-chip ${cls}`}>{rol}</span>;
}
