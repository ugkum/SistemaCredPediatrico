import { useCallback, useEffect, useMemo, useState } from 'react';
import { licenciasApi } from '../api/licenciasClient';
import { pagosApi } from '../api/pagosClient';
import { abrirCulqiCheckout } from '../lib/culqiCheckout';
import type { LicenciaAcceso, PagoOpciones, RedPago } from '../types';

type MetodoUi = 'qr' | 'yape' | 'plin' | 'tarjeta' | 'pagoefectivo';

const METODOS: { id: MetodoUi; titulo: string; subtitulo: string; badge?: string; metodoApi?: 'ManualYape' | 'ManualPlin' }[] = [
  { id: 'qr', titulo: 'Código QR', subtitulo: 'Al toque con Yape, Plin y más', badge: 'RECOMENDADO' },
  { id: 'yape', titulo: 'Yape', subtitulo: 'Normalmente en 5 minutos', metodoApi: 'ManualYape' },
  { id: 'plin', titulo: 'Plin', subtitulo: 'Normalmente en 5 minutos', metodoApi: 'ManualPlin' },
  { id: 'tarjeta', titulo: 'Tarjeta de crédito / débito', subtitulo: 'Al instante' },
  { id: 'pagoefectivo', titulo: 'PagoEfectivo', subtitulo: 'Normalmente en 5 minutos' }
];

