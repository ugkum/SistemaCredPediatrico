import { useEffect, useState } from 'react';
import { pagosApi } from '../api/pagosClient';
import type { PagoOpciones } from '../types';

type Props = {
  open: boolean;
  onClose: () => void;
  onSuccess?: (msg: string) => void;
};

export function RenovarLicenciaModal({ open, onClose, onSuccess }: Props) {
  const [opts, setOpts] = useState<PagoOpciones | null>(null);
  const [metodo, setMetodo] = useState<'ManualYape' | 'ManualPlin'>('ManualYape');
  const [referencia, setReferencia] = useState('');
  const [meses, setMeses] = useState(1);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!open) return;
    setError('');
    setReferencia('');
    pagosApi.opciones().then(setOpts).catch((e) => setError(e instanceof Error ? e.message : 'Error'));
  }, [open]);

  if (!open) return null;

  const monto = opts ? opts.montoMensual * meses : 0;

  const enviar = async () => {
    if (!referencia.trim()) {
      setError('Indique el número de operación.');
      return;
    }
    setLoading(true);
    setError('');
    try {
      const r = await pagosApi.registrarManual({
        metodo,
        referenciaOperacion: referencia.trim(),
        meses,
        monto
      });
      onSuccess?.(r.mensaje);
      onClose();
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Error al registrar');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="fixed inset-0 z-[60] flex items-center justify-center bg-black/40 p-4">
      <div className="w-full max-w-md rounded-lg bg-white p-4 shadow-lg space-y-3">
        <p className="text-sm font-semibold text-slate-900">Renovar licencia UGKUM INNOVA</p>

        {!opts?.puedePagar ? (
          <p className="text-[11px] text-slate-600">{opts?.mensaje ?? 'Cargando…'}</p>
        ) : (
          <>
            <p className="text-[11px] text-slate-600">
              Plan <strong>{opts.plan}</strong>
              {opts.fechaFin && (
                <> — vigente hasta {new Date(opts.fechaFin).toLocaleDateString('es-PE')}</>
              )}
            </p>

            {opts.instruccionesManual && (
              <div className="rounded border border-amber-200 bg-amber-50 px-2 py-1.5 text-[10px] text-amber-950">
                {opts.instruccionesManual}
              </div>
            )}

            <div className="grid grid-cols-2 gap-2 text-[10px]">
              <label className="text-slate-500">
                Meses a pagar
                <select className="field-input mt-0.5" value={meses} onChange={(e) => setMeses(Number(e.target.value))}>
                  {[1, 2, 3, 6, 12].map((m) => (
                    <option key={m} value={m}>{m} mes{m > 1 ? 'es' : ''}</option>
                  ))}
                </select>
              </label>
              <div className="flex flex-col justify-end">
                <span className="text-slate-400">Total</span>
                <span className="text-lg font-semibold text-slate-900">S/ {monto.toFixed(2)}</span>
              </div>
            </div>

            <div className="flex gap-2 text-[11px]">
              {opts.numeroYape && (
                <button
                  type="button"
                  className={`flex-1 rounded border px-2 py-1 ${metodo === 'ManualYape' ? 'border-purple-500 bg-purple-50' : 'border-slate-200'}`}
                  onClick={() => setMetodo('ManualYape')}
                >
                  Yape {opts.numeroYape}
                </button>
              )}
              {opts.numeroPlin && (
                <button
                  type="button"
                  className={`flex-1 rounded border px-2 py-1 ${metodo === 'ManualPlin' ? 'border-green-600 bg-green-50' : 'border-slate-200'}`}
                  onClick={() => setMetodo('ManualPlin')}
                >
                  Plin {opts.numeroPlin}
                </button>
              )}
            </div>

            <label className="block text-[10px] text-slate-500">
              N.º de operación (después de pagar)
              <input
                className="field-input mt-0.5 font-mono"
                placeholder="Ej. 0123456789"
                value={referencia}
                onChange={(e) => setReferencia(e.target.value)}
              />
            </label>

            {opts.culqiHabilitado && (
              <p className="text-[10px] text-slate-400">
                Pago con tarjeta/Yape automático (Culqi) — próximamente en esta pantalla.
              </p>
            )}
          </>
        )}

        {error && <p className="text-[11px] text-red-600">{error}</p>}

        <div className="flex gap-2 pt-1">
          {opts?.puedePagar && (
            <button type="button" className="cred-btn-primary flex-1" disabled={loading} onClick={enviar}>
              {loading ? 'Enviando…' : 'Registrar pago'}
            </button>
          )}
          <button type="button" className="cred-btn-ghost" onClick={onClose}>Cerrar</button>
        </div>
      </div>
    </div>
  );
}
