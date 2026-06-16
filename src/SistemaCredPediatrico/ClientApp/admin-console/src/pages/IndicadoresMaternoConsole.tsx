import { useCallback, useEffect, useMemo, useState } from 'react';
import { indicadoresMaternoApi, type MaternoAgrupar } from '../api/indicadoresMaternoClient';
import { ChartComboPct, ChartDonut, type ComboPctPunto } from '../components/DashboardCharts';
import { MetricStrip } from '../components/MetricStrip';
import { Toast } from '../components/Toast';
import { WhatsAppShareMenu } from '../components/WhatsAppShareMenu';
import type { IndicadoresMaternoDashboard, IndicadoresMaternoFila } from '../types';
import { alcanceLabel, periodoMaternoLabel, reporteIndicadoresMaterno } from '../utils/reporteBuilders';

const MESES = [
  'Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio',
  'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'
];

const AGRUPAR_OPTS: { id: MaternoAgrupar; label: string }[] = [
  { id: 'mes', label: 'Por mes' },
  { id: 'ipress', label: 'Por IPRESS' },
  { id: 'microred', label: 'Por microred' }
];

type IndicadorKey =
  | 'controladas'
  | 'suplementadas'
  | 'itrimestre'
  | 'adolescentes'
  | 'parto';

const INDICADORES: { id: IndicadorKey; titulo: string; pct: (f: IndicadoresMaternoFila) => number; logro: (f: IndicadoresMaternoFila) => number }[] = [
  { id: 'adolescentes', titulo: '% Adolescentes', pct: (f) => f.pctAdolescentes, logro: (f) => f.adolescente },
  { id: 'suplementadas', titulo: '% Gestantes suplementadas', pct: (f) => f.pctSuplementadas, logro: (f) => f.gestanteSuplementada },
  { id: 'controladas', titulo: '% Gestantes controladas', pct: (f) => f.pctControladas, logro: (f) => f.gestanteControlada },
  { id: 'parto', titulo: '% Parto institucional', pct: (f) => f.pctPartoInst, logro: (f) => f.partoInstitucional },
  { id: 'itrimestre', titulo: '% Gestantes I trimestre', pct: (f) => f.pctITrimestre, logro: (f) => f.gestanteITrimestre }
];

function filasACombo(filas: IndicadoresMaternoFila[], logro: (f: IndicadoresMaternoFila) => number, pct: (f: IndicadoresMaternoFila) => number): ComboPctPunto[] {
  return filas.map((f) => ({
    label: f.etiqueta,
    meta: f.gestanteCaptada,
    logro: logro(f),
    pct: pct(f)
  }));
}

function resumenDonut(resumen: IndicadoresMaternoDashboard['resumen'], logro: number, pct: number, labelLogro: string) {
  const resto = Math.max(0, resumen.gestanteCaptada - logro);
  if (resumen.gestanteCaptada === 0) return [];
  return [
    { label: labelLogro, valor: logro },
    { label: 'Otras', valor: resto }
  ];
}

