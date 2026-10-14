import { useCallback, useEffect, useState } from 'react';
import type { ReactNode } from 'react';
import { gestionApi } from '../api/gestionClient';
import { Toast } from '../components/Toast';
import type { CrearUsuarioContexto } from '../types';

export function UsuarioCrearConsole() {
  const [ctx, setCtx] = useState<CrearUsuarioContexto | null>(null);
  const [dni, setDni] = useState('');
  const [nombre, setNombre] = useState('');
  const [apellido, setApellido] = useState('');
  const [email, setEmail] = useState('');
  const [rol, setRol] = useState('');
  const [disaHis, setDisaHis] = useState('');
  const [redHis, setRedHis] = useState('');
  const [microHis, setMicroHis] = useState('');
  const [idEstHis, setIdEstHis] = useState<number | undefined>();
  const [idMicrored, setIdMicrored] = useState<number | undefined>();
  const [idIpress, setIdIpress] = useState<number | undefined>();
  const [redesHis, setRedesHis] = useState<string[]>([]);
  const [microsHis, setMicrosHis] = useState<string[]>([]);
  const [ipressHis, setIpressHis] = useState<{ idEstablecimientoHis: number; nombre: string; renipress?: string }[]>([]);
  const [orgResuelta, setOrgResuelta] = useState('');
  const [idRed, setIdRed] = useState<number | undefined>();
  const [idMicroRes, setIdMicroRes] = useState<number | undefined>();
  const [idIpressRes, setIdIpressRes] = useState<number | undefined>();
  const [saving, setSaving] = useState(false);
  const [claveMostrada, setClaveMostrada] = useState<string | null>(null);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);
  const [errors, setErrors] = useState<Record<string, string>>({});

  useEffect(() => {
    gestionApi.usuarios.crearContexto().then(setCtx).catch(() => {});
  }, []);

  const resolverOrg = useCallback(async (disa: string, red: string, micro?: string, est?: number) => {
    if (!red) { setOrgResuelta(''); return; }
    try {
      const r = await gestionApi.usuarios.hisResolver({ disa, red, microRed: micro, idEstablecimientoHis: est });
      setIdRed(r.idRed ?? undefined);
      setIdMicroRes(r.idMicrored ?? undefined);
      setIdIpressRes(r.idIpress ?? undefined);
      const p: string[] = [];
      if (r.idRed) p.push(`Red #${r.idRed}`);
      if (r.idMicrored) p.push(`Microred #${r.idMicrored}`);
      if (r.idIpress) p.push(`IPRESS #${r.idIpress}`);
      setOrgResuelta(p.length ? `Vinculado: ${p.join(' · ')}` : 'Sincronizando estructura…');
    } catch {
      setOrgResuelta('');
    }
  }, []);

  useEffect(() => {
    if (!ctx?.usarMaestroHis || !disaHis) { setRedesHis([]); return; }
    gestionApi.usuarios.hisRedes(disaHis).then(setRedesHis).catch(() => setRedesHis([]));
  }, [ctx?.usarMaestroHis, disaHis]);

  useEffect(() => {
    if (!ctx?.usarMaestroHis || !disaHis || !redHis) {
      setMicrosHis([]);
      return;
    }
    gestionApi.usuarios.hisMicroredes(disaHis, redHis).then(setMicrosHis).catch(() => setMicrosHis([]));
    resolverOrg(disaHis, redHis);
  }, [ctx?.usarMaestroHis, disaHis, redHis, resolverOrg]);

  useEffect(() => {
    if (!ctx?.usarMaestroHis || !disaHis || !redHis || !microHis) {
      setIpressHis([]);
      return;
    }
    gestionApi.usuarios.hisEstablecimientos(disaHis, redHis, microHis)
      .then(setIpressHis)
      .catch(() => setIpressHis([]));
    resolverOrg(disaHis, redHis, microHis);
  }, [ctx?.usarMaestroHis, disaHis, redHis, microHis, resolverOrg]);

  useEffect(() => {
    if (idEstHis) resolverOrg(disaHis, redHis, microHis, idEstHis);
  }, [idEstHis, disaHis, redHis, microHis, resolverOrg]);

  const validar = () => {
    const e: Record<string, string> = {};
    if (!/^\d{8}$/.test(dni)) e.dni = 'DNI: 8 dígitos';
    if (!nombre.trim()) e.nombre = 'Requerido';
    if (!apellido.trim()) e.apellido = 'Requerido';
    if (!email.trim() || !email.includes('@')) e.email = 'Correo inválido';
    if (!rol) e.rol = 'Seleccione rol';
    if (ctx?.rolCreador === 'JefeRed' && !idMicrored) e.idMicrored = 'Seleccione microred';
    if (ctx?.rolCreador === 'JefeMicrored' && !idIpress) e.idIpress = 'Seleccione IPRESS';
    if (ctx?.usarMaestroHis && rol && !redHis) e.redHis = 'Seleccione red HIS';
    setErrors(e);
    return Object.keys(e).length === 0;
  };

  const guardar = async () => {
    if (!validar()) return;
    setSaving(true);
    try {
      const body = {
        dni,
        nombre: nombre.toUpperCase(),
        apellido: apellido.toUpperCase(),
        email: email.trim(),
        rol,
        idRed: ctx?.usarMaestroHis ? idRed : undefined,
        idMicrored: ctx?.rolCreador === 'JefeRed' ? idMicrored : idMicroRes,
        idIpress: ctx?.rolCreador === 'JefeMicrored' ? idIpress : idIpressRes,
        disaHis: disaHis || undefined,
        redHis: redHis || undefined,
        microRedHis: microHis || undefined,
        idEstablecimientoHis: idEstHis
      };
      const r = await gestionApi.usuarios.crear(body);
      if (r.correoEnviado) {
        setToast({
          type: 'ok',
          msg: `${r.mensaje} Se envió la clave al correo ${email.trim()}.`
        });
        setTimeout(() => { window.location.href = '/Usuario'; }, 2200);
      } else if (r.passwordTemporal) {
        setClaveMostrada(r.passwordTemporal);
        setToast({
          type: 'ok',
          msg: `${r.mensaje} El correo no está configurado en el servidor — copie la clave de abajo.`
        });
      } else {
        setToast({ type: 'err', msg: r.avisoCorreo ?? r.mensaje });
      }
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error al crear' });
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="cred-shell max-w-xl">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <p className="text-xs font-semibold text-slate-800">Nuevo usuario</p>
        <p className="text-[11px] text-slate-500">Alta de cuenta CRED UGKUM INNOVA</p>
      </div>

      <div className="cred-panel cred-panel-pad space-y-3">
        <div className="grid grid-cols-1 gap-2 sm:grid-cols-3">
          <Field label="DNI" error={errors.dni}>
            <input
              className="field-input"
              maxLength={8}
              value={dni}
              onChange={(e) => setDni(e.target.value.replace(/\D/g, ''))}
              placeholder="12345678"
            />
          </Field>
          <Field label="Nombres" error={errors.nombre}>
            <input className="field-input uppercase" value={nombre} onChange={(e) => setNombre(e.target.value)} />
          </Field>
          <Field label="Apellidos" error={errors.apellido}>
            <input className="field-input uppercase" value={apellido} onChange={(e) => setApellido(e.target.value)} />
          </Field>
        </div>

        <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
          <Field label="Correo" error={errors.email}>
            <input
              type="email"
              className="field-input"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              placeholder="usuario@ugkum-innova.pe"
            />
          </Field>
          <Field label="Rol" error={errors.rol}>
            <select className="field-input" value={rol} onChange={(e) => setRol(e.target.value)}>
              <option value="">— Seleccionar —</option>
              {ctx?.rolesDisponibles.map((r) => (
                <option key={r} value={r}>{r}</option>
              ))}
            </select>
          </Field>
        </div>

        {ctx?.usarMaestroHis && (
          <div className="rounded border border-slate-200 bg-slate-50/80 p-2.5 space-y-2">
            <p className="text-[10px] font-medium uppercase tracking-wide text-slate-500">Maestro HIS</p>
            <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
              <Field label="Zona (catálogo HIS)">
                <select className="field-input" value={disaHis} onChange={(e) => { setDisaHis(e.target.value); setRedHis(''); setMicroHis(''); setIdEstHis(undefined); }}>
                  <option value="">— Zona —</option>
                  {ctx.disasHis.map((d) => <option key={d} value={d}>{d}</option>)}
                </select>
              </Field>
              <Field label="Red" error={errors.redHis}>
                <select className="field-input" value={redHis} disabled={!disaHis} onChange={(e) => { setRedHis(e.target.value); setMicroHis(''); setIdEstHis(undefined); }}>
                  <option value="">— Red —</option>
                  {redesHis.map((r) => <option key={r} value={r}>{r}</option>)}
                </select>
              </Field>
            </div>
            {orgResuelta && <p className="text-[10px] text-emerald-700">{orgResuelta}</p>}
          </div>
        )}

        {ctx?.rolCreador === 'JefeRed' && ctx.microredes && (
          <Field label="Microred" error={errors.idMicrored}>
            <select className="field-input" value={idMicrored ?? ''} onChange={(e) => setIdMicrored(Number(e.target.value) || undefined)}>
              <option value="">— Seleccionar —</option>
              {ctx.microredes.map((m) => <option key={m.id} value={m.id}>{m.nombre}</option>)}
            </select>
          </Field>
        )}

        {ctx?.rolCreador === 'JefeMicrored' && ctx.ipress && (
          <Field label="IPRESS" error={errors.idIpress}>
            <select className="field-input" value={idIpress ?? ''} onChange={(e) => setIdIpress(Number(e.target.value) || undefined)}>
              <option value="">— Seleccionar —</option>
              {ctx.ipress.map((i) => <option key={i.id} value={i.id}>{i.nombre}</option>)}
            </select>
          </Field>
        )}

        <div className="rounded border border-blue-100 bg-blue-50/60 px-2.5 py-2 text-[11px] text-blue-800">
          Al crear, se genera una clave segura. En Azure el correo suele estar desactivado: copie la clave que aparece en pantalla y compártala al usuario.
        </div>

        {claveMostrada && (
          <div className="rounded border-2 border-amber-300 bg-amber-50 px-3 py-3 space-y-2">
            <p className="text-xs font-semibold text-amber-900">Clave temporal — cópiela ahora</p>
            <p className="font-mono text-sm font-bold text-slate-900 select-all">{claveMostrada}</p>
            <p className="text-[11px] text-amber-800">
              Correo: <strong>{email.trim()}</strong> · El usuario inicia sesión con ese correo y esta clave.
            </p>
            <button type="button" className="cred-btn-primary" onClick={() => { window.location.href = '/Usuario'; }}>
              Ya copié la clave — ir a usuarios
            </button>
          </div>
        )}

        <div className="flex flex-wrap gap-1.5 pt-1">
          <button type="button" className="cred-btn-primary" disabled={saving || !!claveMostrada} onClick={guardar}>
            {saving ? 'Guardando…' : 'Crear usuario'}
          </button>
          <a href="/Usuario" className="cred-btn-ghost">Cancelar</a>
        </div>
      </div>
    </div>
  );
}

function Field({ label, error, children }: { label: string; error?: string; children: ReactNode }) {
  return (
    <div>
      <label className="mb-0.5 block text-[10px] uppercase tracking-wide text-slate-400">{label}</label>
      {children}
      {error && <p className="mt-0.5 text-[10px] text-red-600">{error}</p>}
    </div>
  );
}
