import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { calendarioApi } from '../api/calendarioClient';
import { MetricStrip } from '../components/MetricStrip';
import { Toast } from '../components/Toast';
import { WhatsAppShareMenu } from '../components/WhatsAppShareMenu';
import type { CalendarioContexto, CalendarioEvento } from '../types';
import {
  alcanceLabel,
  reporteCalendarioDia,
  reporteCalendarioMes,
  type CalendarioEstadoFiltro
} from '../utils/reporteBuilders';

const MESES = [
  'Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio',
  'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'
];

const DIAS = ['Lun', 'Mar', 'Mié', 'Jue', 'Vie', 'Sáb', 'Dom'];

const LEYENDA = [
  { id: 'realizado', label: 'Realizado', cls: 'bg-emerald-500' },
  { id: 'vencido', label: 'Vencido', cls: 'bg-red-500' },
  { id: 'proximo', label: 'Próximo', cls: 'bg-amber-400' },
  { id: 'pendiente', label: 'Pendiente', cls: 'bg-blue-500' }
] as const;

type CeldaMes = {
  date: string | null;
  day: number | null;
  isToday: boolean;
  inMonth: boolean;
};

export function CalendarioConsole() {
  const hoy = new Date();
  const [ctx, setCtx] = useState<CalendarioContexto | null>(null);
  const [anio, setAnio] = useState(hoy.getFullYear());
  const [mes, setMes] = useState(hoy.getMonth() + 1);
  const [eventos, setEventos] = useState<CalendarioEvento[]>([]);
  const [total, setTotal] = useState(0);
  const [truncado, setTruncado] = useState(false);
  const [loading, setLoading] = useState(true);
  const [filtroMicro, setFiltroMicro] = useState<number | undefined>();
  const [filtroIpress, setFiltroIpress] = useState<number | undefined>();
  const [ipressOpciones, setIpressOpciones] = useState<{ id: number; nombre: string }[]>([]);
  const [diaSel, setDiaSel] = useState<string | null>(null);
  const [detalle, setDetalle] = useState<CalendarioEvento | null>(null);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);
  const abortRef = useRef<AbortController | null>(null);

  useEffect(() => {
    calendarioApi.contexto(filtroMicro).then(setCtx).catch(() => {});
  }, [filtroMicro]);

  useEffect(() => {
    if (ctx) {
      setAnio(ctx.anioDefault);
      setMes(ctx.mesDefault);
    }
  }, [ctx?.anioDefault, ctx?.mesDefault]);

  useEffect(() => {
    if (ctx?.rol === 'JefeRed' && filtroMicro) {
      fetch(`/Organizacion/ObtenerIpressPorMicrored?idMicrored=${filtroMicro}`, { credentials: 'include' })
        .then((r) => r.json())
        .then((data: { idIpress: number; nombre: string }[]) =>
          setIpressOpciones(data.map((i) => ({ id: i.idIpress, nombre: i.nombre })))
        )
        .catch(() => setIpressOpciones([]));
    } else if (ctx?.rol === 'JefeRed' && !filtroMicro) {
      setIpressOpciones([]);
      setFiltroIpress(undefined);
    } else if (ctx?.ipress?.length) {
      setIpressOpciones(ctx.ipress);
    }
  }, [ctx?.rol, ctx?.ipress, filtroMicro]);

  const cargarMes = useCallback(async () => {
    abortRef.current?.abort();
    const ac = new AbortController();
    abortRef.current = ac;
    setLoading(true);
    setDiaSel(null);
    try {
      const r = await calendarioApi.eventos(
        { anio, mes, filtroMicro, filtroIpress },
        ac.signal
      );
      if (ac.signal.aborted) return;
      setEventos(r.eventos);
      setTotal(r.total);
      setTruncado(r.truncado);
      if (r.truncado) {
        setToast({ type: 'err', msg: 'Hay muchos eventos; se muestran los primeros 3 000 del mes.' });
      }
    } catch (e) {
      if (e instanceof DOMException && e.name === 'AbortError') return;
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'No se pudo cargar el calendario' });
      setEventos([]);
      setTotal(0);
    } finally {
      if (!ac.signal.aborted) setLoading(false);
    }
  }, [anio, mes, filtroMicro, filtroIpress]);

  useEffect(() => {
    if (ctx) cargarMes();
  }, [cargarMes, ctx]);

  const porDia = useMemo(() => {
    const map = new Map<string, CalendarioEvento[]>();
    for (const e of eventos) {
      const key = e.start.slice(0, 10);
      if (!map.has(key)) map.set(key, []);
      map.get(key)!.push(e);
    }
    for (const [, lista] of map) {
      lista.sort((a, b) => a.title.localeCompare(b.title, 'es'));
    }
    return map;
  }, [eventos]);

  const celdas = useMemo(() => buildMonthGrid(anio, mes), [anio, mes]);

  const resumen = useMemo(() => {
    let realizados = 0;
    let vencidos = 0;
    let proximos = 0;
    let pendientes = 0;
    for (const e of eventos) {
      const est = estadoDe(e);
      if (est === 'realizado') realizados++;
      else if (est === 'vencido') vencidos++;
      else if (est === 'proximo') proximos++;
      else pendientes++;
    }
    return { realizados, vencidos, proximos, pendientes };
  }, [eventos]);

  const eventosDia = diaSel ? porDia.get(diaSel) ?? [] : [];

  const alcance = useMemo(
    () =>
      alcanceLabel({
        alcanceTexto: ctx?.alcanceTexto,
        microredes: ctx?.microredes,
        ipress: ipressOpciones.length ? ipressOpciones : ctx?.ipress,
        filtroMicro,
        filtroIpress
      }),
    [ctx, ipressOpciones, filtroMicro, filtroIpress]
  );

  const opcionesWhatsApp = useMemo(() => {
    const base = { alcance, anio, mes, eventos };
    const estados: { id: CalendarioEstadoFiltro; label: string }[] = [
      { id: 'todos', label: 'Resumen del mes' },
      { id: 'vencido', label: 'Solo vencidos' },
      { id: 'pendiente', label: 'Solo pendientes' },
      { id: 'proximo', label: 'Solo próximos' },
      { id: 'realizado', label: 'Solo realizados' }
    ];
    return [
      ...estados.map((e) => ({
        id: `mes-${e.id}`,
        label: e.label,
        disabled: !eventos.length,
        getReport: () => reporteCalendarioMes({ ...base, filtro: e.id })
      })),
      {
        id: 'dia',
        label: diaSel ? `Día ${fmtDiaCorto(diaSel)}` : 'Día seleccionado',
        disabled: !diaSel || eventosDia.length === 0,
        getReport: () =>
          reporteCalendarioDia({
            alcance,
            fechaIso: diaSel!,
            eventos: eventosDia
          })
      }
    ];
  }, [alcance, anio, mes, eventos, diaSel, eventosDia]);

  const irMes = (delta: number) => {
    let m = mes + delta;
    let a = anio;
    if (m < 1) { m = 12; a--; }
    if (m > 12) { m = 1; a++; }
    setMes(m);
    setAnio(a);
  };

  const irHoy = () => {
    const t = new Date();
    setAnio(t.getFullYear());
    setMes(t.getMonth() + 1);
  };

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <div className="flex flex-wrap items-end justify-between gap-2">
          <div>
            <p className="text-xs font-semibold text-slate-800">Calendario CRED</p>
            <p className="text-[11px] text-slate-500">
              {ctx?.alcanceTexto ?? (loading ? 'Cargando…' : 'Controles programados')}
              {' · '}
              <span className="text-slate-400">Carga por mes</span>
            </p>
          </div>
          <div className="flex flex-wrap items-center gap-1.5">
            {ctx?.rol === 'JefeRed' && ctx.microredes.length > 0 && (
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
                {ctx.microredes.map((m) => (
                  <option key={m.id} value={m.id}>{m.nombre}</option>
                ))}
              </select>
            )}
            {(ctx?.rol === 'JefeRed' || ctx?.rol === 'JefeMicrored') && ipressOpciones.length > 0 && (
              <select
                className="rounded border border-slate-200 px-2 py-1 text-[11px]"
                value={filtroIpress ?? ''}
                onChange={(e) => setFiltroIpress(e.target.value ? Number(e.target.value) : undefined)}
              >
                <option value="">Todas IPRESS</option>
                {ipressOpciones.map((i) => (
                  <option key={i.id} value={i.id}>{i.nombre}</option>
                ))}
              </select>
            )}
            <button type="button" className="cred-btn-ghost" disabled={loading} onClick={cargarMes}>
              {loading ? '…' : 'Actualizar'}
            </button>
            <WhatsAppShareMenu options={opcionesWhatsApp} disabled={loading} />
          </div>
        </div>
      </div>

      <MetricStrip
        items={[
          { label: 'Eventos mes', value: loading ? '…' : total.toLocaleString('es-PE') },
          { label: 'Realizados', value: loading ? '…' : resumen.realizados },
          { label: 'Vencidos', value: loading ? '…' : resumen.vencidos },
          { label: 'Próximos', value: loading ? '…' : resumen.proximos },
          { label: 'Pendientes', value: loading ? '…' : resumen.pendientes }
        ]}
      />

      <div className="grid grid-cols-1 gap-2 xl:grid-cols-12">
        <div className="xl:col-span-8 space-y-2">
          <div className="cred-panel cred-panel-pad">
            <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
              <div className="flex items-center gap-1">
                <button type="button" className="cred-btn-ghost px-2" onClick={() => irMes(-1)} aria-label="Mes anterior">
                  ‹
                </button>
                <button type="button" className="cred-btn-ghost px-2" onClick={irHoy}>
                  Hoy
                </button>
                <button type="button" className="cred-btn-ghost px-2" onClick={() => irMes(1)} aria-label="Mes siguiente">
                  ›
                </button>
              </div>
              <p className="text-xs font-semibold text-slate-800">
                {MESES[mes - 1]} {anio}
              </p>
              <div className="flex flex-wrap gap-2">
                {LEYENDA.map((l) => (
                  <span key={l.id} className="inline-flex items-center gap-1 text-[10px] text-slate-500">
                    <span className={`h-2 w-2 rounded-sm ${l.cls}`} />
                    {l.label}
                  </span>
                ))}
              </div>
            </div>

            <div className={`relative ${loading ? 'opacity-60' : ''}`}>
              <div className="grid grid-cols-7 gap-px rounded-md border border-slate-200 bg-slate-200 overflow-hidden">
                {DIAS.map((d) => (
                  <div
                    key={d}
                    className="bg-slate-50 px-1 py-1 text-center text-[10px] font-medium uppercase tracking-wide text-slate-400"
                  >
                    {d}
                  </div>
                ))}
                {celdas.map((c, idx) => {
                  const evs = c.date ? porDia.get(c.date) ?? [] : [];
                  const sel = c.date != null && c.date === diaSel;
                  return (
                    <button
                      key={`${c.date ?? 'x'}-${idx}`}
                      type="button"
                      disabled={!c.inMonth}
                      onClick={() => c.date && setDiaSel(c.date)}
                      className={[
                        'min-h-[72px] bg-white p-1 text-left transition',
                        c.inMonth ? 'hover:bg-slate-50/90 cursor-pointer' : 'bg-slate-50/50 cursor-default',
                        c.isToday ? 'ring-1 ring-inset ring-minsa-green/40' : '',
                        sel ? 'bg-emerald-50/60 ring-1 ring-inset ring-minsa-green/50' : ''
                      ].join(' ')}
                    >
                      {c.day != null && (
                        <>
                          <span
                            className={[
                              'inline-flex h-5 w-5 items-center justify-center rounded-full text-[10px] font-medium',
                              c.isToday ? 'bg-minsa-green text-white' : 'text-slate-600'
                            ].join(' ')}
                          >
                            {c.day}
                          </span>
                          <div className="mt-0.5 space-y-0.5">
                            {evs.slice(0, 2).map((e) => (
                              <div
                                key={e.id}
                                className="truncate rounded px-0.5 text-[9px] font-medium text-white"
                                style={{ backgroundColor: e.color }}
                                title={e.title}
                              >
                                {e.title}
                              </div>
                            ))}
                            {evs.length > 2 && (
                              <p className="text-[9px] font-medium text-slate-400">+{evs.length - 2} más</p>
                            )}
                          </div>
                        </>
                      )}
                    </button>
                  );
                })}
              </div>
              {loading && (
                <div className="absolute inset-0 flex items-center justify-center bg-white/40">
                  <span className="cred-chip-muted">Cargando mes…</span>
                </div>
              )}
            </div>

            {truncado && (
              <p className="mt-2 text-[10px] text-amber-700">
                Se alcanzó el límite de visualización. Use filtros por microred o IPRESS para ver más detalle.
              </p>
            )}
          </div>
        </div>

        <div className="xl:col-span-4 space-y-2">
          <div className="cred-panel cred-panel-pad">
            <p className="cred-section-title mb-1.5">
              {diaSel
                ? `Controles — ${fmtDiaLargo(diaSel)}`
                : 'Seleccione un día'}
            </p>
            <div className="cred-scroll max-h-[min(52vh,480px)] space-y-1">
              {!diaSel && (
                <p className="py-8 text-center text-[11px] text-slate-400">
                  Haga clic en un día del calendario para ver los controles programados.
                </p>
              )}
              {diaSel && eventosDia.length === 0 && !loading && (
                <p className="py-8 text-center text-[11px] text-slate-400">Sin controles este día</p>
              )}
              {eventosDia.map((e) => (
                <button
                  key={e.id}
                  type="button"
                  onClick={() => setDetalle(e)}
                  className="flex w-full items-start gap-2 rounded border border-slate-100 px-2 py-1.5 text-left hover:bg-slate-50/80"
                >
                  <span className="mt-0.5 h-2.5 w-2.5 shrink-0 rounded-sm" style={{ backgroundColor: e.color }} />
                  <div className="min-w-0 flex-1">
                    <p className="truncate text-[11px] font-medium text-slate-800">{e.nombreCompleto}</p>
                    <p className="truncate text-[10px] text-slate-500">
                      {e.grupo} · Ctrl. {e.numeroControl} · {e.estado}
                    </p>
                  </div>
                </button>
              ))}
            </div>
          </div>
        </div>
      </div>

      {detalle && (
        <DetalleModal evento={detalle} onClose={() => setDetalle(null)} />
      )}
    </div>
  );
}

