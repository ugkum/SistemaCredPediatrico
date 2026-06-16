import { useCallback, useEffect, useMemo, useState } from 'react';
import { produccionApi, type ProduccionGranularidad, type ProduccionTipo } from '../api/produccionClient';
import { ChartBar, ChartDonut, ChartLine } from '../components/DashboardCharts';
import { MetricStrip } from '../components/MetricStrip';
import { TabBar } from '../components/TabBar';
import { Toast } from '../components/Toast';
import { WhatsAppShareMenu } from '../components/WhatsAppShareMenu';
import type { ProduccionDashboard } from '../types';
import { alcanceLabel, reporteProduccion } from '../utils/reporteBuilders';

const TABS = [
  { id: 'personal' as const, label: 'Personal de salud' },
  { id: 'registrador' as const, label: 'Registrador' }
];

const MESES = [
  'Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio',
  'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'
];

export function ProduccionConsole() {
  const hoy = new Date();
  const [tab, setTab] = useState<ProduccionTipo>('personal');
  const [data, setData] = useState<ProduccionDashboard | null>(null);
  const [loading, setLoading] = useState(true);
  const [syncing, setSyncing] = useState(false);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);

  const [filtroAnio, setFiltroAnio] = useState(hoy.getFullYear());
  const [filtroMes, setFiltroMes] = useState(hoy.getMonth() + 1);
  const [filtroDia, setFiltroDia] = useState<number | undefined>();
  const [filtroMicro, setFiltroMicro] = useState<number | undefined>();
  const [filtroIpress, setFiltroIpress] = useState<number | undefined>();
  const [granularidad, setGranularidad] = useState<ProduccionGranularidad>('dia');

  const diasMes = useMemo(
    () => new Date(filtroAnio, filtroMes, 0).getDate(),
    [filtroAnio, filtroMes]
  );

  const cargar = useCallback(async () => {
    setLoading(true);
    try {
      const r = await produccionApi.dashboard({
        tipo: tab,
        filtroAnio,
        filtroMes,
        filtroDia,
        filtroMicro,
        filtroIpress,
        granularidad: tab === 'registrador' ? granularidad : granularidad === 'turno' ? 'dia' : granularidad
      });
      setData(r);
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error al cargar producción' });
    } finally {
      setLoading(false);
    }
  }, [tab, filtroAnio, filtroMes, filtroDia, filtroMicro, filtroIpress, granularidad]);

  useEffect(() => {
    cargar();
  }, [cargar]);

  const sincronizar = async () => {
    setSyncing(true);
    try {
      const r = await produccionApi.sincronizar();
      setToast({ type: 'ok', msg: r.mensaje });
      await cargar();
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error al sincronizar' });
    } finally {
      setSyncing(false);
    }
  };

  const serieChart = useMemo(
    () => data?.serieTemporal.map((s) => ({ label: s.label, valor: s.total })) ?? [],
    [data]
  );

  const actorLabel = tab === 'registrador' ? 'Registradores' : 'Profesionales';
  const atencionLabel = tab === 'registrador' ? 'Digitaciones' : 'Atenciones';
  const variacion =
    data && data.totalMesAnterior > 0
      ? Math.round(((data.totalAtenciones - data.totalMesAnterior) / data.totalMesAnterior) * 100)
      : null;

  const muestraMicrored = data?.vistaRol === 'red' || data?.vistaRol === 'informatica';
  const muestraIpress = data?.vistaRol !== 'ipress';

  const alcanceProduccion = useMemo(
    () =>
      alcanceLabel({
        microredes: data?.filtros.microredes,
        ipress: data?.filtros.ipress,
        filtroMicro,
        filtroIpress
      }),
    [data, filtroMicro, filtroIpress]
  );

  const opcionesWhatsApp = useMemo(() => {
    if (!data) return [];
    const periodo = data.periodoTexto;
    return [
      {
        id: 'resumen',
        label: 'Resumen de producción',
        disabled: data.totalAtenciones === 0,
        getReport: () =>
          reporteProduccion({
            tipo: tab,
            alcance: alcanceProduccion,
            periodo,
            data
          })
      }
    ];
  }, [data, tab, alcanceProduccion]);

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad space-y-2">
        <div className="flex flex-wrap items-start justify-between gap-2">
          <div>
            <p className="text-xs font-semibold text-slate-800">Producción HIS</p>
            <p className="text-[11px] text-slate-500">
              {data?.periodoTexto ?? '…'} · Id_Cita único · Id_Correlativo = 1
            </p>
          </div>
          <div className="flex flex-wrap items-center gap-1.5">
            <WhatsAppShareMenu options={opcionesWhatsApp} disabled={loading || !data} />
            <button
              type="button"
              className="cred-btn cred-btn-ghost text-[11px]"
              disabled={syncing}
              onClick={sincronizar}
            >
              <i className={`fas fa-sync-alt mr-1 ${syncing ? 'fa-spin' : ''}`} />
              Sincronizar
            </button>
          </div>
        </div>

        <TabBar tabs={TABS} active={tab} onChange={setTab} />

        <div className="flex flex-wrap items-end gap-2 rounded border border-slate-100 bg-slate-50/80 p-2">
          {data?.filtros.microredes.length ? (
            <label className="text-[10px] text-slate-500">
              Microred
              <select
                className="field-input mt-0.5 min-w-[140px]"
                value={filtroMicro ?? ''}
                onChange={(e) => {
                  setFiltroMicro(e.target.value ? Number(e.target.value) : undefined);
                  setFiltroIpress(undefined);
                }}
              >
                <option value="">Todas</option>
                {data.filtros.microredes.map((m) => (
                  <option key={m.id} value={m.id}>{m.nombre}</option>
                ))}
              </select>
            </label>
          ) : null}
          {data?.filtros.ipress.length ? (
            <label className="text-[10px] text-slate-500">
              IPRESS
              <select
                className="field-input mt-0.5 min-w-[160px]"
                value={filtroIpress ?? ''}
                onChange={(e) => setFiltroIpress(e.target.value ? Number(e.target.value) : undefined)}
              >
                <option value="">Todas</option>
                {data.filtros.ipress.map((i) => (
                  <option key={i.id} value={i.id}>{i.nombre}</option>
                ))}
              </select>
            </label>
          ) : null}
          <label className="text-[10px] text-slate-500">
            Año
            <select className="field-input mt-0.5" value={filtroAnio} onChange={(e) => setFiltroAnio(Number(e.target.value))}>
              {Array.from({ length: 6 }, (_, i) => hoy.getFullYear() - i).map((y) => (
                <option key={y} value={y}>{y}</option>
              ))}
            </select>
          </label>
          <label className="text-[10px] text-slate-500">
            Mes
            <select className="field-input mt-0.5" value={filtroMes} onChange={(e) => { setFiltroMes(Number(e.target.value)); setFiltroDia(undefined); }}>
              {MESES.map((nombre, i) => (
                <option key={nombre} value={i + 1}>{nombre}</option>
              ))}
            </select>
          </label>
          <label className="text-[10px] text-slate-500">
            Día
            <select className="field-input mt-0.5" value={filtroDia ?? ''} onChange={(e) => setFiltroDia(e.target.value ? Number(e.target.value) : undefined)}>
              <option value="">Todo el mes</option>
              {Array.from({ length: diasMes }, (_, i) => i + 1).map((d) => (
                <option key={d} value={d}>{d}</option>
              ))}
            </select>
          </label>
          <label className="text-[10px] text-slate-500">
            Agrupar
            <select
              className="field-input mt-0.5"
              value={granularidad}
              onChange={(e) => setGranularidad(e.target.value as ProduccionGranularidad)}
            >
              <option value="dia">Diario</option>
              <option value="semana">Semanal</option>
              <option value="mes">Mensual</option>
              {tab === 'registrador' && <option value="turno">Por turno</option>}
            </select>
          </label>
        </div>

        {loading && !data ? (
          <p className="py-8 text-center text-[11px] text-slate-400">Cargando producción…</p>
        ) : data ? (
          <>
            <MetricStrip
              items={[
                { label: atencionLabel, value: data.totalAtenciones.toLocaleString('es-PE') },
                { label: actorLabel, value: data.totalActores },
                { label: 'Pacientes', value: data.totalPacientes.toLocaleString('es-PE') },
                {
                  label: 'Mes anterior',
                  value: data.totalMesAnterior.toLocaleString('es-PE')
                },
                {
                  label: 'Variación',
                  value: variacion != null ? `${variacion > 0 ? '+' : ''}${variacion}%` : '—'
                }
              ]}
            />

            <div className="cred-split">
              <div className="cred-panel cred-panel-pad cred-split-col">
                <p className="cred-section-title">
                  {granularidad === 'turno' ? 'Digitaciones por turno (hora registro)' : 'Tendencia'}
                </p>
                {granularidad === 'turno' ? (
                  <ChartBar data={serieChart} />
                ) : (
                  <ChartLine data={serieChart} />
                )}
              </div>

              <div className="cred-panel cred-panel-pad cred-split-col space-y-2">
                <p className="cred-section-title">Por sexo del paciente</p>
                <ChartDonut data={data.porSexo.map((x) => ({ label: x.etiqueta, valor: x.total }))} />
              </div>
            </div>

            {tab === 'registrador' && data.porTurno.length > 0 && granularidad !== 'turno' && (
              <div className="cred-panel cred-panel-pad">
                <p className="cred-section-title">Turnos de digitación (Fecha_Registro)</p>
                <div className="mb-2 grid gap-1 sm:grid-cols-2 lg:grid-cols-5">
                  {data.turnosLeyenda.map((t) => (
                    <div key={t.clave} className="rounded border border-slate-100 bg-slate-50 px-2 py-1 text-[10px]">
                      <span className="font-medium text-slate-700">{t.etiqueta}</span>
                      <span className="block text-slate-400">{t.horario}</span>
                    </div>
                  ))}
                </div>
                <ChartBar data={data.porTurno.map((x) => ({ label: x.etiqueta, valor: x.total }))} horizontal />
              </div>
            )}

            <div className="cred-split">
              {muestraIpress && data.porIpress.length > 0 && (
                <div className="cred-panel cred-panel-pad cred-split-col">
                  <p className="cred-section-title">Por IPRESS (EESS)</p>
                  <ChartBar data={data.porIpress.slice(0, 10).map((x) => ({ label: x.etiqueta, valor: x.total }))} horizontal />
                </div>
              )}
              {muestraMicrored && data.porMicrored.length > 0 && (
                <div className="cred-panel cred-panel-pad cred-split-col">
                  <p className="cred-section-title">Por microred</p>
                  <ChartBar data={data.porMicrored.map((x) => ({ label: x.etiqueta, valor: x.total }))} horizontal />
                </div>
              )}
            </div>

            <div className="cred-panel cred-panel-pad">
              <p className="cred-section-title">
                Top {tab === 'registrador' ? 'registradores' : 'profesionales'}
              </p>
              <div className="cred-table-wrap overflow-x-auto">
                <table className="cred-table cred-table-dense w-full text-[11px]">
                  <thead>
                    <tr>
                      <th>{tab === 'registrador' ? 'Registrador' : 'Profesional'}</th>
                      <th>IPRESS</th>
                      <th className="text-center">{atencionLabel}</th>
                      <th className="text-center">Pacientes</th>
                      <th className="text-center">Prom.</th>
                    </tr>
                  </thead>
                  <tbody>
                    {!data.topActores.length ? (
                      <tr>
                        <td colSpan={5} className="py-6 text-center text-slate-400">
                          Sin datos en el periodo
                        </td>
                      </tr>
                    ) : (
                      data.topActores.map((r) => (
                        <tr key={`${r.actor}-${r.ipress}`}>
                          <td className="font-medium text-slate-800">{r.actor}</td>
                          <td className="text-slate-500">{r.ipress}</td>
                          <td className="text-center tabular-nums">{r.atenciones}</td>
                          <td className="text-center tabular-nums">{r.pacientes}</td>
                          <td className="text-center tabular-nums">
                            {r.pacientes > 0 ? (r.atenciones / r.pacientes).toFixed(1) : '—'}
                          </td>
                        </tr>
                      ))
                    )}
                  </tbody>
                </table>
              </div>
              <p className="mt-2 text-[10px] text-slate-400">
                {tab === 'registrador'
                  ? 'Registrador: conteo por Id_Cita (cabecera nominal). Turnos según Fecha_Registro HIS.'
                  : 'Personal: atenciones por Id_Cita con Id_Correlativo = 1 (fecha de atención).'}
              </p>
            </div>
          </>
        ) : null}
      </div>
    </div>
  );
}
