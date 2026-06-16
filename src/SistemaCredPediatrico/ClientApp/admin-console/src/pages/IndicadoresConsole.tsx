import { useCallback, useEffect, useMemo, useState } from 'react';
import { indicadoresApi } from '../api/indicadoresClient';
import { ChartBar, ChartDonut } from '../components/DashboardCharts';
import { MetricStrip } from '../components/MetricStrip';
import { Toast } from '../components/Toast';
import type { HisIndicadoresDashboard } from '../types';

export function IndicadoresConsole() {
  const [data, setData] = useState<HisIndicadoresDashboard | null>(null);
  const [loading, setLoading] = useState(true);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);

  const cargar = useCallback(async () => {
    setLoading(true);
    try {
      setData(await indicadoresApi.obtener());
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error al cargar indicadores' });
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    cargar();
  }, [cargar]);

  const chartCpms = useMemo(
    () =>
      (data?.codigosFrecuentes ?? []).map((c) => ({
        label: c.codigoItem,
        valor: c.cantidad
      })),
    [data?.codigosFrecuentes]
  );

  const chartAvance = useMemo(() => {
    if (!data) return [];
    const pendientes = data.controlesPendientes;
    const realizados = data.controlesRealizados;
    if (realizados === 0 && pendientes === 0) return [];
    return [
      { label: 'Realizados', valor: realizados },
      { label: 'Pendientes', valor: pendientes }
    ];
  }, [data]);

  const fmtFecha = (iso?: string) => {
    if (!iso) return '—';
    try {
      return new Date(iso).toLocaleString('es-PE', {
        day: '2-digit',
        month: '2-digit',
        year: 'numeric',
        hour: '2-digit',
        minute: '2-digit'
      });
    } catch {
      return iso;
    }
  };

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <div className="flex flex-wrap items-end justify-between gap-2">
          <div>
            <p className="text-xs font-semibold text-slate-800">{data?.titulo ?? 'Indicadores HIS'}</p>
            <p className="text-[11px] text-slate-500">{data?.subtitulo ?? (loading ? 'Cargando…' : '')}</p>
          </div>
          <div className="flex flex-wrap items-center gap-1.5">
            {data?.acciones?.map((a) => (
              <a
                key={a.url}
                href={a.url}
                className={a.tono === 'primary' ? 'cred-btn-primary' : 'cred-btn-ghost'}
              >
                {a.label}
              </a>
            ))}
            <button type="button" className="cred-btn-ghost" disabled={loading} onClick={cargar}>
              {loading ? '…' : 'Actualizar'}
            </button>
          </div>
        </div>
      </div>

      {data && (
        <MetricStrip
          items={[
            { label: 'Niños importados', value: data.pacientesImportados.toLocaleString('es-PE') },
            { label: 'Ctrl. realizados', value: data.controlesRealizados.toLocaleString('es-PE') },
            { label: 'Ctrl. pendientes', value: data.controlesPendientes.toLocaleString('es-PE') },
            { label: 'Ctrl. vencidos', value: data.controlesVencidos.toLocaleString('es-PE') },
            { label: 'Hemoglobinas', value: data.hemoglobinasRegistradas.toLocaleString('es-PE') },
            {
              label: 'IPRESS mapeadas',
              value: `${data.establecimientosMapeados}/${data.establecimientosMapeados + data.establecimientosSinMapear}`
            }
          ]}
        />
      )}

      <div className="grid grid-cols-1 gap-2 xl:grid-cols-12">
        <div className="xl:col-span-7 space-y-2">
          <div className="cred-panel cred-panel-pad">
            <p className="cred-section-title mb-1.5">Niños importados recientes</p>
            <div className="cred-scroll rounded border border-slate-100" style={{ maxHeight: 'min(48vh, 420px)' }}>
              <table className="cred-table cred-table-wrap min-w-[520px]">
                <thead>
                  <tr>
                    <th className="w-[34%]">Paciente</th>
                    <th className="w-[28%]">IPRESS</th>
                    <th className="text-right">Edad</th>
                    <th className="text-right">Realiz.</th>
                    <th className="text-right">Pend.</th>
                    <th />
                  </tr>
                </thead>
                <tbody>
                  {loading && (
                    <tr>
                      <td colSpan={6} className="py-8 text-center text-[11px] text-slate-400">
                        Cargando pacientes…
                      </td>
                    </tr>
                  )}
                  {!loading && (data?.pacientesRecientes.length ?? 0) === 0 && (
                    <tr>
                      <td colSpan={6} className="py-8 text-center text-[11px] text-slate-400">
                        Sin pacientes importados aún
                      </td>
                    </tr>
                  )}
                  {data?.pacientesRecientes.map((p) => (
                    <tr key={p.idPaciente}>
                      <td>
                        <p className="truncate font-medium text-slate-800">{p.nombreCompleto}</p>
                        <p className="truncate text-[10px] text-slate-400">{p.dni || '—'}</p>
                      </td>
                      <td className="text-[11px] text-slate-600">{p.ipress}</td>
                      <td className="text-right tabular-nums text-slate-600">{p.edadMeses} m</td>
                      <td className="text-right">
                        <span className="cred-chip-ok tabular-nums">{p.controlesRealizados}</span>
                      </td>
                      <td className="text-right">
                        {p.controlesPendientes > 0 ? (
                          <span className="cred-chip-warn tabular-nums">{p.controlesPendientes}</span>
                        ) : (
                          <span className="text-slate-300">—</span>
                        )}
                      </td>
                      <td className="text-right">
                        <a
                          href={`/ControlIntegrado/Ficha?idPaciente=${p.idPaciente}`}
                          className="cred-btn-ghost px-1.5 py-0.5"
                          title="Abrir ficha"
                        >
                          →
                        </a>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </div>

        <div className="xl:col-span-5 space-y-2">
          {chartCpms.length > 0 && (
            <div className="cred-panel cred-panel-pad">
              <p className="cred-section-title mb-1">Códigos CPMS frecuentes</p>
              <ChartBar data={chartCpms} horizontal />
              <ul className="mt-2 space-y-1 border-t border-slate-100 pt-2">
                {data?.codigosFrecuentes.map((c) => (
                  <li key={c.codigoItem} className="flex items-start justify-between gap-2 text-[11px]">
                    <div className="min-w-0">
                      <code className="rounded bg-slate-100 px-1 py-0.5 text-[10px] text-slate-700">{c.codigoItem}</code>
                      <p className="mt-0.5 truncate text-[10px] text-slate-500">{c.descripcion || '—'}</p>
                    </div>
                    <span className="cred-chip-muted shrink-0 tabular-nums">{c.cantidad}</span>
                  </li>
                ))}
              </ul>
            </div>
          )}

          {chartAvance.length > 0 && (
            <div className="cred-panel cred-panel-pad">
              <p className="cred-section-title mb-1">Avance de controles</p>
              <ChartDonut data={chartAvance} />
            </div>
          )}

          {data?.ultimaImportacion && (
            <div className="cred-panel cred-panel-pad border-emerald-200/80 bg-emerald-50/40">
              <p className="cred-section-title mb-1.5 text-emerald-800">Última importación</p>
              <p className="text-[11px] font-medium text-slate-800">
                #{data.ultimaImportacion.idImportacion}{' '}
                <span className="cred-chip-ok ml-1">{data.ultimaImportacion.estado}</span>
              </p>
              <p className="mt-1 text-[10px] text-slate-500">{fmtFecha(data.ultimaImportacion.fechaInicio)}</p>
              <p className="mt-1 text-[11px] text-slate-600">
                {data.ultimaImportacion.pacientesProcesados.toLocaleString('es-PE')} pac. ·{' '}
                {data.ultimaImportacion.controlesProcesados.toLocaleString('es-PE')} controles
              </p>
            </div>
          )}

          <div className="cred-panel cred-panel-pad">
            <p className="cred-section-title mb-2">Catálogos e IPRESS</p>
            <div className="grid grid-cols-2 gap-1.5">
              <InfoTile label="UPS cargados" value={data?.catalogoUpsCargado ?? 0} />
              <InfoTile label="CPMS cargados" value={data?.catalogoCpmsCargado ?? 0} />
              <InfoTile label="IPRESS mapeadas" value={data?.establecimientosMapeados ?? 0} />
              <InfoTile
                label="Sin mapear"
                value={data?.establecimientosSinMapear ?? 0}
                warn={(data?.establecimientosSinMapear ?? 0) > 0}
              />
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

function InfoTile({ label, value, warn }: { label: string; value: number; warn?: boolean }) {
  return (
    <div className={`rounded border px-2 py-1.5 ${warn ? 'border-amber-200 bg-amber-50/60' : 'border-slate-100 bg-slate-50/80'}`}>
      <p className={`text-sm font-semibold tabular-nums ${warn ? 'text-amber-800' : 'text-slate-800'}`}>
        {value.toLocaleString('es-PE')}
      </p>
      <p className="text-[10px] uppercase tracking-wide text-slate-400">{label}</p>
    </div>
  );
}