function DetalleModal({ evento, onClose }: { evento: CalendarioEvento; onClose: () => void }) {
  const badge = badgeEstado(evento);

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4" onClick={onClose}>
      <div
        className="cred-panel w-full max-w-md cred-panel-pad shadow-lg"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="mb-3 flex items-start justify-between gap-2">
          <div>
            <p className="text-xs font-semibold text-slate-800">{evento.title}</p>
            <p className="text-[11px] text-slate-500">{fmtDiaLargo(evento.start)}</p>
          </div>
          <button type="button" className="cred-btn-ghost px-1.5" onClick={onClose}>✕</button>
        </div>

        <dl className="space-y-2 text-[11px]">
          <Row label="Paciente" value={evento.nombreCompleto} />
          <Row label="DNI" value={evento.dni || '—'} />
          <Row label="Control" value={`${evento.grupo} — N.° ${evento.numeroControl}`} />
          <div className="flex gap-2">
            <dt className="w-20 shrink-0 text-slate-400">Estado</dt>
            <dd><span className={badge.cls}>{badge.text}</span></dd>
          </div>
          {evento.extras && (
            <Row label="Corresponde" value={evento.extras} />
          )}
        </dl>

        <div className="mt-4 flex justify-end gap-1.5">
          <button type="button" className="cred-btn-ghost" onClick={onClose}>Cerrar</button>
          <a
            href={`/ControlIntegrado/Ficha?idPaciente=${evento.idPaciente}`}
            className="cred-btn-primary"
          >
            Ver ficha
          </a>
        </div>
      </div>
    </div>
  );
}

