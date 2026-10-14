import { useCallback, useEffect, useState } from 'react';
import { gestionApi } from '../api/gestionClient';
import { Toast } from '../components/Toast';
import type { EditarUsuarioDetalle } from '../types';

interface Props {
  userId: string;
}

const ROLES_REQUIEREN_RED = ['Informatica', 'JefeRed', 'ConsultaUgel'];
const ROLES_REQUIEREN_MICRO = ['JefeMicrored'];
const ROLES_REQUIEREN_IPRESS = ['Enfermero', 'Tecnico'];

export function UsuarioEditarConsole({ userId }: Props) {
  const [data, setData] = useState<EditarUsuarioDetalle | null>(null);
  const [nombre, setNombre] = useState('');
  const [apellido, setApellido] = useState('');
  const [email, setEmail] = useState('');
  const [rol, setRol] = useState('');
  const [activo, setActivo] = useState(true);
  const [idRed, setIdRed] = useState<number | undefined>();
  const [idMicrored, setIdMicrored] = useState<number | undefined>();
  const [idIpress, setIdIpress] = useState<number | undefined>();
  const [microredes, setMicroredes] = useState<{ id: number; nombre: string }[]>([]);
  const [ipress, setIpress] = useState<{ id: number; nombre: string }[]>([]);
  const [disaHis, setDisaHis] = useState('');
  const [redHis, setRedHis] = useState('');
  const [microHis, setMicroHis] = useState('');
  const [idEstHis, setIdEstHis] = useState<number | undefined>();
  const [redesHis, setRedesHis] = useState<string[]>([]);
  const [microsHis, setMicrosHis] = useState<string[]>([]);
  const [ipressHis, setIpressHis] = useState<{ idEstablecimientoHis: number; nombre: string }[]>([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);

  const esSuperAdmin = data?.rolEditor === 'SuperAdmin';

  useEffect(() => {
    if (!userId) return;
    setLoading(true);
    gestionApi.usuarios
      .obtener(userId)
      .then((r) => {
        setData(r);
        const u = r.usuario;
        setNombre(u.nombre);
        setApellido(u.apellido);
        setEmail(u.email);
        setRol(u.rol === 'Sin rol' ? '' : u.rol);
        setActivo(u.activo);
        setIdRed(u.idRed ?? undefined);
        setIdMicrored(u.idMicrored ?? undefined);
        setIdIpress(u.idIpress ?? undefined);
        setMicroredes(r.microredes ?? []);
        setIpress(r.ipress ?? []);
      })
      .catch((e) => setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error' }))
      .finally(() => setLoading(false));
  }, [userId]);

  useEffect(() => {
    if (!esSuperAdmin || !idRed) {
      if (!idRed) {
        setMicroredes([]);
        setIpress([]);
      }
      return;
    }
    gestionApi.organizacion
      .microredesOpciones(idRed)
      .then(setMicroredes)
      .catch(() => setMicroredes([]));
  }, [esSuperAdmin, idRed]);

  useEffect(() => {
    if (!esSuperAdmin || !idMicrored) {
      if (!idMicrored) setIpress([]);
      return;
    }
    gestionApi.organizacion
      .ipressOpciones(idMicrored)
      .then(setIpress)
      .catch(() => setIpress([]));
  }, [esSuperAdmin, idMicrored]);

  useEffect(() => {
    if (!data?.usarMaestroHis || !disaHis) {
      setRedesHis([]);
      return;
    }
    gestionApi.usuarios.hisRedes(disaHis).then(setRedesHis).catch(() => setRedesHis([]));
  }, [data?.usarMaestroHis, disaHis]);

  useEffect(() => {
    if (!data?.usarMaestroHis || !disaHis || !redHis) {
      setMicrosHis([]);
      return;
    }
    gestionApi.usuarios
      .hisMicroredes(disaHis, redHis)
      .then(setMicrosHis)
      .catch(() => setMicrosHis([]));
  }, [data?.usarMaestroHis, disaHis, redHis]);

  useEffect(() => {
    if (!data?.usarMaestroHis || !disaHis || !redHis || !microHis) {
      setIpressHis([]);
      return;
    }
    gestionApi.usuarios
      .hisEstablecimientos(disaHis, redHis, microHis)
      .then(setIpressHis)
      .catch(() => setIpressHis([]));
  }, [data?.usarMaestroHis, disaHis, redHis, microHis]);

  const resolverOrgHis = useCallback(async () => {
    if (!redHis) return;
    try {
      const r = await gestionApi.usuarios.hisResolver({
        disa: disaHis,
        red: redHis,
        microRed: microHis || undefined,
        idEstablecimientoHis: idEstHis
      });
      if (r.idRed) setIdRed(r.idRed);
      if (r.idMicrored) setIdMicrored(r.idMicrored);
      if (r.idIpress) setIdIpress(r.idIpress);
    } catch {
      /* ignore */
    }
  }, [disaHis, redHis, microHis, idEstHis]);

  useEffect(() => {
    if (data?.usarMaestroHis && redHis) resolverOrgHis();
  }, [data?.usarMaestroHis, redHis, microHis, idEstHis, resolverOrgHis]);

  const guardar = async () => {
    if (!nombre.trim() || !apellido.trim() || !email.trim()) {
      setToast({ type: 'err', msg: 'Complete nombre, apellido y correo.' });
      return;
    }
    if (esSuperAdmin && !rol) {
      setToast({ type: 'err', msg: 'Seleccione un rol para este usuario.' });
      return;
    }
    if (esSuperAdmin && ROLES_REQUIEREN_RED.includes(rol) && !idRed && !redHis) {
      setToast({ type: 'err', msg: 'Este rol requiere asignar una red.' });
      return;
    }
    if (esSuperAdmin && ROLES_REQUIEREN_MICRO.includes(rol) && !idMicrored && !microHis) {
      setToast({ type: 'err', msg: 'Jefe de microred requiere microred.' });
      return;
    }
    if (esSuperAdmin && ROLES_REQUIEREN_IPRESS.includes(rol) && !idIpress && !idEstHis) {
      setToast({ type: 'err', msg: 'Enfermero/Técnico requiere IPRESS.' });
      return;
    }

    setSaving(true);
    try {
      const body = {
        nombre: nombre.toUpperCase(),
        apellido: apellido.toUpperCase(),
        email: email.trim(),
        ...(esSuperAdmin
          ? {
              rol: rol || undefined,
              activo,
              idRed,
              idMicrored,
              idIpress,
              disaHis: disaHis || undefined,
              redHis: redHis || undefined,
              microRedHis: microHis || undefined,
              idEstablecimientoHis: idEstHis
            }
          : {
              idMicrored,
              idIpress
            })
      };
      const r = await gestionApi.usuarios.actualizar(userId, body);
      setToast({ type: 'ok', msg: r.mensaje });
      setTimeout(() => {
        window.location.href = '/Usuario';
      }, 1500);
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error al guardar' });
    } finally {
      setSaving(false);
    }
  };

  if (!userId) {
    return (
      <p className="cred-shell py-8 text-center text-[11px] text-slate-400">Usuario no especificado</p>
    );
  }

  if (loading) {
    return <p className="cred-shell py-8 text-center text-[11px] text-slate-400">Cargando…</p>;
  }

  if (!data) {
    return (
      <p className="cred-shell py-8 text-center text-[11px] text-red-600">No se pudo cargar el usuario</p>
    );
  }

  const u = data.usuario;
  const mostrarMicro =
    esSuperAdmin && (ROLES_REQUIEREN_MICRO.includes(rol) || ROLES_REQUIEREN_IPRESS.includes(rol));
  const mostrarIpress = esSuperAdmin && ROLES_REQUIEREN_IPRESS.includes(rol);
  const mostrarRed = esSuperAdmin && rol && rol !== 'SuperAdmin';

  return (
    <div className="cred-shell max-w-2xl">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <p className="text-xs font-semibold text-slate-800">Editar usuario</p>
        <p className="text-[11px] text-slate-500">
          {u.apellido}, {u.nombre} · DNI {u.dni}
        </p>
      </div>

      <div className="cred-panel cred-panel-pad space-y-3">
        {!esSuperAdmin && (
          <div className="grid grid-cols-2 gap-2 text-[11px]">
            <div>
              <span className="text-slate-400">Rol</span>
              <p className="font-medium">{u.rol}</p>
            </div>
            <div>
              <span className="text-slate-400">Estado</span>
              <p className="font-medium">{u.activo ? 'Activo' : 'Inactivo'}</p>
            </div>
            <div className="col-span-2">
              <span className="text-slate-400">Asignación actual</span>
              <p className="font-medium">{u.asignacion}</p>
            </div>
          </div>
        )}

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

        {esSuperAdmin && (
          <>
            <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
              <div>
                <label className="mb-0.5 block text-[10px] uppercase tracking-wide text-slate-400">Rol</label>
                <select
                  className="field-input"
                  value={rol}
                  onChange={(e) => {
                    setRol(e.target.value);
                    setIdRed(undefined);
                    setIdMicrored(undefined);
                    setIdIpress(undefined);
                  }}
                >
                  <option value="">— Seleccionar rol —</option>
                  {(data.rolesDisponibles ?? []).map((r) => (
                    <option key={r} value={r}>
                      {r}
                    </option>
                  ))}
                </select>
                {u.rol === 'Sin rol' && (
                  <p className="mt-1 text-[10px] text-amber-700">Este usuario no tiene rol — seleccione uno.</p>
                )}
              </div>
              <div>
                <label className="mb-0.5 block text-[10px] uppercase tracking-wide text-slate-400">Estado</label>
                <select
                  className="field-input"
                  value={activo ? '1' : '0'}
                  onChange={(e) => setActivo(e.target.value === '1')}
                >
                  <option value="1">Activo</option>
                  <option value="0">Inactivo</option>
                </select>
              </div>
            </div>

            {data.usarMaestroHis && mostrarRed && (
              <div className="rounded border border-slate-200 bg-slate-50/80 p-2.5 space-y-2">
                <p className="text-[10px] font-medium uppercase tracking-wide text-slate-500">
                  Asignación — catálogo HIS (zona / red / microred / IPRESS)
                </p>
                <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
                  <div>
                    <label className="mb-0.5 block text-[10px] text-slate-400">Zona</label>
                    <select
                      className="field-input"
                      value={disaHis}
                      onChange={(e) => {
                        setDisaHis(e.target.value);
                        setRedHis('');
                        setMicroHis('');
                        setIdEstHis(undefined);
                      }}
                    >
                      <option value="">— Zona —</option>
                      {(data.disasHis ?? []).map((d) => (
                        <option key={d} value={d}>
                          {d}
                        </option>
                      ))}
                    </select>
                  </div>
                  <div>
                    <label className="mb-0.5 block text-[10px] text-slate-400">Red HIS</label>
                    <select
                      className="field-input"
                      value={redHis}
                      disabled={!disaHis}
                      onChange={(e) => {
                        setRedHis(e.target.value);
                        setMicroHis('');
                        setIdEstHis(undefined);
                      }}
                    >
                      <option value="">— Red —</option>
                      {redesHis.map((r) => (
                        <option key={r} value={r}>
                          {r}
                        </option>
                      ))}
                    </select>
                  </div>
                  {(mostrarMicro || mostrarIpress) && (
                    <div>
                      <label className="mb-0.5 block text-[10px] text-slate-400">Microred HIS</label>
                      <select
                        className="field-input"
                        value={microHis}
                        disabled={!redHis}
                        onChange={(e) => {
                          setMicroHis(e.target.value);
                          setIdEstHis(undefined);
                        }}
                      >
                        <option value="">— Microred —</option>
                        {microsHis.map((m) => (
                          <option key={m} value={m}>
                            {m}
                          </option>
                        ))}
                      </select>
                    </div>
                  )}
                  {mostrarIpress && (
                    <div>
                      <label className="mb-0.5 block text-[10px] text-slate-400">IPRESS (establecimiento HIS)</label>
                      <select
                        className="field-input"
                        value={idEstHis ?? ''}
                        disabled={!microHis}
                        onChange={(e) => setIdEstHis(Number(e.target.value) || undefined)}
                      >
                        <option value="">— IPRESS —</option>
                        {ipressHis.map((i) => (
                          <option key={i.idEstablecimientoHis} value={i.idEstablecimientoHis}>
                            {i.nombre}
                          </option>
                        ))}
                      </select>
                    </div>
                  )}
                </div>
              </div>
            )}

            {mostrarRed && (
              <div className="rounded border border-slate-200 p-2.5 space-y-2">
                <p className="text-[10px] font-medium uppercase tracking-wide text-slate-500">
                  Asignación — organización del sistema
                </p>
                <div>
                  <label className="mb-0.5 block text-[10px] text-slate-400">Red de salud</label>
                  <select
                    className="field-input"
                    value={idRed ?? ''}
                    onChange={(e) => {
                      const v = Number(e.target.value) || undefined;
                      setIdRed(v);
                      setIdMicrored(undefined);
                      setIdIpress(undefined);
                    }}
                  >
                    <option value="">— Seleccionar red —</option>
                    {(data.redes ?? []).map((r) => (
                      <option key={r.id} value={r.id}>
                        {r.nombre}
                        {r.region ? ` (${r.region})` : ''}
                      </option>
                    ))}
                  </select>
                </div>
                {mostrarMicro && (
                  <div>
                    <label className="mb-0.5 block text-[10px] text-slate-400">Microred</label>
                    <select
                      className="field-input"
                      value={idMicrored ?? ''}
                      disabled={!idRed}
                      onChange={(e) => {
                        const v = Number(e.target.value) || undefined;
                        setIdMicrored(v);
                        setIdIpress(undefined);
                      }}
                    >
                      <option value="">— Seleccionar microred —</option>
                      {microredes.map((m) => (
                        <option key={m.id} value={m.id}>
                          {m.nombre}
                        </option>
                      ))}
                    </select>
                  </div>
                )}
                {mostrarIpress && (
                  <div>
                    <label className="mb-0.5 block text-[10px] text-slate-400">IPRESS</label>
                    <select
                      className="field-input"
                      value={idIpress ?? ''}
                      disabled={!idMicrored}
                      onChange={(e) => setIdIpress(Number(e.target.value) || undefined)}
                    >
                      <option value="">— Seleccionar IPRESS —</option>
                      {ipress.map((i) => (
                        <option key={i.id} value={i.id}>
                          {i.nombre}
                        </option>
                      ))}
                    </select>
                  </div>
                )}
              </div>
            )}

            <p className="text-[10px] text-slate-400">
              Asignación actual: {u.asignacion}. Puede reubicar al personal en otra red, microred o IPRESS al guardar.
            </p>
          </>
        )}

        {data.rolEditor === 'JefeRed' && data.microredes && data.microredes.length > 0 && (
          <div>
            <label className="mb-0.5 block text-[10px] uppercase tracking-wide text-slate-400">Microred</label>
            <select
              className="field-input"
              value={idMicrored ?? ''}
              onChange={(e) => setIdMicrored(Number(e.target.value) || undefined)}
            >
              <option value="">— Sin cambio / actual —</option>
              {data.microredes.map((m) => (
                <option key={m.id} value={m.id}>
                  {m.nombre}
                </option>
              ))}
            </select>
          </div>
        )}

        {data.rolEditor === 'JefeMicrored' && data.ipress && data.ipress.length > 0 && (
          <div>
            <label className="mb-0.5 block text-[10px] uppercase tracking-wide text-slate-400">IPRESS</label>
            <select
              className="field-input"
              value={idIpress ?? ''}
              onChange={(e) => setIdIpress(Number(e.target.value) || undefined)}
            >
              <option value="">— Sin cambio / actual —</option>
              {data.ipress.map((i) => (
                <option key={i.id} value={i.id}>
                  {i.nombre}
                </option>
              ))}
            </select>
          </div>
        )}

        <div className="flex flex-wrap gap-1.5 pt-1">
          <button type="button" className="cred-btn-primary" disabled={saving} onClick={guardar}>
            {saving ? 'Guardando…' : 'Guardar cambios'}
          </button>
          <a href="/Usuario" className="cred-btn-ghost">
            Volver al listado
          </a>
        </div>
      </div>
    </div>
  );
}