export function RenovarLicenciaPage() {
  const [licencia, setLicencia] = useState<LicenciaAcceso | null>(null);
  const [opts, setOpts] = useState<PagoOpciones | null>(null);
  const [historial, setHistorial] = useState<RedPago[]>([]);
  const [metodo, setMetodo] = useState<MetodoUi>('yape');
  const [meses, setMeses] = useState(1);
  const [referencia, setReferencia] = useState('');
  const [loading, setLoading] = useState(true);
  const [enviando, setEnviando] = useState(false);
  const [error, setError] = useState('');
  const [ok, setOk] = useState('');
  const [tab, setTab] = useState<'renovar' | 'historial'>('renovar');

  const cargar = useCallback(async () => {
    setLoading(true);
    try {
      const [lic, op, pagos] = await Promise.all([
        licenciasApi.miRed(),
        pagosApi.opciones(),
        pagosApi.misPagos().catch(() => [] as RedPago[])
      ]);
      setLicencia(lic);
      setOpts(op);
      setHistorial(pagos);
      if (op.numeroYape) setMetodo('yape');
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Error al cargar');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    cargar();
  }, [cargar]);

  const monto = useMemo(() => (opts ? opts.montoMensual * meses : 0), [opts, meses]);
  const ultimoOk = historial.find((p) => p.estado === 'Completado');
  const vencida = licencia?.requiereRenovacion || (licencia?.diasRestantes != null && licencia.diasRestantes < 0);

  const metodoManual = METODOS.find((m) => m.id === metodo)?.metodoApi;
  const culqiListo = opts?.culqiHabilitado && opts.culqiPublicKey;
  const manualListo = opts?.manualHabilitado && (opts.numeroYape || opts.numeroPlin);

  const enviarManual = async () => {
    if (!metodoManual) return;
    if (!referencia.trim()) {
      setError('Ingrese el número de operación después de pagar.');
      return;
    }
    setEnviando(true);
    setError('');
    try {
      const r = await pagosApi.registrarManual({
        metodo: metodoManual,
        referenciaOperacion: referencia.trim(),
        meses,
        monto
      });
      setOk(r.mensaje);
      setReferencia('');
      await cargar();
      if (r.pago.estado === 'Completado') {
        setTimeout(() => { window.location.href = '/'; }, 1800);
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Error');
    } finally {
      setEnviando(false);
    }
  };

  const repetir = (p: RedPago) => {
    setMeses(p.meses);
    setMetodo(p.metodo.includes('Plin') ? 'plin' : p.metodo === 'Culqi' ? 'tarjeta' : 'yape');
    setTab('renovar');
  };

  const usaCulqiParaMetodo = (id: MetodoUi) =>
    culqiListo && (id === 'tarjeta' || id === 'qr' || id === 'pagoefectivo' || id === 'yape');

  const pagarConCulqi = async () => {
    const usarOrden = metodo === 'qr' || metodo === 'pagoefectivo';
    setEnviando(true);
    setError('');
    try {
      const ini = await pagosApi.culqiIniciar(meses, usarOrden);
      await abrirCulqiCheckout(
        {
          publicKey: ini.publicKey,
          title: ini.titulo,
          amountCentimos: ini.amountCentimos,
          orderId: ini.orderId,
          email: ini.emailSugerido,
          paymentMethods: {
            tarjeta: metodo === 'tarjeta' || metodo === 'qr',
            yape: metodo === 'yape',
            bancaMovil: usarOrden,
            agente: metodo === 'pagoefectivo',
            billetera: metodo === 'qr'
          }
        },
        async (tokenId, email) => {
          const r = await pagosApi.culqiCargo(tokenId, meses, email);
          setOk(r.mensaje);
          await cargar();
          setTimeout(() => { window.location.href = '/'; }, 1800);
        },
        async (orderId) => {
          let lastErr = '';
          for (let i = 0; i < 6; i++) {
            if (i > 0) await new Promise((r) => setTimeout(r, 2500));
            try {
              const r = await pagosApi.culqiOrden(orderId, meses);
              setOk(r.mensaje);
              await cargar();
              setTimeout(() => { window.location.href = '/'; }, 1800);
              return;
            } catch (e) {
              lastErr = e instanceof Error ? e.message : 'Error';
            }
          }
          setError(lastErr || 'Pago en proceso. Actualice la página en unos minutos.');
        }
      );
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Error al abrir Culqi');
    } finally {
      setEnviando(false);
    }
  };

  if (loading) {
    return (
      <div className="renovar-shell flex min-h-screen items-center justify-center bg-[#1a1d24] text-slate-300">
        Cargando…
      </div>
    );
  }

  return (
    <div className="renovar-shell flex min-h-screen bg-[#1a1d24] text-slate-100 font-[Inter,system-ui,sans-serif]">
      {/* Sidebar */}
      <aside className="hidden w-56 shrink-0 flex-col border-r border-white/10 bg-[#12151a] p-4 md:flex">
        <p className="mb-6 text-xs font-semibold uppercase tracking-wide text-slate-400">Mi cuenta</p>
        <nav className="space-y-1 text-sm">
          <button
            type="button"
            className={`block w-full rounded px-3 py-2 text-left ${tab === 'renovar' ? 'bg-white/10 font-medium text-white' : 'text-slate-400 hover:bg-white/5'}`}
            onClick={() => setTab('renovar')}
          >
            Renovar licencia
          </button>
          <button
            type="button"
            className={`block w-full rounded px-3 py-2 text-left ${tab === 'historial' ? 'bg-white/10 font-medium text-white' : 'text-slate-400 hover:bg-white/5'}`}
            onClick={() => setTab('historial')}
          >
            Historial
          </button>
        </nav>
        <form action="/Account/Logout" method="post" className="mt-auto pt-8">
          <input type="hidden" name="__RequestVerificationToken" value={getAntiForgery()} />
          <button type="submit" className="w-full rounded px-3 py-2 text-left text-sm text-slate-400 hover:bg-white/5">
            Salir
          </button>
        </form>
      </aside>

      {/* Main */}
      <main className="flex flex-1 flex-col lg:flex-row">
        <div className="flex-1 p-4 md:p-6">
          <div className="mb-4 md:hidden">
            <select
              className="rounded border border-white/10 bg-[#12151a] px-3 py-2 text-sm"
              value={tab}
              onChange={(e) => setTab(e.target.value as 'renovar' | 'historial')}
            >
              <option value="renovar">Renovar licencia</option>
              <option value="historial">Historial</option>
            </select>
          </div>

          {tab === 'historial' ? (
            <HistorialPanel historial={historial} onRepetir={repetir} />
          ) : (
            <>
              <h1 className="text-xl font-semibold text-white">Renovar licencia</h1>
              <p className="mt-1 text-sm text-slate-400">
                {licencia?.nombreRed} — Plan {licencia?.plan ?? opts?.plan}
                {vencida && <span className="ml-2 rounded bg-red-500/20 px-2 py-0.5 text-xs text-red-300">Vencida</span>}
              </p>

              {ok && (
                <div className="mt-4 rounded-lg border border-emerald-500/30 bg-emerald-500/10 px-4 py-3 text-sm text-emerald-200">
                  {ok}
                </div>
              )}
              {error && (
                <div className="mt-4 rounded-lg border border-red-500/30 bg-red-500/10 px-4 py-3 text-sm text-red-200">
                  {error}
                </div>
              )}

              <div className="mt-4 flex flex-wrap items-end gap-3">
                <label className="text-xs text-slate-400">
                  Periodo
                  <select
                    className="mt-1 block rounded-lg border border-white/10 bg-[#12151a] px-3 py-2 text-sm text-white"
                    value={meses}
                    onChange={(e) => setMeses(Number(e.target.value))}
                  >
                    {[1, 2, 3, 6, 12].map((m) => (
                      <option key={m} value={m}>{m} mes{m > 1 ? 'es' : ''}</option>
                    ))}
                  </select>
                </label>
                <div>
                  <p className="text-xs text-slate-500">Total a pagar</p>
                  <p className="text-2xl font-bold text-white">S/ {monto.toFixed(2)}</p>
                </div>
              </div>

              {opts?.instruccionesManual && (
                <div className="mt-4 rounded border border-amber-500/30 bg-amber-500/10 px-3 py-2 text-[11px] text-amber-100">
                  {opts.instruccionesManual}
                </div>
              )}
              {opts?.instruccionesCliente && opts.instruccionesManual !== opts.instruccionesCliente && (
                <div className="mt-2 rounded border border-white/10 bg-[#161a22] px-3 py-2 text-[10px] text-slate-400">
                  {opts.instruccionesCliente}
                </div>
              )}

              <p className="mt-6 text-xs font-semibold uppercase tracking-wide text-slate-500">Método de pago</p>
              <div className="mt-2 space-y-2">
                {METODOS.map((m) => {
                  const disabled =
                    (m.id === 'qr' || m.id === 'tarjeta' || m.id === 'pagoefectivo') && !culqiListo
                      ? true
                      : (m.id === 'yape' && !opts?.numeroYape && !culqiListo)
                      || (m.id === 'plin' && !opts?.numeroPlin && !culqiListo);

                  return (
                    <button
                      key={m.id}
                      type="button"
                      disabled={disabled && !manualListo && m.id !== 'qr'}
                      onClick={() => !disabled && setMetodo(m.id)}
                      className={`flex w-full items-center gap-3 rounded-xl border px-4 py-3 text-left transition ${
                        metodo === m.id
                          ? 'border-emerald-500/60 bg-[#1e242d] ring-1 ring-emerald-500/30'
                          : 'border-white/10 bg-[#161a22] hover:border-white/20'
                      } ${disabled && m.id !== 'yape' && m.id !== 'plin' ? 'opacity-50' : ''}`}
                    >
                      <MetodoIcon id={m.id} />
                      <div className="flex-1 min-w-0">
                        <div className="flex items-center gap-2">
                          <span className="font-medium text-white">{m.titulo}</span>
                          {m.badge && (
                            <span className="rounded bg-emerald-600/80 px-1.5 py-0.5 text-[10px] font-semibold uppercase">
                              {m.badge}
                            </span>
                          )}
                        </div>
                        <p className="text-xs text-slate-400">{m.subtitulo}</p>
                        {disabled && (m.id === 'qr' || m.id === 'tarjeta') && (
                          <p className="mt-0.5 text-[10px] text-amber-400/90">Requiere activar Culqi (pago al instante → BCP)</p>
                        )}
                      </div>
                    </button>
                  );
                })}
              </div>

              {/* Culqi — tarjeta, Yape instantáneo, QR, PagoEfectivo */}
              {usaCulqiParaMetodo(metodo) && (
                <div className="mt-4 rounded-xl border border-emerald-500/40 bg-emerald-500/10 p-4">
                  <p className="text-sm font-medium text-white">
                    Pago seguro Culqi — S/ {monto.toFixed(2)}
                  </p>
                  <p className="mt-1 text-xs text-emerald-100/80">
                    {metodo === 'tarjeta' && 'Tarjeta débito/crédito — activación al instante.'}
                    {metodo === 'yape' && 'Yape con código OTP — activación al instante.'}
                    {metodo === 'qr' && 'QR Yape, Plin y billeteras — confirme al terminar.'}
                    {metodo === 'pagoefectivo' && 'PagoEfectivo — agentes y bodegas (5–30 min).'}
                  </p>
                  <button
                    type="button"
                    disabled={enviando}
                    onClick={pagarConCulqi}
                    className="mt-4 w-full rounded-lg bg-emerald-600 py-3 text-sm font-bold text-white hover:bg-emerald-500 disabled:opacity-60"
                  >
                    {enviando ? 'Procesando…' : 'Pagar ahora con Culqi'}
                  </button>
                </div>
              )}

              {/* Manual Yape/Plin (sin Culqi o alternativa) */}
              {(metodo === 'yape' || metodo === 'plin') && manualListo && !usaCulqiParaMetodo(metodo) && (
                <div className="mt-4 rounded-xl border border-white/10 bg-[#161a22] p-4">
                  <p className="text-sm font-medium text-white">
                    Pague S/ {monto.toFixed(2)} a{' '}
                    <span className="text-emerald-400">{opts?.titularCuenta ?? 'UGKUM INNOVA'}</span>
                  </p>
                  <p className="mt-1 font-mono text-lg text-white">
                    {metodo === 'yape' ? opts?.numeroYape : opts?.numeroPlin}
                  </p>
                  <p className="mt-2 text-xs text-slate-400">
                    Abra {metodo === 'yape' ? 'Yape' : 'Plin'}, yapee el monto y copie el número de operación.
                  </p>
                  <label className="mt-3 block text-xs text-slate-400">
                    N.º de operación
                    <input
                      className="mt-1 w-full rounded-lg border border-white/10 bg-[#12151a] px-3 py-2 font-mono text-sm text-white"
                      placeholder="0123456789"
                      value={referencia}
                      onChange={(e) => setReferencia(e.target.value)}
                    />
                  </label>
                  <button
                    type="button"
                    disabled={enviando}
                    onClick={enviarManual}
                    className="mt-4 w-full rounded-lg bg-emerald-600 py-2.5 text-sm font-semibold text-white hover:bg-emerald-500 disabled:opacity-60"
                  >
                    {enviando ? 'Registrando…' : 'Confirmar pago y activar licencia'}
                  </button>
                  {!culqiListo && (
                    <p className="mt-2 text-center text-[10px] text-slate-500">
                      UGKUM revisará el pago y activará en minutos.
                    </p>
                  )}
                  {culqiListo && metodo === 'yape' && (
                    <p className="mt-3 text-center text-[10px] text-slate-400">
                      ¿Prefiere pago al instante? Seleccione Yape arriba y use Culqi.
                    </p>
                  )}
                </div>
              )}

              {(metodo === 'yape' || metodo === 'plin') && manualListo && culqiListo && (
                <details className="mt-3 rounded-xl border border-white/10 bg-[#161a22] p-3 text-[11px] text-slate-400">
                  <summary className="cursor-pointer text-white">Pagar manualmente (Yape/Plin a número)</summary>
                  <div className="mt-3 space-y-2">
                    <p className="font-mono text-white">{metodo === 'yape' ? opts?.numeroYape : opts?.numeroPlin}</p>
                    <input
                      className="w-full rounded-lg border border-white/10 bg-[#12151a] px-3 py-2 font-mono text-sm text-white"
                      placeholder="N.º operación"
                      value={referencia}
                      onChange={(e) => setReferencia(e.target.value)}
                    />
                    <button type="button" disabled={enviando} onClick={enviarManual} className="w-full rounded-lg bg-slate-600 py-2 text-white">
                      Registrar pago manual
                    </button>
                  </div>
                </details>
              )}
            </>
          )}
        </div>

        {/* Resumen derecho — estilo Betano */}
        <aside className="w-full border-t border-white/10 bg-[#12151a] p-4 lg:w-72 lg:border-t-0 lg:border-l">
          <p className="text-xs font-semibold uppercase text-slate-500">Licencia</p>
          <p className="mt-2 text-2xl font-bold text-white">
            {licencia?.diasRestantes != null && licencia.diasRestantes >= 0
              ? `${licencia.diasRestantes} días`
              : 'Sin vigencia'}
          </p>
          <p className="text-xs text-slate-400">
            {opts?.fechaFin
              ? `Vence ${new Date(opts.fechaFin).toLocaleDateString('es-PE')}`
              : licencia?.estado}
          </p>
          <p className="mt-4 text-xs text-slate-500">Monto mensual</p>
          <p className="text-lg font-semibold text-white">S/ {(opts?.montoMensual ?? 0).toFixed(2)}</p>

          {ultimoOk && (
            <div className="mt-6 rounded-xl border border-white/10 bg-[#161a22] p-3">
              <p className="text-xs text-slate-500">Último pago</p>
              <p className="mt-1 text-sm font-medium text-white">
                {ultimoOk.metodo.replace('Manual', '')} · S/ {ultimoOk.monto.toFixed(2)}
              </p>
              <p className="text-[10px] text-slate-400">
                {new Date(ultimoOk.fechaRegistro).toLocaleString('es-PE')}
              </p>
              <button
                type="button"
                onClick={() => repetir(ultimoOk)}
                className="mt-3 w-full rounded-lg bg-emerald-600 py-2 text-xs font-bold uppercase tracking-wide text-white hover:bg-emerald-500"
              >
                Repetir
              </button>
            </div>
          )}

          <p className="mt-6 text-[10px] leading-relaxed text-slate-500">
            Los pagos con pasarela Culqi/Niubiz se abonan a la cuenta BCP de UGKUM INNOVA (1–2 días hábiles tarjetas; Yape al instante).
          </p>
        </aside>
      </main>
    </div>
  );
}

function HistorialPanel({ historial, onRepetir }: { historial: RedPago[]; onRepetir: (p: RedPago) => void }) {
  if (historial.length === 0) {
    return <p className="text-sm text-slate-400">Sin pagos registrados.</p>;
  }
  return (
    <div className="space-y-2">
      <h2 className="text-lg font-semibold text-white">Historial de pagos</h2>
      {historial.map((p) => (
        <div key={p.id} className="flex items-center justify-between rounded-xl border border-white/10 bg-[#161a22] px-4 py-3">
          <div>
            <p className="text-sm text-white">{p.metodo.replace('Manual', '')} · S/ {p.monto.toFixed(2)}</p>
            <p className="text-[10px] text-slate-400">{new Date(p.fechaRegistro).toLocaleString('es-PE')}</p>
            <EstadoPago estado={p.estado} />
          </div>
          {p.estado === 'Completado' && (
            <button type="button" className="text-xs font-semibold text-emerald-400" onClick={() => onRepetir(p)}>
              Repetir
            </button>
          )}
        </div>
      ))}
    </div>
  );
}

function EstadoPago({ estado }: { estado: string }) {
  const cls =
    estado === 'Completado' ? 'text-emerald-400' :
    estado === 'Pendiente' ? 'text-amber-400' : 'text-red-400';
  return <span className={`text-[10px] font-medium ${cls}`}>{estado}</span>;
}

function MetodoIcon({ id }: { id: MetodoUi }) {
  const base = 'flex h-10 w-10 shrink-0 items-center justify-center rounded-lg text-lg font-bold';
  if (id === 'qr') return <div className={`${base} bg-white/10`}>QR</div>;
  if (id === 'yape') return <div className={`${base} bg-purple-600 text-white`}>Y</div>;
  if (id === 'plin') return <div className={`${base} bg-green-600 text-white`}>P</div>;
  if (id === 'tarjeta') return <div className={`${base} bg-blue-600/80`}>💳</div>;
  return <div className={`${base} bg-orange-600/80`}>PE</div>;
}

function getAntiForgery(): string {
  const el = document.querySelector<HTMLInputElement>('#csrf-logout, input[name="__RequestVerificationToken"]');
  return el?.value ?? '';
}
