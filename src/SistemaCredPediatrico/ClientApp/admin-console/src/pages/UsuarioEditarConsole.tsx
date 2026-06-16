import { useEffect, useState } from 'react';
import { gestionApi } from '../api/gestionClient';
import { Toast } from '../components/Toast';
import type { EditarUsuarioDetalle } from '../types';

interface Props {
  userId: string;
}

export function UsuarioEditarConsole({ userId }: Props) {
  const [data, setData] = useState<EditarUsuarioDetalle | null>(null);
  const [nombre, setNombre] = useState('');
  const [apellido, setApellido] = useState('');
  const [email, setEmail] = useState('');
  const [idMicrored, setIdMicrored] = useState<number | undefined>();
  const [idIpress, setIdIpress] = useState<number | undefined>();
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);

  useEffect(() => {
    if (!userId) return;
    setLoading(true);
    gestionApi.usuarios.obtener(userId)
      .then((r) => {
        setData(r);
        setNombre(r.usuario.nombre);
        setApellido(r.usuario.apellido);
        setEmail(r.usuario.email);
        setIdMicrored(r.usuario.idMicrored ?? undefined);
        setIdIpress(r.usuario.idIpress ?? undefined);
      })
      .catch((e) => setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error' }))
      .finally(() => setLoading(false));
  }, [userId]);

  const guardar = async () => {
    if (!nombre.trim() || !apellido.trim() || !email.trim()) {
      setToast({ type: 'err', msg: 'Complete nombre, apellido y correo.' });
      return;
    }
    setSaving(true);
    try {
      const r = await gestionApi.usuarios.actualizar(userId, {
        nombre: nombre.toUpperCase(),
        apellido: apellido.toUpperCase(),
        email: email.trim(),
        idMicrored,
        idIpress
      });
      setToast({ type: 'ok', msg: r.mensaje });
      setTimeout(() => { window.location.href = '/Usuario'; }, 1500);
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error al guardar' });
    } finally {
      setSaving(false);
    }
  };

  if (!userId) {
    return <p className="cred-shell py-8 text-center text-[11px] text-slate-400">Usuario no especificado</p>;
  }

  if (loading) {
    return <p className="cred-shell py-8 text-center text-[11px] text-slate-400">Cargando…</p>;
  }

  if (!data) {
    return <p className="cred-shell py-8 text-center text-[11px] text-red-600">No se pudo cargar el usuario</p>;
  }

  const u = data.usuario;

  return (
    <div className="cred-shell max-w-xl">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <p className="text-xs font-semibold text-slate-800">Editar usuario</p>
        <p className="text-[11px] text-slate-500">{u.apellido}, {u.nombre} · DNI {u.dni}</p>
      </div>

      <div className="cred-panel cred-panel-pad space-y-3">
        <div className="grid grid-cols-2 gap-2 text-[11px]">
          <div><span className="text-slate-400">Rol</span><p className="font-medium">{u.rol}</p></div>
          <div><span className="text-slate-400">Estado</span><p className="font-medium">{u.activo ? 'Activo' : 'Inactivo'}</p></div>
          <div className="col-span-2"><span className="text-slate-400">Asignación actual</span><p className="font-medium">{u.asignacion}</p></div>
        </div>

        <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
          <div>
            <label className="mb-0.5 block text-[10px] uppercase tracking-wide text-slate-400">Nombres</label>
            <input className="field-input uppercase" value={nombre} onChange={(e) => setNombre(e.target.value)} />
          </div>
          <div>
            <label className="mb-0.5 block text-[10px] uppercase tracking-wide text-slate-400">Apellidos</label>
            <input className="field-input uppercase" value={apellido} onChange={(e) => setApellido(e.target.value)} />
          </div>
        </div>

        <div>
          <label className="mb-0.5 block text-[10px] uppercase tracking-wide text-slate-400">Correo</label>
          <input type="email" className="field-input" value={email} onChange={(e) => setEmail(e.target.value)} />
        </div>

        {data.rolEditor === 'JefeRed' && data.microredes && data.microredes.length > 0 && (
          <div>
            <label className="mb-0.5 block text-[10px] uppercase tracking-wide text-slate-400">Microred</label>
            <select className="field-input" value={idMicrored ?? ''} onChange={(e) => setIdMicrored(Number(e.target.value) || undefined)}>
              <option value="">— Sin cambio / actual —</option>
              {data.microredes.map((m) => <option key={m.id} value={m.id}>{m.nombre}</option>)}
            </select>
          </div>
        )}

        {data.rolEditor === 'JefeMicrored' && data.ipress && data.ipress.length > 0 && (
          <div>
            <label className="mb-0.5 block text-[10px] uppercase tracking-wide text-slate-400">IPRESS</label>
            <select className="field-input" value={idIpress ?? ''} onChange={(e) => setIdIpress(Number(e.target.value) || undefined)}>
              <option value="">— Sin cambio / actual —</option>
              {data.ipress.map((i) => <option key={i.id} value={i.id}>{i.nombre}</option>)}
            </select>
          </div>
        )}

        <div className="flex flex-wrap gap-1.5 pt-1">
          <button type="button" className="cred-btn-primary" disabled={saving} onClick={guardar}>
            {saving ? 'Guardando…' : 'Guardar cambios'}
          </button>
          <a href="/Usuario" className="cred-btn-ghost">Volver al listado</a>
        </div>
      </div>
    </div>
  );
}
