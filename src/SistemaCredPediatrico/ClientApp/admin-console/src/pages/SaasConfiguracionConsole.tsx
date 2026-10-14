import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { saasConfigApi } from '../api/saasConfigClient';
import { Toast } from '../components/Toast';
import type { SaasConfiguracionPago, SaasConfiguracionPagoGuardar } from '../types';

const emptyForm = (): SaasConfiguracionPagoGuardar => ({
  ruc: '',
  razonSocial: '',
  titularCuenta: 'UGKUM INNOVA',
  banco: 'BCP',
  numeroCuenta: '',
  cci: '',
  emailComprobante: '',
  manualHabilitado: true,
  numeroYape: '',
  numeroPlin: '',
  autoAprobarManual: false,
  culqiHabilitado: false,
  culqiPublicKey: '',
  culqiSecretKey: '',
  instruccionesCliente: ''
});

export function SaasConfiguracionConsole() {
  const [form, setForm] = useState<SaasConfiguracionPagoGuardar>(emptyForm);
  const [estado, setEstado] = useState<SaasConfiguracionPago | null>(null);
  const [loading, setLoading] = useState(true);
  const [guardando, setGuardando] = useState(false);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);

  const cargar = useCallback(async () => {
    setLoading(true);
    try {
      const cfg = await saasConfigApi.obtener();
      setEstado(cfg);
      setForm({
        ruc: cfg.ruc ?? '',
        razonSocial: cfg.razonSocial ?? '',
        titularCuenta: cfg.titularCuenta ?? 'UGKUM INNOVA',
        banco: cfg.banco ?? 'BCP',
        numeroCuenta: cfg.numeroCuenta ?? '',
        cci: cfg.cci ?? '',
        emailComprobante: cfg.emailComprobante ?? '',
        manualHabilitado: cfg.manualHabilitado,
        numeroYape: cfg.numeroYape ?? '',
        numeroPlin: cfg.numeroPlin ?? '',
        autoAprobarManual: cfg.autoAprobarManual,
        culqiHabilitado: cfg.culqiHabilitado,
        culqiPublicKey: cfg.culqiPublicKey ?? '',
        culqiSecretKey: cfg.tieneCulqiSecretKey ? '********' : '',
        instruccionesCliente: cfg.instruccionesCliente ?? ''
      });
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error al cargar' });
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    cargar();
  }, [cargar]);

  const guardar = async () => {
    setGuardando(true);
    try {
      const r = await saasConfigApi.guardar(form);
      setToast({ type: 'ok', msg: r.mensaje });
      setEstado(r.configuracion);
      if (r.configuracion.tieneCulqiSecretKey) {
        setForm((f) => ({ ...f, culqiSecretKey: '********' }));
      }
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error al guardar' });
    } finally {
      setGuardando(false);
    }
  };

  const set = <K extends keyof SaasConfiguracionPagoGuardar>(key: K, val: SaasConfiguracionPagoGuardar[K]) =>
    setForm((f) => ({ ...f, [key]: val }));

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <p className="text-xs font-semibold text-slate-800">Cobro y pagos — UGKUM INNOVA</p>
        <p className="text-[11px] text-slate-500">
          Datos para recibir pagos (RUC, BCP, Yape/Plin) y pasarela Culqi. El Jefe de Red los ve al renovar licencia.
        </p>
        {estado?.aviso && (
          <div className="mt-2 rounded border border-amber-200 bg-amber-50 px-2 py-2 text-[10px] text-amber-900">
            {estado.aviso}
          </div>
        )}
        {estado && (
          <div className="mt-2 flex flex-wrap gap-2">
            <EstadoChip ok={estado.manualListo} label="Yape/Plin listo" />
            <EstadoChip ok={estado.culqiListo} label="Culqi listo (instantáneo)" />
            {estado.fechaActualizacion && (
              <span className="text-[10px] text-slate-400 self-center">
                Actualizado {new Date(estado.fechaActualizacion).toLocaleString('es-PE')}
              </span>
            )}
          </div>
        )}
      </div>

      {loading ? (
        <p className="text-[11px] text-slate-500 px-1">Cargando…</p>
      ) : (
        <div className="grid gap-2 lg:grid-cols-2">
          <section className="cred-panel cred-panel-pad space-y-3">
            <h2 className="text-[11px] font-semibold uppercase tracking-wide text-slate-500">
              Tus datos para recibir (BCP / facturación)
            </h2>
            <Field label="RUC" hint="11 dígitos — mismo del comercio Culqi">
              <input className="field-input" value={form.ruc ?? ''} onChange={(e) => set('ruc', e.target.value)} placeholder="20XXXXXXXXX" maxLength={11} />
            </Field>
            <Field label="Razón social">
              <input className="field-input" value={form.razonSocial ?? ''} onChange={(e) => set('razonSocial', e.target.value)} placeholder="UGKUM INNOVA S.A.C." />
            </Field>
            <Field label="Titular / nombre en Yape-Plin">
              <input className="field-input" value={form.titularCuenta ?? ''} onChange={(e) => set('titularCuenta', e.target.value)} />
            </Field>
            <div className="grid grid-cols-2 gap-2">
              <Field label="Banco">
                <select className="field-input" value={form.banco ?? 'BCP'} onChange={(e) => set('banco', e.target.value)}>
                  <option value="BCP">BCP</option>
                  <option value="BBVA">BBVA</option>
                  <option value="Interbank">Interbank</option>
                  <option value="Otro">Otro</option>
                </select>
              </Field>
              <Field label="N.º cuenta (referencia interna)">
                <input className="field-input font-mono text-[11px]" value={form.numeroCuenta ?? ''} onChange={(e) => set('numeroCuenta', e.target.value)} />
              </Field>
            </div>
            <Field label="CCI (20 dígitos)" hint="Para transferencias — no se muestra al cliente por defecto">
              <input className="field-input font-mono text-[11px]" value={form.cci ?? ''} onChange={(e) => set('cci', e.target.value)} maxLength={20} />
            </Field>
            <Field label="Correo comprobantes / facturación">
              <input type="email" className="field-input" value={form.emailComprobante ?? ''} onChange={(e) => set('emailComprobante', e.target.value)} />
            </Field>
          </section>

          <div className="space-y-2">
            <section className="cred-panel cred-panel-pad space-y-3">
              <h2 className="text-[11px] font-semibold uppercase tracking-wide text-slate-500">
                Cobro manual — Yape / Plin
              </h2>
              <label className="flex items-center gap-2 text-[11px]">
                <input type="checkbox" checked={form.manualHabilitado} onChange={(e) => set('manualHabilitado', e.target.checked)} />
                Habilitar Yape y Plin (cliente paga y registra operación)
              </label>
              <div className="grid grid-cols-2 gap-2">
                <Field label="Número Yape">
                  <input className="field-input font-mono" value={form.numeroYape ?? ''} onChange={(e) => set('numeroYape', e.target.value)} placeholder="9XXXXXXXX" />
                </Field>
                <Field label="Número Plin">
                  <input className="field-input font-mono" value={form.numeroPlin ?? ''} onChange={(e) => set('numeroPlin', e.target.value)} placeholder="9XXXXXXXX" />
                </Field>
              </div>
              <label className="flex items-center gap-2 text-[11px] text-amber-900">
                <input type="checkbox" checked={form.autoAprobarManual} onChange={(e) => set('autoAprobarManual', e.target.checked)} />
                Aprobar automáticamente (sin revisar operación — menos seguro)
              </label>
            </section>

            <section className="cred-panel cred-panel-pad space-y-3">
              <h2 className="text-[11px] font-semibold uppercase tracking-wide text-slate-500">
                Culqi — pago al instante (como Betano)
              </h2>
              <div className="rounded border border-blue-100 bg-blue-50 px-2 py-2 text-[10px] text-blue-900 leading-relaxed">
                <strong>¿Es gratis?</strong> Sí la afiliación — no hay mensualidad. Culqi cobra ~3.44% + S/0.20 por venta.
                Cree su cuenta en{' '}
                <a href="https://afiliate.culqi.com" target="_blank" rel="noreferrer" className="underline">
                  afiliate.culqi.com
                </a>{' '}
                con su RUC y cuenta BCP. En 1–3 días recibe llaves <code className="text-[9px]">pk_test_</code> /{' '}
                <code className="text-[9px]">sk_test_</code> para probar.
              </div>
              <label className="flex items-center gap-2 text-[11px]">
                <input type="checkbox" checked={form.culqiHabilitado} onChange={(e) => set('culqiHabilitado', e.target.checked)} />
                Activar Culqi (QR, tarjeta, Yape vía pasarela)
              </label>
              <Field label="Llave pública (pk_test_… o pk_live_…)">
                <input className="field-input font-mono text-[10px]" value={form.culqiPublicKey ?? ''} onChange={(e) => set('culqiPublicKey', e.target.value)} />
              </Field>
              <Field label="Llave secreta (sk_test_… o sk_live_…)" hint="Dejar ******** para no cambiar la guardada">
                <input type="password" className="field-input font-mono text-[10px]" value={form.culqiSecretKey ?? ''} onChange={(e) => set('culqiSecretKey', e.target.value)} placeholder={estado?.tieneCulqiSecretKey ? '********' : 'sk_...'} />
              </Field>
            </section>

            <section className="cred-panel cred-panel-pad space-y-2">
              <h2 className="text-[11px] font-semibold uppercase tracking-wide text-slate-500">
                Mensaje al cliente (Jefe de Red)
              </h2>
              <textarea
                className="field-input min-h-[72px] text-[11px]"
                value={form.instruccionesCliente ?? ''}
                onChange={(e) => set('instruccionesCliente', e.target.value)}
                placeholder="Ej.: Envíe comprobante a facturacion@ugkum.innova.pe. Horario de activación: lun–vie 8am–6pm."
              />
            </section>
          </div>
        </div>
      )}

      <div className="cred-panel cred-panel-pad flex flex-wrap gap-2">
        <button type="button" className="cred-btn-primary" disabled={loading || guardando} onClick={guardar}>
          {guardando ? 'Guardando…' : 'Guardar configuración'}
        </button>
        <button type="button" className="cred-btn-ghost" disabled={loading} onClick={cargar}>
          Recargar
        </button>
      </div>
    </div>
  );
}

function Field({ label, hint, children }: { label: string; hint?: string; children: ReactNode }) {
  return (
    <label className="block text-[10px] text-slate-500">
      {label}
      {hint && <span className="ml-1 text-slate-400">— {hint}</span>}
      <div className="mt-0.5">{children}</div>
    </label>
  );
}

function EstadoChip({ ok, label }: { ok: boolean; label: string }) {
  return (
    <span className={`rounded px-2 py-0.5 text-[10px] font-medium ${ok ? 'bg-emerald-50 text-emerald-800' : 'bg-slate-100 text-slate-500'}`}>
      {ok ? '✓' : '○'} {label}
    </span>
  );
}