export function IndicadoresMaternoConsole() {
  const hoy = new Date();
  const [anio, setAnio] = useState(hoy.getFullYear());
  const [mes, setMes] = useState<number | undefined>();
  const [filtroMicro, setFiltroMicro] = useState<number | undefined>();
  const [filtroIpress, setFiltroIpress] = useState<number | undefined>();
  const [agrupar, setAgrupar] = useState<MaternoAgrupar>('mes');
  const [data, setData] = useState<IndicadoresMaternoDashboard | null>(null);
  const [loading, setLoading] = useState(true);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);

  const cargar = useCallback(async () => {
    setLoading(true);
    try {
      const r = await indicadoresMaternoApi.dashboard({
        anio,
        mes,
        filtroMicro,
        filtroIpress,
        agrupar
      });
      setData(r);
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error al cargar indicadores materno' });
    } finally {
      setLoading(false);
    }
  }, [anio, mes, filtroMicro, filtroIpress, agrupar]);

  useEffect(() => {
    cargar();
  }, [cargar]);

  const agrupaciones = data?.filtros.agrupacionesPermitidas ?? ['mes'];
  const muestraMicro = data?.filtros.mostrarMicrored;
  const muestraIpress = data?.filtros.mostrarIpress;

  const anios = useMemo(() => {
    const y = hoy.getFullYear();
    return [y, y - 1, y - 2];
  }, [hoy]);

  const onMicroChange = (v: string) => {
    const id = v ? Number(v) : undefined;
    setFiltroMicro(id);
    setFiltroIpress(undefined);
  };

  const alcance = useMemo(
    () =>
      alcanceLabel({
        microredes: data?.filtros.microredes,
        ipress: data?.filtros.ipress,
        filtroMicro,
        filtroIpress
      }),
    [data, filtroMicro, filtroIpress]
  );

  const periodo = useMemo(() => periodoMaternoLabel(anio, mes), [anio, mes]);

  const opcionesWhatsApp = useMemo(() => {
    if (!data) return [];
    const base = {
      alcance,
      periodo,
      agrupar: data.agrupar,
      data
    };
    const sinDatos = data.resumen.gestanteCaptada === 0;
    return [
      {
        id: 'resumen',
        label: 'Resumen general',
        disabled: sinDatos,
        getReport: () => reporteIndicadoresMaterno(base)
      },
      ...INDICADORES.map((ind) => ({
        id: ind.id,
        label: ind.titulo,
        disabled: sinDatos || data.filas.length === 0,
        getReport: () =>
          reporteIndicadoresMaterno({
            ...base,
            tituloExtra: ind.titulo,
            pctFila: ind.pct
          })
      }))
    ];
  }, [data, alcance, periodo]);

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <div className="flex flex-wrap items-end justify-between gap-2">
          <div>
            <p className="text-xs font-semibold text-slate-800">{data?.titulo ?? 'Indicadores Materno'}</p>
            <p className="text-[11px] text-slate-500">{data?.subtitulo ?? (loading ? 'Cargando…' : '')}</p>
          </div>
          <div className="flex flex-wrap items-center gap-1.5">
            <WhatsAppShareMenu options={opcionesWhatsApp} disabled={loading || !data} />
            <button type="button" className="cred-btn-ghost" disabled={loading} onClick={cargar}>
              {loading ? '…' : 'Actualizar'}
            </button>
          </div>
        </div>

        <div className="mt-2 flex flex-wrap items-end gap-2">
          <label className="cred-field-compact">
            <span>Año</span>
            <select className="cred-select" value={anio} onChange={(e) => setAnio(Number(e.target.value))}>
              {anios.map((y) => (
                <option key={y} value={y}>{y}</option>
              ))}
            </select>
          </label>
          <label className="cred-field-compact">
            <span>Mes</span>
            <select
              className="cred-select"
              value={mes ?? ''}
              onChange={(e) => setMes(e.target.value ? Number(e.target.value) : undefined)}
            >
              <option value="">Todas</option>
              {MESES.map((m, i) => (
                <option key={m} value={i + 1}>{m}</option>
              ))}
            </select>
          </label>
          {muestraMicro && (
            <label className="cred-field-compact">
              <span>Microred</span>
              <select className="cred-select" value={filtroMicro ?? ''} onChange={(e) => onMicroChange(e.target.value)}>
                <option value="">Todas</option>
                {(data?.filtros.microredes ?? []).map((m) => (
                  <option key={m.id} value={m.id}>{m.nombre}</option>
                ))}
              </select>
            </label>
          )}
          {muestraIpress && (
            <label className="cred-field-compact">
              <span>IPRESS</span>
              <select
                className="cred-select"
                value={filtroIpress ?? ''}
                onChange={(e) => {
                  const id = e.target.value ? Number(e.target.value) : undefined;
                  setFiltroIpress(id);
                  if (id) setAgrupar('mes');
                }}
              >
                <option value="">Todas</option>
                {(data?.filtros.ipress ?? []).map((i) => (
                  <option key={i.id} value={i.id}>{i.nombre}</option>
                ))}
              </select>
            </label>
          )}
          {agrupaciones.length > 1 && (
            <label className="cred-field-compact">
              <span>Ver por</span>
              <select
                className="cred-select"
                value={agrupar}
                onChange={(e) => setAgrupar(e.target.value as MaternoAgrupar)}
                disabled={!!filtroIpress}
              >
                {AGRUPAR_OPTS.filter((o) => agrupaciones.includes(o.id)).map((o) => (
                  <option key={o.id} value={o.id}>{o.label}</option>
                ))}
              </select>
            </label>
          )}
        </div>
        <p className="mt-1 px-0.5 text-[10px] text-slate-400">
          IPRESS: tendencia por mes · Microred: compare IPRESS o elija una para ver mes a mes · Red: agrupe por microred.
          Datos desde trama HIS importada.
        </p>
      </div>

      {data && (
        <>
          <MetricStrip
            items={[
              { label: 'Gestantes captadas', value: data.resumen.gestanteCaptada.toLocaleString('es-PE') },
              { label: '% Controladas', value: `${data.resumen.pctControladas}%` },
              { label: '% Suplementadas', value: `${data.resumen.pctSuplementadas}%` },
              { label: '% I trimestre', value: `${data.resumen.pctITrimestre}%` },
              { label: '% Adolescentes', value: `${data.resumen.pctAdolescentes}%` },
              { label: '% Parto inst.', value: `${data.resumen.pctPartoInst}%` }
            ]}
          />

          <div className="grid grid-cols-2 gap-2 md:grid-cols-3 xl:grid-cols-5">
            <div className="cred-panel cred-panel-pad text-center">
              <p className="text-[10px] font-medium text-slate-500">Adolescentes</p>
              <p className="text-lg font-bold text-violet-800">{data.resumen.pctAdolescentes}%</p>
              <ChartDonut
                data={resumenDonut(data.resumen, data.resumen.adolescente, data.resumen.pctAdolescentes, 'Adol.')}
                showLabels
                sliceLabels
              />
            </div>
            <div className="cred-panel cred-panel-pad text-center">
              <p className="text-[10px] font-medium text-slate-500">Suplementadas</p>
              <p className="text-lg font-bold text-violet-800">{data.resumen.pctSuplementadas}%</p>
              <ChartDonut
                data={resumenDonut(data.resumen, data.resumen.gestanteSuplementada, data.resumen.pctSuplementadas, 'Supl.')}
                showLabels
                sliceLabels
              />
            </div>
            <div className="cred-panel cred-panel-pad text-center">
              <p className="text-[10px] font-medium text-slate-500">Controladas</p>
              <p className="text-lg font-bold text-violet-800">{data.resumen.pctControladas}%</p>
              <ChartDonut
                data={resumenDonut(data.resumen, data.resumen.gestanteControlada, data.resumen.pctControladas, 'Ctrl.')}
                showLabels
                sliceLabels
              />
            </div>
            <div className="cred-panel cred-panel-pad text-center">
              <p className="text-[10px] font-medium text-slate-500">Parto inst.</p>
              <p className="text-lg font-bold text-violet-800">{data.resumen.pctPartoInst}%</p>
              <ChartDonut
                data={resumenDonut(data.resumen, data.resumen.partoInstitucional, data.resumen.pctPartoInst, 'Parto')}
                showLabels
                sliceLabels
              />
            </div>
            <div className="cred-panel cred-panel-pad text-center col-span-2 md:col-span-1">
              <p className="text-[10px] font-medium text-slate-500">I trimestre</p>
              <p className="text-lg font-bold text-violet-800">{data.resumen.pctITrimestre}%</p>
              <ChartDonut
                data={resumenDonut(data.resumen, data.resumen.gestanteITrimestre, data.resumen.pctITrimestre, 'I trim.')}
                showLabels
                sliceLabels
              />
            </div>
          </div>

          <div className="space-y-2">
            {INDICADORES.map((ind) => (
              <div key={ind.id} className="cred-panel cred-panel-pad">
                <p className="cred-section-title mb-1">{ind.titulo}</p>
                <ChartComboPct
                  data={filasACombo(data.filas, ind.logro, ind.pct)}
                  height={data.filas.length > 10 ? 220 : 180}
                  showLabels
                />
              </div>
            ))}
          </div>

          {data.filas.length > 0 && (
            <div className="cred-panel cred-panel-pad">
              <p className="cred-section-title mb-1.5">Detalle numérico</p>
              <div className="cred-scroll rounded border border-slate-100" style={{ maxHeight: 'min(50vh, 420px)' }}>
                <table className="cred-table cred-table-wrap min-w-[720px]">
                  <thead>
                    <tr>
                      <th>{data.agrupar === 'mes' ? 'Mes' : data.agrupar === 'microred' ? 'Microred' : 'IPRESS'}</th>
                      <th className="text-right">Capt.</th>
                      <th className="text-right">Ctrl.</th>
                      <th className="text-right">Supl.</th>
                      <th className="text-right">I trim.</th>
                      <th className="text-right">Adol.</th>
                      <th className="text-right">Parto</th>
                      <th className="text-right">% Ctrl.</th>
                    </tr>
                  </thead>
                  <tbody>
                    {data.filas.map((f) => (
                      <tr key={f.clave}>
                        <td className="font-medium">{f.etiqueta}</td>
                        <td className="text-right">{f.gestanteCaptada}</td>
                        <td className="text-right">{f.gestanteControlada}</td>
                        <td className="text-right">{f.gestanteSuplementada}</td>
                        <td className="text-right">{f.gestanteITrimestre}</td>
                        <td className="text-right">{f.adolescente}</td>
                        <td className="text-right">{f.partoInstitucional}</td>
                        <td className="text-right font-semibold text-violet-800">{f.pctControladas}%</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}

          {data.filas.length === 0 && !loading && (
            <div className="cred-panel cred-panel-pad text-center text-[11px] text-slate-500">
              Sin datos para los filtros seleccionados. Verifique que la trama HIS esté importada y que existan atenciones gestantes (Z359x).
            </div>
          )}
        </>
      )}
    </div>
  );
}