function Row({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex gap-2">
      <dt className="w-20 shrink-0 text-slate-400">{label}</dt>
      <dd className="min-w-0 flex-1 text-slate-700">{value}</dd>
    </div>
  );
}

function buildMonthGrid(anio: number, mes: number): CeldaMes[] {
  const first = new Date(anio, mes - 1, 1);
  const daysInMonth = new Date(anio, mes, 0).getDate();
  const startPad = (first.getDay() + 6) % 7;
  const today = new Date();
  const cells: CeldaMes[] = [];

  for (let i = 0; i < startPad; i++) {
    cells.push({ date: null, day: null, isToday: false, inMonth: false });
  }

  for (let d = 1; d <= daysInMonth; d++) {
    const date = `${anio}-${String(mes).padStart(2, '0')}-${String(d).padStart(2, '0')}`;
    cells.push({
      date,
      day: d,
      isToday:
        today.getFullYear() === anio &&
        today.getMonth() + 1 === mes &&
        today.getDate() === d,
      inMonth: true
    });
  }

  while (cells.length % 7 !== 0) {
    cells.push({ date: null, day: null, isToday: false, inMonth: false });
  }

  return cells;
}

function fmtDiaCorto(iso: string) {
  const [y, m, d] = iso.slice(0, 10).split('-').map(Number);
  return new Date(y, m - 1, d).toLocaleDateString('es-PE', { day: 'numeric', month: 'short' });
}

function fmtDiaLargo(iso: string) {
  const [y, m, d] = iso.slice(0, 10).split('-').map(Number);
  const dt = new Date(y, m - 1, d);
  return dt.toLocaleDateString('es-PE', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });
}

function estadoDe(e: CalendarioEvento): string {
  if (e.realizado) return 'realizado';
  const est = (e.estado || '').toLowerCase();
  if (est.includes('vencido')) return 'vencido';
  if (est.includes('próximo') || est.includes('proximo')) return 'proximo';
  return 'pendiente';
}

function badgeEstado(e: CalendarioEvento) {
  const t = estadoDe(e);
  if (t === 'realizado') return { cls: 'cred-chip-ok', text: 'Realizado' };
  if (t === 'vencido') return { cls: 'cred-chip bg-red-50 text-red-700', text: 'Vencido' };
  if (t === 'proximo') return { cls: 'cred-chip-warn', text: 'Próximo' };
  return { cls: 'cred-chip bg-blue-50 text-blue-700', text: 'Pendiente' };
}
