import type { RefObject } from 'react';
import { BRAND } from '../../branding';
import type {
  ReporteBarra,
  ReporteCompartir,
  ReporteFila,
  ReporteMetrica,
  ReporteSeccion,
  ReporteTono
} from '../types/reporteCompartir';

const TONO: Record<ReporteTono, string> = {
  ok: 'bg-emerald-100 text-emerald-800 border-emerald-200',
  warn: 'bg-amber-100 text-amber-800 border-amber-200',
  danger: 'bg-red-100 text-red-800 border-red-200',
  info: 'bg-blue-100 text-blue-800 border-blue-200',
  neutral: 'bg-slate-100 text-slate-700 border-slate-200'
};

const TONO_VALOR: Record<ReporteTono, string> = {
  ok: 'text-emerald-700',
  warn: 'text-amber-700',
  danger: 'text-red-700',
  info: 'text-blue-700',
  neutral: 'text-slate-800'
};

function MetricasGrid({ items }: { items: ReporteMetrica[] }) {
  return (
    <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
      {items.map((m) => (
        <div
          key={m.label}
          className="rounded-lg border border-slate-200 bg-slate-50/80 px-3 py-2 text-center"
        >
          <p className="text-[9px] font-medium uppercase tracking-wide text-slate-500">{m.label}</p>
          <p className={`mt-0.5 text-lg font-bold tabular-nums ${TONO_VALOR[m.tone ?? 'neutral']}`}>
            {m.value}
          </p>
        </div>
      ))}
    </div>
  );
}

function BarrasChart({ items }: { items: ReporteBarra[] }) {
  const max = Math.max(...items.map((b) => b.valor), 1);
  return (
    <div className="space-y-2">
      {items.map((b) => (
        <div key={b.label}>
          <div className="mb-0.5 flex justify-between gap-2 text-[10px]">
            <span className="truncate font-medium text-slate-700">{b.label}</span>
            <span className="shrink-0 tabular-nums font-semibold text-slate-800">
              {b.valor.toLocaleString('es-PE')}
            </span>
          </div>
          <div className="h-2 overflow-hidden rounded-full bg-slate-100">
            <div
              className="h-full rounded-full bg-gradient-to-r from-emerald-600 to-emerald-400"
              style={{ width: `${Math.max(4, (b.valor / max) * 100)}%` }}
            />
          </div>
        </div>
      ))}
    </div>
  );
}

function TablaFilas({ filas }: { filas: ReporteFila[] }) {
  return (
    <div className="overflow-hidden rounded-lg border border-slate-200">
      <table className="w-full text-left text-[10px]">
        <thead>
          <tr className="border-b border-slate-200 bg-slate-50">
            <th className="px-2 py-1.5 font-semibold text-slate-600">Paciente / detalle</th>
            <th className="w-24 px-2 py-1.5 text-center font-semibold text-slate-600">Estado</th>
          </tr>
        </thead>
        <tbody>
          {filas.map((f, i) => (
            <tr key={`${f.titulo}-${i}`} className={i % 2 ? 'bg-white' : 'bg-slate-50/50'}>
              <td className="px-2 py-1.5">
                <p className="font-semibold text-slate-800">{f.titulo}</p>
                {f.subtitulo ? <p className="text-slate-500">{f.subtitulo}</p> : null}
              </td>
              <td className="px-2 py-1.5 text-center">
                {f.badge ? (
                  <span
                    className={`inline-block rounded-full border px-2 py-0.5 text-[9px] font-semibold ${TONO[f.badgeTone ?? 'neutral']}`}
                  >
                    {f.badge}
                  </span>
                ) : (
                  '—'
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function SeccionBlock({ seccion }: { seccion: ReporteSeccion }) {
  return (
    <section className="space-y-2">
      <h3 className="border-b border-emerald-100 pb-1 text-[11px] font-bold uppercase tracking-wide text-emerald-800">
        {seccion.titulo}
      </h3>
      {seccion.metricas?.length ? <MetricasGrid items={seccion.metricas} /> : null}
      {seccion.barras?.length ? <BarrasChart items={seccion.barras} /> : null}
      {seccion.filas?.length ? <TablaFilas filas={seccion.filas} /> : null}
      {seccion.nota ? (
        <p className="rounded-md border border-amber-200 bg-amber-50 px-2 py-1.5 text-[10px] text-amber-900">
          {seccion.nota}
        </p>
      ) : null}
    </section>
  );
}

type Props = {
  reporte: ReporteCompartir;
  /** Ref target for PDF capture — attach to outer wrapper */
  innerRef?: RefObject<HTMLDivElement>;
};

export function ReportDocument({ reporte, innerRef }: Props) {
  return (
    <div
      ref={innerRef}
      className="mx-auto w-full max-w-[210mm] bg-white text-slate-800"
      style={{ fontFamily: 'system-ui, Segoe UI, sans-serif' }}
    >
      {/* Encabezado institucional */}
      <div className="rounded-t-xl bg-gradient-to-r from-emerald-800 to-emerald-600 px-5 py-4 text-white">
        <div className="flex items-start justify-between gap-3">
          <div>
            <p className="text-[10px] font-medium uppercase tracking-widest text-emerald-100">
              Sistema CRED UGKUM INNOVA
            </p>
            <h1 className="mt-1 text-lg font-bold leading-tight">{reporte.titulo}</h1>
            {reporte.subtitulo ? (
              <p className="mt-0.5 text-sm text-emerald-100">{reporte.subtitulo}</p>
            ) : null}
          </div>
          <div className="shrink-0 rounded-lg bg-white/15 px-2 py-1 text-right text-[9px]">
            <p className="font-semibold">Reporte</p>
            <p className="text-emerald-100">{reporte.generadoEn}</p>
          </div>
        </div>
      </div>

      <div className="space-y-4 border border-t-0 border-slate-200 px-5 py-4">
        <div className="grid gap-2 sm:grid-cols-2">
          <div className="rounded-lg border border-slate-200 bg-slate-50 px-3 py-2">
            <p className="text-[9px] font-medium uppercase text-slate-400">Alcance</p>
            <p className="text-[11px] font-semibold text-slate-800">{reporte.alcance}</p>
          </div>
          <div className="rounded-lg border border-slate-200 bg-slate-50 px-3 py-2">
            <p className="text-[9px] font-medium uppercase text-slate-400">Periodo</p>
            <p className="text-[11px] font-semibold text-slate-800">{reporte.periodo}</p>
          </div>
        </div>

        {reporte.secciones.map((s, i) => (
          <SeccionBlock key={`${s.titulo}-${i}`} seccion={s} />
        ))}

        <footer className="border-t border-slate-100 pt-3 text-center text-[9px] text-slate-400">
          {BRAND.pieReporte}
        </footer>
      </div>
    </div>
  );
}
