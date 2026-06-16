import { useCallback, useEffect, useState } from 'react';
import { dashboardApi } from '../api/dashboardClient';
import { ChartBar, ChartDonut, ChartLine } from '../components/DashboardCharts';
import { MetricStrip } from '../components/MetricStrip';
import { TabBar } from '../components/TabBar';
import { Toast } from '../components/Toast';
import type { CredDashboard, DashboardAlerta } from '../types';

const TABS_ALERTAS = [
  { id: 'vencidos', label: 'Vencidos' },
  { id: 'proximos', label: 'Próximos' },
  { id: 'anemia', label: 'Anemia' }
] as const;

type TabAlerta = (typeof TABS_ALERTAS)[number]['id'];

export function DashboardConsole() {
  const [data, setData] = useState<CredDashboard | null>(null);
  const [loading, setLoading] = useState(true);
  const [tabAlerta, setTabAlerta] = useState<TabAlerta>('vencidos');
  const [filtroMicro, setFiltroMicro] = useState<number | undefined>();
  const [filtroIpress, setFiltroIpress] = useState<number | undefined>();
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);

  const cargar = useCallback(async () => {
    setLoading(true);
    try {
      const r = await dashboardApi.obtener(filtroMicro, filtroIpress);
      if ('redirect' in (r as { redirect?: string })) {
        window.location.href = (r as { redirect: string }).redirect;
        return;
      }
      setData(r);
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error al cargar panel' });
    } finally {
      setLoading(false);
    }
  }, [filtroMicro, filtroIpress]);

  useEffect(() => {
    cargar();
  }, [cargar]);

  const alertas = alertasTab(data, tabAlerta);
  const tabsConConteo = TABS_ALERTAS.map((t) => ({
    id: t.id,
    label: `${t.label} (${conteoAlertas(data, t.id)})`
  }));
  const esIpress = data?.rol === 'Enfermero' || data?.rol === 'Tecnico';

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <div className="flex flex-wrap items-end justify-between gap-2">
          <div>
            <p className="text-xs font-semibold text-slate-800">{data?.titulo ?? 'Panel CRED'}</p>
            <p className="text-[11px] text-slate-500">{data?.subtitulo ?? (loading ? 'Cargando…' : '')}</p>
          </div>
          <div className="flex flex-wrap items-center gap-1.5">
            {data?.filtros && (
              <>
                {data.filtros.microredes.length > 0 && (
                  <select
                    className="rounded border border-slate-200 px-2 py-1 text-[11px]"
                    value={filtroMicro ?? ''}
                    onChange={(e) => {
                      const v = e.target.value ? Number(e.target.value) : undefined;
                      setFiltroMicro(v);
                      setFiltroIpress(undefined);
                    }}
                  >
                    <option value="">Todas microredes</option>
                    {data.filtros.microredes.map((m) => (
                      <option key={m.id} value={m.id}>
                        {m.nombre}
                      </option>
                    ))}
                  </select>
                )}
                {data.filtros.ipress.length > 0 && (
                  <select
                    className="rounded border border-slate-200 px-2 py-1 text-[11px]"
                    value={filtroIpress ?? ''}
                    onChange={(e) => setFiltroIpress(e.target.value ? Number(e.target.value) : undefined)}
                  >
                    <option value="">Todas IPRESS</option>
                    {data.filtros.ipress.map((i) => (
                      <option key={i.id} value={i.id}>
                        {i.nombre}
                      </option>
                    ))}
                  </select>
                )}
              </>
            )}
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
          items={data.metricas.map((m) => ({
            label: m.label,
            value: m.valor.toLocaleString('es-PE')
          }))}
        />
      )}

      <div className="grid grid-cols-1 gap-2 xl:grid-cols-12">
        <div className="xl:col-span-7 space-y-2">
          {data && data.tabla.length > 0 && (
            <div className="cred-panel cred-panel-pad">
              <p className="cred-section-title mb-1.5">
                {esIpress ? 'Pacientes por grupo de edad' : 'Establecimientos'}
              </p>
              <div className="cred-scroll rounded border border-slate-100" style={{ maxHeight: esIpress ? '220px' : 'min(42vh, 360px)' }}>
                <table className="cred-table cred-table-wrap min-w-[480px]">
                  <thead>
                    <tr>
                      <th>{esIpress ? 'Grupo' : 'Establecimiento'}</th>
                      <th className="text-right">Pac.</th>
                      {!esIpress && (
                        <>
                          <th className="text-right">Ctrl.</th>
                          <th className="text-right">Alertas</th>
                        </>
                      )}
                    </tr>
                  </thead>
                  <tbody>
                    {data.tabla.map((f, i) => (
                      <tr key={`${f.nombre}-${i}`} className={f.esGrupo ? 'bg-slate-50/80' : ''}>
                        <td className={f.nivel > 0 ? 'pl-5' : 'font-medium'}>
                          {f.esGrupo && <span className="mr-1 text-slate-400">▸</span>}
                          {f.nombre}
                        </td>
                        <td className="text-right tabular-nums">{f.pacientes}</td>
                        {!esIpress && (
                          <>
                            <td className="text-right tabular-nums">{f.controlesMes}</td>
                            <td className="text-right">
                              {f.alertas > 0 ? (
                                <span className="cred-chip-warn tabular-nums">{f.alertas}</span>
                              ) : (
                                <span className="text-slate-300">—</span>
                              )}
                            </td>
                          </>
                        )}
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}

          {data && data.tendenciaMensual.length > 0 && (
            <div className="cred-panel cred-panel-pad">
              <p className="cred-section-title mb-1">Tendencia mensual</p>
              <ChartLine data={data.tendenciaMensual} />
            </div>
          )}

          {!data?.tendenciaMensual.length && (data?.porRed.length ?? 0) > 0 && (
            <div className="cred-panel cred-panel-pad">
              <p className="cred-section-title mb-1">Controles por red</p>
              <ChartBar data={data!.porRed} />
            </div>
          )}

          {(data?.controlesRecientes?.length ?? 0) > 0 && (
            <div className="cred-panel cred-panel-pad">
              <div className="mb-1.5 flex items-center justify-between gap-2">
                <p className="cred-section-title">Controles del mes</p>
                <a href="/Paciente" className="text-[10px] font-medium text-minsa-green hover:underline">
                  Ver registro →
                </a>
              </div>
              <div className="cred-scroll rounded border border-slate-100" style={{ maxHeight: 'min(36vh, 300px)' }}>
                <table className="cred-table cred-table-wrap min-w-[480px] text-[11px]">
                  <thead>
                    <tr>
                      <th>Fecha</th>
                      <th>Niño</th>
                      <th>Control</th>
                      <th></th>
                    </tr>
                  </thead>
                  <tbody>
                    {data.controlesRecientes!.map((c) => (
                      <tr key={`${c.idPaciente}-${c.fecha}-${c.numeroControl}`}>
                        <td className="whitespace-nowrap tabular-nums">{c.fecha}</td>
                        <td>
                          <span className="block font-medium leading-tight">{c.nombre}</span>
                          <span className="text-[10px] text-slate-400">{c.dni || '—'}</span>
                        </td>
                        <td className="whitespace-nowrap text-slate-600">
                          {c.grupo} · Ctrl. {c.numeroControl}
                        </td>
                        <td className="text-right">
                          <a
                            href={`/ControlIntegrado/Ficha?idPaciente=${c.idPaciente}`}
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
          )}
        </div>

        <div className="xl:col-span-5 space-y-2">
          {(data?.distribucionEdad.length || data?.distribucionSexo.length || data?.tendenciaSemanal.length) ? (
            <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
              {data.distribucionEdad.length > 0 && (
                <div className="cred-panel cred-panel-pad sm:col-span-2">
                  <p className="cred-section-title mb-1">Grupo de edad</p>
                  <ChartDonut data={data.distribucionEdad} />
                </div>
              )}
              {data.distribucionSexo.length > 0 && (
                <div className="cred-panel cred-panel-pad">
                  <p className="cred-section-title mb-1">Sexo</p>
                  <ChartBar data={data.distribucionSexo} horizontal />
                </div>
              )}
              {data.tendenciaSemanal.length > 0 && (
                <div className="cred-panel cred-panel-pad">
                  <p className="cred-section-title mb-1">Semanal</p>
                  <ChartLine data={data.tendenciaSemanal} />
                </div>
              )}
            </div>
          ) : null}

          <div className="cred-panel cred-panel-pad">
            <TabBar tabs={tabsConConteo} active={tabAlerta} onChange={(id) => setTabAlerta(id as TabAlerta)} />
            <div className="cred-scroll mt-2 space-y-1" style={{ maxHeight: 'min(38vh, 320px)' }}>
              {loading && <p className="py-6 text-center text-[11px] text-slate-400">Cargando alertas…</p>}
              {!loading && alertas.length === 0 && (
                <p className="py-6 text-center text-[11px] text-slate-400">Sin alertas en este filtro</p>
              )}
              {alertas.map((a) => (
                <AlertaRow key={`${a.idPaciente}-${a.detalle}`} alerta={a} />
              ))}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

function AlertaRow({ alerta }: { alerta: DashboardAlerta }) {
  const badge =
    alerta.badge === 'danger' ? 'cred-chip bg-red-50 text-red-700' :
    alerta.badge === 'warn' ? 'cred-chip-warn' : 'cred-chip-muted';

  return (
    <div className="flex items-start gap-2 rounded border border-slate-100 px-2 py-1.5 hover:bg-slate-50/80">
      <span className={`${badge} shrink-0 tabular-nums`}>
        {alerta.dias != null ? (alerta.dias === 0 ? 'HOY' : `${alerta.dias}d`) : '!'}
      </span>
      <div className="min-w-0 flex-1">
        <p className="truncate text-[11px] font-medium text-slate-800">{alerta.nombre}</p>
        <p className="truncate text-[10px] text-slate-500">{alerta.dni} · {alerta.detalle}</p>
      </div>
      <a
        href={`/ControlIntegrado/Ficha?idPaciente=${alerta.idPaciente}`}
        className="cred-btn-ghost shrink-0 px-1.5 py-0.5"
        title="Abrir ficha"
      >
        →
      </a>
    </div>
  );
}

function alertasTab(data: CredDashboard | null, tab: TabAlerta): DashboardAlerta[] {
  if (!data) return [];
  if (tab === 'vencidos') return data.vencidos;
  if (tab === 'anemia') return data.anemia;
  return data.proximos;
}

function conteoAlertas(data: CredDashboard | null, tab: TabAlerta): number {
  return alertasTab(data, tab).length;
}
