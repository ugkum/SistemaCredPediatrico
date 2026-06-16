import { useCallback, useEffect, useMemo, useState } from 'react';
import { indicadoresBucalApi } from '../api/indicadoresBucalClient';
import { ChartComboPct, type ComboPctPunto } from '../components/DashboardCharts';
import { BucalMetasPanel } from '../components/BucalMetasPanel';
import { Toast } from '../components/Toast';
import { WhatsAppShareMenu } from '../components/WhatsAppShareMenu';
import type { IndicadoresBucalDashboard, IndicadoresBucalGrafico } from '../types';
import { alcanceLabel, periodoMaternoLabel, reporteIndicadoresBucal } from '../utils/reporteBuilders';

const MESES = [
  'Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio',
  'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'
];

function graficoACombo(g: IndicadoresBucalGrafico): ComboPctPunto[] {
  return g.categorias.map((c) => ({
    label: c.etiqueta.length > 22 ? `${c.etiqueta.slice(0, 20)}…` : c.etiqueta,
    meta: c.primera,
    logro: c.segunda,
    pct: c.pct
  }));
}

function GraficoPanel({ g }: { g: IndicadoresBucalGrafico }) {
  const esMeta = g.modo === 'metaEjec';
  const data = graficoACombo(g);
  const sinDatos = data.every((d) => d.meta === 0 && d.logro === 0);

  return (
    <div className="rounded-lg border border-sky-700/40 bg-gradient-to-b from-[#0a2a4a] to-[#061e38] p-2.5 text-white shadow-md">
      <p className="mb-1.5 min-h-[2.5rem] text-[10px] font-semibold leading-tight text-sky-50">{g.titulo}</p>
      {sinDatos ? (
        <div className="flex h-[180px] items-center justify-center text-[11px] text-sky-300/70">Sin datos</div>
      ) : (
        <div className="[&_.recharts-cartesian-grid_line]:stroke-sky-900/50 [&_.recharts-text]:fill-sky-100">
          <ChartComboPct
            data={data}
            height={180}
            metaName={esMeta ? 'Meta' : '1RA'}
            logroName={esMeta ? 'Ejecutado' : '2DA'}
          />
        </div>
      )}
    </div>
  );
}

export function IndicadoresBucalConsole() {
  const hoy = new Date();
  const [anio, setAnio] = useState(hoy.getFullYear());
  const [mes, setMes] = useState<number | undefined>();
  const [filtroMicro, setFiltroMicro] = useState<number | undefined>();
  const [filtroIpress, setFiltroIpress] = useState<number | undefined>();
  const [data, setData] = useState<IndicadoresBucalDashboard | null>(null);
  const [loading, setLoading] = useState(true);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);
  const [metasOpen, setMetasOpen] = useState(false);

  const anios = useMemo(() => {
    const y = hoy.getFullYear();
    return Array.from({ length: 6 }, (_, i) => y - 5 + i);
  }, [hoy]);

  const cargar = useCallback(async () => {
    setLoading(true);
    try {
      const r = await indicadoresBucalApi.dashboard({ anio, mes, filtroMicro, filtroIpress });
      setData(r);
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error al cargar indicadores salud bucal' });
    } finally {
      setLoading(false);
    }
  }, [anio, mes, filtroMicro, filtroIpress]);

  useEffect(() => {
    cargar();
  }, [cargar]);

  const muestraMicro = data?.filtros.mostrarMicrored;
  const muestraIpress = data?.filtros.mostrarIpress;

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
    const base = { alcance, periodo, data };
    const sinDatos = !data.graficos.some((g) => g.categorias.some((c) => c.primera > 0 || c.segunda > 0));
    return [
      {
        id: 'resumen',
        label: 'Resumen general',
        disabled: sinDatos,
        getReport: () => reporteIndicadoresBucal(base)
      },
      ...data.graficos.map((g) => ({
        id: g.id,
        label: g.titulo.length > 40 ? `${g.titulo.slice(0, 38)}…` : g.titulo,
        disabled: sinDatos || g.categorias.every((c) => c.primera === 0 && c.segunda === 0),
        getReport: () => reporteIndicadoresBucal({ ...base, graficoId: g.id })
      }))
    ];
  }, [data, alcance, periodo]);

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <div className="flex flex-wrap items-end justify-between gap-2">
          <div>
            <p className="text-xs font-semibold text-slate-800">{data?.titulo ?? 'Indicadores Salud Bucal'}</p>
            <p className="text-[11px] text-slate-500">{data?.subtitulo ?? (loading ? 'Cargando…' : '')}</p>
          </div>
          <div className="flex flex-wrap items-center gap-1.5">
            <button type="button" className="cred-btn-ghost text-[11px]" onClick={() => setMetasOpen(true)}>
              Metas {anio}
            </button>
            <WhatsAppShareMenu options={opcionesWhatsApp} disabled={loading || !data} />
            <button type="button" className="cred-btn-ghost" disabled={loading} onClick={cargar}>
              {loading ? '…' : 'Actualizar'}
            </button>
          </div>
        </div>

        <div className="mt-2 flex flex-wrap items-center gap-1">
          {anios.map((y) => (
            <button
              key={y}
              type="button"
              onClick={() => setAnio(y)}
              className={`rounded px-2.5 py-1 text-[11px] font-semibold transition ${
                anio === y
                  ? 'bg-slate-900 text-white shadow'
                  : 'bg-sky-100 text-sky-900 hover:bg-sky-200'
              }`}
            >
              {y}
            </button>
          ))}
        </div>

        <div className="mt-2 flex flex-wrap items-end gap-2">
          <label className="cred-field-compact">
            <span>Mes</span>
            <select
              className="cred-select"
              value={mes ?? ''}
              onChange={(e) => setMes(e.target.value ? Number(e.target.value) : undefined)}
            >
              <option value="">Todo el año</option>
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
                onChange={(e) => setFiltroIpress(e.target.value ? Number(e.target.value) : undefined)}
              >
                <option value="">Todas</option>
                {(data?.filtros.ipress ?? []).map((i) => (
                  <option key={i.id} value={i.id}>{i.nombre}</option>
                ))}
              </select>
            </label>
          )}
        </div>
        <p className="mt-1 px-0.5 text-[10px] text-slate-400">
          Odontología · Paquete preventivo, gestantes, recuperativos y alta básica. Datos desde trama HIS importada.
          {!data?.tieneMetasConfiguradas && !loading && (
            <span className="ml-1 text-amber-600">
              Sin metas cargadas — use «Metas {anio}» para importar su Excel.
            </span>
          )}
        </p>
      </div>

      <BucalMetasPanel
        anio={anio}
        open={metasOpen}
        onClose={() => setMetasOpen(false)}
        onSaved={cargar}
      />

      {loading && !data && (
        <div className="cred-panel cred-panel-pad text-center text-sm text-slate-500">Cargando indicadores…</div>
      )}

      {data && (
        <div className="grid grid-cols-1 gap-2 md:grid-cols-2 xl:grid-cols-3">
          {data.graficos.map((g) => (
            <GraficoPanel key={g.id} g={g} />
          ))}
        </div>
      )}
    </div>
  );
}
