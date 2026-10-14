import { useCallback, useEffect, useState } from 'react';
import { licenciasApi } from '../api/licenciasClient';
import { pagosApi } from '../api/pagosClient';
import { MetricStrip } from '../components/MetricStrip';
import { Toast } from '../components/Toast';
import type { RedLicencia, RedLicenciaGuardar, RedPago } from '../types';

const PLANES = ['Gratis', 'Basico', 'Pro', 'Personalizado'];
const ESTADOS = ['Activo', 'Prueba', 'Vencido', 'Suspendido'];

export function LicenciasRedConsole() {
  const [items, setItems] = useState<RedLicencia[]>([]);
  const [q, setQ] = useState('');
  const [qDeb, setQDeb] = useState('');
  const [loading, setLoading] = useState(true);
  const [editId, setEditId] = useState<number | null>(null);
  const [form, setForm] = useState<RedLicenciaGuardar | null>(null);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);
  const [pendientes, setPendientes] = useState<RedPago[]>([]);

  useEffect(() => {
    pagosApi.pendientes().then(setPendientes).catch(() => {});
  }, []);

  useEffect(() => {
    const t = setTimeout(() => setQDeb(q.trim()), 300);
    return () => clearTimeout(t);
  }, [q]);

  const cargar = useCallback(async () => {
    setLoading(true);
    try {
      setItems(await licenciasApi.listar(qDeb || undefined));
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error' });
    } finally {
      setLoading(false);
    }
  }, [qDeb]);

  useEffect(() => {
    cargar();
  }, [cargar]);

  const abrirEditar = (r: RedLicencia) => {
    setEditId(r.idRed);
    setForm({
      plan: r.plan,
      estado: r.estado,
      esGratis: r.esGratis,
      fechaInicio: r.fechaInicio?.slice(0, 10) ?? null,
      fechaFin: r.fechaFin?.slice(0, 10) ?? null,
      montoMensual: r.montoMensual,
      moneda: r.moneda,
      notas: r.notas ?? ''
    });
  };

  const guardar = async () => {
    if (editId == null || !form) return;
    try {
      const r = await licenciasApi.guardar(editId, form);
      setToast({ type: 'ok', msg: r.mensaje });
      setEditId(null);
      cargar();
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error' });
    }
  };

  const extender = async (idRed: number, meses: number) => {
    try {
      const r = await licenciasApi.extender(idRed, meses);
      setToast({ type: 'ok', msg: r.mensaje });
      cargar();
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error' });
    }
  };

  const suspender = async (r: RedLicencia) => {
    const susp = r.estado !== 'Suspendido';
    if (!confirm(susp ? `¿Suspender red «${r.nombreRed}»?` : `¿Reactivar red «${r.nombreRed}»?`)) return;
    try {
      const res = await licenciasApi.suspender(r.idRed, susp);
      setToast({ type: 'ok', msg: res.mensaje });
      cargar();
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error' });
    }
  };

  const aprobarPago = async (p: RedPago) => {
    try {
      const r = await pagosApi.aprobar(p.id);
      setToast({ type: 'ok', msg: r.mensaje });
      setPendientes((prev) => prev.filter((x) => x.id !== p.id));
      cargar();
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error' });
    }
  };

  const rechazarPago = async (p: RedPago) => {
    const motivo = prompt('Motivo del rechazo (opcional):') ?? undefined;
    try {
      const r = await pagosApi.rechazar(p.id, motivo);
      setToast({ type: 'ok', msg: r.mensaje });
      setPendientes((prev) => prev.filter((x) => x.id !== p.id));
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error' });
    }
  };

  const totales = {
    redes: items.length,
    gratis: items.filter((i) => i.esGratis).length,
    suspendidas: items.filter((i) => i.estado === 'Suspendido').length,
    ingreso: items.filter((i) => !i.esGratis && i.estado === 'Activo').reduce((s, i) => s + i.montoMensual, 0)
  };

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <p className="text-xs font-semibold text-slate-800">Licencias SaaS — UGKUM INNOVA</p>
        <p className="text-[11px] text-slate-500">
          Control de acceso y cobro por red. Defina monto, fecha inicio/fin y desmarque «gratis» — al vencer, el Jefe de Red irá a pagar automáticamente.
        </p>
      </div>

      <MetricStrip
        items={[
          { label: 'Redes', value: totales.redes },
          { label: 'Gratis', value: totales.gratis },
          { label: 'Suspendidas', value: totales.suspendidas },
          { label: 'Pagos pend.', value: pendientes.length },
          { label: 'MRR activo (S/)', value: totales.ingreso.toFixed(0) }
        ]}
      />

      {pendientes.length > 0 && (
        <div className="cred-panel cred-panel-pad space-y-2 border-amber-200 bg-amber-50/50">
          <p className="text-xs font-semibold text-amber-950">Pagos Yape/Plin por confirmar</p>
          <div className="cred-scroll rounded border border-amber-100 bg-white" style={{ maxHeight: '200px' }}>
            <table className="cred-table cred-table-wrap min-w-[640px]">
              <thead>
                <tr>
                  <th>Red</th>
                  <th>Método</th>
                  <th>Monto</th>
                  <th>Operación</th>
                  <th>Fecha</th>
                  <th className="text-right">Acción</th>
                </tr>
              </thead>
              <tbody>
                {pendientes.map((p) => (
                  <tr key={p.id}>
                    <td>{p.nombreRed}</td>
                    <td>{p.metodo.replace('Manual', '')}</td>
                    <td>S/ {p.monto.toFixed(2)} ({p.meses}m)</td>
                    <td className="font-mono text-[10px]">{p.referenciaOperacion}</td>
                    <td className="text-[10px]">{new Date(p.fechaRegistro).toLocaleString('es-PE')}</td>
                    <td className="text-right">
                      <button type="button" className="cred-btn-ghost text-[10px] text-emerald-700" onClick={() => aprobarPago(p)}>
                        Aprobar
                      </button>
                      <button type="button" className="cred-btn-ghost text-[10px] text-red-700" onClick={() => rechazarPago(p)}>
                        Rechazar
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      <div className="cred-panel cred-panel-pad space-y-2">
        <div className="flex flex-wrap gap-2">
          <input
            type="search"
            className="min-w-[180px] flex-1 rounded border border-slate-200 px-2 py-1 text-[11px]"
            placeholder="Buscar red o región…"
            value={q}
            onChange={(e) => setQ(e.target.value)}
          />
          <button type="button" className="cred-btn-ghost" disabled={loading} onClick={cargar}>
            Actualizar
          </button>
        </div>

        <div className={`cred-scroll rounded border border-slate-100 ${loading ? 'opacity-60' : ''}`} style={{ maxHeight: 'min(55vh, 480px)' }}>
          <table className="cred-table cred-table-wrap min-w-[720px]">
            <thead>
              <tr>
                <th>Red</th>
                <th>Plan</th>
                <th>Estado</th>
                <th>Vigencia</th>
                <th>Uso</th>
                <th>S/ mes</th>
                <th className="text-right">Acciones</th>
              </tr>
            </thead>
            <tbody>
              {items.map((r) => (
                <tr key={r.idRed}>
                  <td>
                    <span className="block text-[11px] font-medium">{r.nombreRed}</span>
                    <span className="text-[10px] text-slate-400">{r.region}</span>
                  </td>
                  <td>{r.esGratis ? 'Gratis' : r.plan}</td>
                  <td>
                    <EstadoChip estado={r.estado} dias={r.diasRestantes} />
                  </td>
                  <td className="text-[10px]">
                    {r.fechaFin ? (
                      <>
                        hasta {new Date(r.fechaFin).toLocaleDateString('es-PE')}
                        {r.diasRestantes != null && (
                          <span className="block text-slate-400">{r.diasRestantes} d</span>
                        )}
                      </>
                    ) : '—'}
                  </td>
                  <td className="text-[10px] text-slate-600">
                    {r.usuarios} usr · {r.ipress} IPRESS · {r.pacientes.toLocaleString('es-PE')} pac.
                  </td>
                  <td>{r.esGratis ? '—' : r.montoMensual.toFixed(0)}</td>
                  <td className="text-right">
                    <div className="flex flex-wrap justify-end gap-1">
                      <button type="button" className="cred-btn-ghost text-[10px]" onClick={() => abrirEditar(r)}>
                        Editar
                      </button>
                      <button type="button" className="cred-btn-ghost text-[10px]" onClick={() => extender(r.idRed, 1)}>
                        +1 mes
                      </button>
                      <button
                        type="button"
                        className={r.estado === 'Suspendido' ? 'cred-btn-ghost text-emerald-700 text-[10px]' : 'cred-btn-ghost text-red-700 text-[10px]'}
                        onClick={() => suspender(r)}
                      >
                        {r.estado === 'Suspendido' ? 'Activar' : 'Suspender'}
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {editId != null && form && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4">
          <div className="w-full max-w-md rounded-lg bg-white p-4 shadow-lg space-y-3">
            <p className="text-sm font-semibold">Editar licencia</p>
            <label className="block text-[10px] text-slate-500">
              Plan
              <select className="field-input mt-0.5" value={form.plan} onChange={(e) => setForm({ ...form, plan: e.target.value })}>
                {PLANES.map((p) => (
                  <option key={p} value={p}>{p}</option>
                ))}
              </select>
            </label>
            <label className="block text-[10px] text-slate-500">
              Estado
              <select className="field-input mt-0.5" value={form.estado} onChange={(e) => setForm({ ...form, estado: e.target.value })}>
                {ESTADOS.map((p) => (
                  <option key={p} value={p}>{p}</option>
                ))}
              </select>
            </label>
            <label className="flex items-center gap-2 text-[11px]">
              <input type="checkbox" checked={form.esGratis} onChange={(e) => setForm({ ...form, esGratis: e.target.checked })} />
              Licencia gratuita (cortesía UGKUM)
            </label>
            <div className="grid grid-cols-2 gap-2">
              <label className="text-[10px] text-slate-500">
                Desde
                <input type="date" className="field-input mt-0.5" value={form.fechaInicio ?? ''} onChange={(e) => setForm({ ...form, fechaInicio: e.target.value || null })} />
              </label>
              <label className="text-[10px] text-slate-500">
                Hasta
                <input type="date" className="field-input mt-0.5" value={form.fechaFin ?? ''} onChange={(e) => setForm({ ...form, fechaFin: e.target.value || null })} />
              </label>
            </div>
            <label className="block text-[10px] text-slate-500">
              Monto mensual (S/)
              <input type="number" min={0} step={1} className="field-input mt-0.5" value={form.montoMensual} onChange={(e) => setForm({ ...form, montoMensual: Number(e.target.value) })} />
            </label>
            <label className="block text-[10px] text-slate-500">
              Notas
              <textarea className="field-input mt-0.5 min-h-[60px]" value={form.notas ?? ''} onChange={(e) => setForm({ ...form, notas: e.target.value })} />
            </label>
            <div className="flex gap-2 pt-1">
              <button type="button" className="cred-btn-primary flex-1" onClick={guardar}>Guardar</button>
              <button type="button" className="cred-btn-ghost" onClick={() => setEditId(null)}>Cancelar</button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

function EstadoChip({ estado, dias }: { estado: string; dias?: number | null }) {
  const cls =
    estado === 'Suspendido' ? 'cred-chip-muted' :
    estado === 'Vencido' ? 'bg-red-50 text-red-800' :
    estado === 'Prueba' ? 'bg-amber-50 text-amber-900' :
    'cred-chip-ok';
  return (
    <span className={`inline-block rounded px-1.5 py-0.5 text-[10px] ${cls}`}>
      {estado}
      {dias != null && dias <= 14 && dias >= 0 && ` (${dias}d)`}
    </span>
  );
}
