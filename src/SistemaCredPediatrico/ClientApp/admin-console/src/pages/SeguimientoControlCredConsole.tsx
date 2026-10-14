import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { controlCredApi } from '../api/controlCredClient';
import { MetricStrip } from '../components/MetricStrip';
import { PaginacionBar } from '../components/PaginacionBar';
import { Toast } from '../components/Toast';
import type { ControlCredColumna, ControlCredContexto, ControlCredFila, ControlCredPagina } from '../types';

const GRUPO_ESTILO: Record<string, { header: string; celda: string }> = {
  'Control RN': {
    header: 'bg-amber-100 text-amber-950 border-amber-200',
    celda: 'bg-amber-50'
  },
  '< 1 año': {
    header: 'bg-rose-100 text-rose-950 border-rose-200',
    celda: 'bg-rose-50/40'
  },
  '1 año': {
    header: 'bg-violet-100 text-violet-950 border-violet-200',
    celda: 'bg-violet-50/40'
  },
  '2 años': {
    header: 'bg-sky-100 text-sky-950 border-sky-200',
    celda: 'bg-sky-50/40'
  },
  '3 años': {
    header: 'bg-teal-100 text-teal-950 border-teal-200',
    celda: 'bg-teal-50/40'
  },
  '4 años': {
    header: 'bg-indigo-100 text-indigo-950 border-indigo-200',
    celda: 'bg-indigo-50/40'
  },
  '5 años': {
    header: 'bg-emerald-100 text-emerald-950 border-emerald-200',
    celda: 'bg-emerald-50/40'
  }
};

function isoLocal(d: Date) {
  const y = d.getFullYear();
  const m = String(d.getMonth() + 1).padStart(2, '0');
  const day = String(d.getDate()).padStart(2, '0');
  return `${y}-${m}-${day}`;
}

function fmtRango(desde: string, hasta: string) {
  const f = (iso: string) => {
    const d = new Date(iso + 'T12:00:00');
    return Number.isNaN(d.getTime()) ? iso : d.toLocaleDateString('es-PE');
  };
  return `${f(desde)} – ${f(hasta)}`;
}

function rangoMenores5(hoy = new Date()) {
  const hasta = isoLocal(hoy);
  const lim = new Date(hoy);
  lim.setFullYear(lim.getFullYear() - 5);
  lim.setDate(lim.getDate() + 1);
  return { fnacDesde: isoLocal(lim), fnacHasta: hasta };
}

function rangoAnio(anio: number, hoy = new Date()) {
  const fin = anio === hoy.getFullYear() ? isoLocal(hoy) : `${anio}-12-31`;
  return { fnacDesde: `${anio}-01-01`, fnacHasta: fin };
}

function rangosIguales(a: { fnacDesde: string; fnacHasta: string }, b: { fnacDesde: string; fnacHasta: string }) {
  return a.fnacDesde === b.fnacDesde && a.fnacHasta === b.fnacHasta;
}

function presetsNacimiento(hoy = new Date()) {
  const y = hoy.getFullYear();
  const items = [
    { id: 'todos5', label: 'Todos menores de 5 años', ...rangoMenores5(hoy) }
  ];
  for (let anio = y; anio >= y - 2; anio--) {
    const r = rangoAnio(anio, hoy);
    if (!items.some((p) => rangosIguales(p, r))) {
      items.push({ id: `y${anio}`, label: `Nacidos en ${anio}`, ...r });
    }
  }
  return items;
}

export function SeguimientoControlCredConsole() {
  const hoy = new Date();
  const rangoInicial = rangoMenores5(hoy);
  const periodoInicializado = useRef(false);
  const [ctx, setCtx] = useState<ControlCredContexto | null>(null);
  const [data, setData] = useState<ControlCredPagina | null>(null);
  const [loading, setLoading] = useState(false);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);
  const [pagina, setPagina] = useState(1);
  const [draft, setDraft] = useState({
    q: '',
    fnacDesde: rangoInicial.fnacDesde,
    fnacHasta: rangoInicial.fnacHasta,
    filtroMicro: undefined as number | undefined,
    filtroIpress: undefined as number | undefined
  });
  const [applied, setApplied] = useState(draft);

  const notify = (msg: string, type: 'ok' | 'err' = 'ok') => {
    setToast({ type, msg });
    setTimeout(() => setToast(null), 4500);
  };

  const cargarContexto = useCallback(async () => {
    try {
      const res = await controlCredApi.contexto(draft.filtroMicro, draft.filtroIpress);
      setCtx(res);
      if (!periodoInicializado.current) {
        periodoInicializado.current = true;
        setDraft((d) => ({
          ...d,
          fnacDesde: res.fnacDesdeDefault || d.fnacDesde,
          fnacHasta: res.fnacHastaDefault || d.fnacHasta
        }));
        setApplied((a) => ({
          ...a,
          fnacDesde: res.fnacDesdeDefault || a.fnacDesde,
          fnacHasta: res.fnacHastaDefault || a.fnacHasta
        }));
      }
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error al cargar', 'err');
    }
  }, [draft.filtroMicro, draft.filtroIpress]);

  useEffect(() => {
    cargarContexto();
  }, [cargarContexto]);

  const cargar = useCallback(async () => {
    setLoading(true);
    try {
      const q = applied.q.trim();
      const res = await controlCredApi.listar({
        q: q.length >= 2 ? q : undefined,
        fnacDesde: applied.fnacDesde,
        fnacHasta: applied.fnacHasta,
        pagina,
        tamano: 25,
        filtroMicro: applied.filtroMicro,
        filtroIpress: applied.filtroIpress
      });
      setData(res);
      if (res.modoBusqueda && res.total === 0) notify('Sin controles CRED para ese niño', 'err');
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error al cargar', 'err');
      setData(null);
    } finally {
      setLoading(false);
    }
  }, [applied, pagina]);

  useEffect(() => {
    if (ctx) cargar();
  }, [cargar, ctx]);

  const columnas = data?.columnas ?? ctx?.columnas ?? [];
  const grupos = useMemo(() => agruparColumnas(columnas), [columnas]);
  const mostrarDetalle = ctx?.mostrarDetalleEstablecimiento ?? false;
  const mostrarMicro = ctx?.rol === 'JefeRed' && (ctx.microredes?.length ?? 0) > 0;
  const mostrarIpress = (ctx?.rol === 'JefeRed' || ctx?.rol === 'JefeMicrored') && (ctx?.ipress?.length ?? 0) > 0;

  const aplicar = () => {
    setApplied({ ...draft });
    setPagina(1);
  };

  const limpiarBusqueda = () => {
    setDraft((d) => ({ ...d, q: '' }));
    setApplied((a) => ({ ...a, q: '' }));
    setPagina(1);
  };

  const exportarExcel = () => {
    window.location.href = controlCredApi.urlExportar({
      q: applied.q.trim().length >= 2 ? applied.q : undefined,
      fnacDesde: applied.fnacDesde,
      fnacHasta: applied.fnacHasta,
      filtroMicro: applied.filtroMicro,
      filtroIpress: applied.filtroIpress
    });
  };

  const presets = useMemo(() => presetsNacimiento(hoy), [hoy]);
  const presetActivo = useMemo(
    () => presets.find((p) => rangosIguales(p, applied))?.id,
    [presets, applied.fnacDesde, applied.fnacHasta]
  );

  const aplicarPreset = (id: string) => {
    const p = presets.find((x) => x.id === id);
    if (!p) return;
    setDraft((d) => ({ ...d, fnacDesde: p.fnacDesde, fnacHasta: p.fnacHasta }));
    setApplied((a) => ({ ...a, fnacDesde: p.fnacDesde, fnacHasta: p.fnacHasta }));
    setPagina(1);
  };

  const rangoTxt = fmtRango(applied.fnacDesde, applied.fnacHasta);
  const modoBusqueda = (applied.q.trim().length >= 2) || (data?.modoBusqueda ?? false);

  const avancePct = data?.items[0]
    ? Math.round((data.items[0].controlesRealizados / Math.max(data.items[0].controlesEsperados, 1)) * 100)
    : 0;

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <p className="text-sm font-bold text-slate-800">
              <i className="fas fa-table mr-1 text-indigo-600" />
              Seguimiento Control CRED
            </p>
            <p className="mt-0.5 text-[11px] text-slate-500">
              {modoBusqueda
                ? 'Búsqueda individual · historial completo 0–5 años'
                : `Niños menores de 5 años · nacidos ${rangoTxt}`}
              {' · '}{ctx?.alcanceTexto ?? '…'}
            </p>
          </div>
          <button
            type="button"
            className="cred-btn-success text-[11px]"
            disabled={loading || !data?.total}
            onClick={exportarExcel}
            title="Exportar listado a Excel con colores"
          >
            <i className="fas fa-file-excel" /> Excel
          </button>
        </div>
      </div>

      <MetricStrip
        items={[
          { label: modoBusqueda ? 'Niños (búsqueda)' : 'Niños en listado', value: loading ? '…' : (data?.total ?? 0) },
          { label: 'Controles en filas', value: loading ? '…' : (data?.totalControles ?? 0) },
          { label: 'F. nacimiento', value: modoBusqueda ? 'Cualquiera' : rangoTxt },
          { label: 'Avance (1er niño)', value: data?.items.length ? `${avancePct}%` : '—' }
        ]}
      />

      <div className="cred-panel cred-panel-pad space-y-3">
        <div className="rounded-xl border border-indigo-100 bg-gradient-to-r from-indigo-50/80 to-slate-50 p-3 space-y-3">
          <div className="flex flex-wrap items-start justify-between gap-2">
            <div>
              <p className="text-[11px] font-medium text-indigo-900">
                <i className="fas fa-filter mr-1" />
                {modoBusqueda ? 'Búsqueda de niño' : 'Filtros del listado'}
              </p>
              {!modoBusqueda && (
                <p className="mt-0.5 text-[10px] text-slate-500">
                  Niños menores de 5 años según fecha de nacimiento · matriz CRED completa por fila
                </p>
              )}
            </div>
            <div className="flex flex-wrap gap-2">
              <button type="button" className="cred-btn-primary text-[11px]" disabled={loading} onClick={aplicar}>
                {loading ? 'Cargando…' : 'Aplicar filtros'}
              </button>
              {draft.q.trim() && (
                <button type="button" className="cred-btn-ghost text-[11px]" disabled={loading} onClick={limpiarBusqueda}>
                  Ver listado
                </button>
              )}
            </div>
          </div>

          {!modoBusqueda && (
            <div className="rounded-lg border border-white/80 bg-white/70 p-2.5">
              <p className="mb-2 text-[10px] font-semibold uppercase tracking-wide text-slate-500">
                Fecha de nacimiento
              </p>
              <div className="flex flex-wrap items-end gap-3">
                <label className="text-[10px] text-slate-600">
                  Desde
                  <input
                    type="date"
                    className="field-input mt-0.5 block min-w-[9.5rem]"
                    value={draft.fnacDesde}
                    onChange={(e) => setDraft((d) => ({ ...d, fnacDesde: e.target.value }))}
                  />
                </label>
                <label className="text-[10px] text-slate-600">
                  Hasta
                  <input
                    type="date"
                    className="field-input mt-0.5 block min-w-[9.5rem]"
                    value={draft.fnacHasta}
                    onChange={(e) => setDraft((d) => ({ ...d, fnacHasta: e.target.value }))}
                  />
                </label>
                <span className="pb-1 text-[10px] text-slate-400">
                  Rango activo: <span className="font-medium text-slate-600">{rangoTxt}</span>
                </span>
              </div>
              <div className="mt-2.5 flex flex-wrap gap-1.5">
                {presets.map((p) => (
                  <button
                    key={p.id}
                    type="button"
                    className={`rounded-full border px-2.5 py-1 text-[10px] font-medium transition-colors ${
                      presetActivo === p.id
                        ? 'border-indigo-400 bg-indigo-100 text-indigo-900'
                        : 'border-slate-200 bg-white text-slate-600 hover:border-indigo-200 hover:bg-indigo-50'
                    }`}
                    onClick={() => aplicarPreset(p.id)}
                  >
                    {p.label}
                  </button>
                ))}
              </div>
            </div>
          )}

          <div className="flex flex-wrap items-end gap-2 border-t border-indigo-100/80 pt-2">
            <label className="min-w-[200px] flex-1 text-[10px] text-slate-600">
              DNI o apellidos <span className="text-slate-400">(opcional)</span>
              <input
                type="search"
                placeholder="Buscar un niño en particular…"
                className="field-input mt-0.5 w-full"
                value={draft.q}
                onKeyDown={(e) => e.key === 'Enter' && (e.preventDefault(), aplicar())}
                onChange={(e) => setDraft((d) => ({ ...d, q: e.target.value }))}
              />
            </label>
            {mostrarMicro && (
              <label className="text-[10px] text-slate-600">
                Microred
                <select
                  className="field-input mt-0.5 min-w-[130px]"
                  value={draft.filtroMicro ?? ''}
                  onChange={(e) => {
                    const v = e.target.value ? Number(e.target.value) : undefined;
                    setDraft((d) => ({ ...d, filtroMicro: v, filtroIpress: undefined }));
                  }}
                >
                  <option value="">Todas</option>
                  {ctx!.microredes.map((m) => (
                    <option key={m.id} value={m.id}>{m.nombre}</option>
                  ))}
                </select>
              </label>
            )}
            {mostrarIpress && (
              <label className="text-[10px] text-slate-600">
                Establecimiento
                <select
                  className="field-input mt-0.5 min-w-[160px]"
                  value={draft.filtroIpress ?? ''}
                  onChange={(e) =>
                    setDraft((d) => ({
                      ...d,
                      filtroIpress: e.target.value ? Number(e.target.value) : undefined
                    }))
                  }
                >
                  <option value="">Todos</option>
                  {ctx!.ipress.map((i) => (
                    <option key={i.id} value={i.id}>{i.nombre}</option>
                  ))}
                </select>
              </label>
            )}
          </div>
        </div>

        <div className="cred-scroll rounded-lg border border-slate-200 shadow-inner" style={{ maxHeight: 'min(72vh, 680px)' }}>
          <table className="cred-table min-w-max text-[10px]">
            <thead className="sticky top-0 z-20 bg-white shadow-sm">
              <tr>
                <th rowSpan={2} className="sticky left-0 z-30 min-w-[5rem] bg-slate-50 px-2">Microred</th>
                <th rowSpan={2} className="sticky left-[5rem] z-30 min-w-[6rem] bg-slate-50 px-2">Establec.</th>
                <th rowSpan={2} className="sticky left-[11rem] z-30 bg-slate-50 px-1">DNI</th>
                <th rowSpan={2} className="sticky left-[15rem] z-30 min-w-[9rem] bg-slate-50 px-2 text-left">Apellidos y nombres</th>
                <th rowSpan={2} className="bg-slate-50">F.Nac</th>
                <th rowSpan={2} className="bg-slate-50 text-center">Sexo</th>
                <th colSpan={3} className="bg-slate-50 text-center">Edad</th>
                <th rowSpan={2} className="bg-slate-50 text-center">Avance</th>
                {grupos.map((g) => (
                  <th
                    key={g.grupo}
                    colSpan={g.cols.length}
                    className={`border-l px-1 py-1 text-center text-[9px] font-bold uppercase ${GRUPO_ESTILO[g.grupo]?.header ?? 'bg-slate-100'}`}
                  >
                    {g.grupo}
                  </th>
                ))}
              </tr>
              <tr>
                <th className="bg-slate-50 text-center">A</th>
                <th className="bg-slate-50 text-center">M</th>
                <th className="bg-slate-50 text-center">D</th>
                {columnas.map((c) => (
                  <th
                    key={c.clave}
                    className={`border-l px-1 text-center font-semibold ${GRUPO_ESTILO[c.grupo]?.header ?? ''}`}
                    title={c.grupo}
                  >
                    {c.etiqueta}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {!data?.items.length && (
                <tr>
                  <td colSpan={11 + columnas.length} className="py-20 text-center text-slate-400">
                    {loading
                      ? 'Cargando…'
                      : modoBusqueda
                        ? 'Sin resultados para esa búsqueda'
                        : `Sin niños en el rango ${rangoTxt} — amplíe fechas o revise importación HIS`}
                  </td>
                </tr>
              )}
              {data?.items.map((f) => (
                <FilaControlCred
                  key={f.idPacienteHis}
                  fila={f}
                  columnas={columnas}
                  mostrarDetalle={mostrarDetalle}
                />
              ))}
            </tbody>
          </table>
        </div>

        {data && data.total > data.tamano && (
          <PaginacionBar pagina={pagina} total={data.total} tamano={data.tamano} onChange={setPagina} />
        )}

        <div className="flex flex-wrap gap-3 text-[10px] text-slate-500">
          <span><span className="inline-block h-2 w-4 rounded bg-emerald-300" /> Realizado (fecha atención)</span>
          <span><span className="inline-block h-2 w-4 rounded bg-amber-200" /> En ventana (debió ~fecha)</span>
          <span><span className="inline-block h-2 w-4 rounded bg-red-300" /> Vencido sin registro</span>
          <span><span className="inline-flex items-center gap-1"><span className="inline-block h-2 w-2 rounded-full bg-red-600" /> Fecha/intervalo anómalo (COQUITO)</span></span>
          <span><span className="inline-flex min-w-[1rem] items-center justify-center rounded bg-orange-100 px-0.5 text-[9px] font-bold text-orange-800">2</span> Control duplicado (cantidad)</span>
          <span><span className="inline-block h-2 w-4 rounded bg-amber-100 border border-amber-200" /> RN</span>
          <span><span className="inline-block h-2 w-4 rounded bg-rose-100" /> &lt;1 año</span>
          <span><span className="inline-block h-2 w-4 rounded bg-violet-100" /> 1–4 años</span>
          <span><span className="inline-block h-2 w-4 rounded bg-emerald-100" /> 5 años</span>
          <span className="text-indigo-600">Pase el mouse sobre la celda: lote · hoja · página · registro · IPRESS</span>
        </div>
      </div>
    </div>
  );
}

function FilaControlCred({
  fila,
  columnas,
  mostrarDetalle
}: {
  fila: ControlCredFila;
  columnas: ControlCredColumna[];
  mostrarDetalle: boolean;
}) {
  const fnac = fila.fechaNacimiento
    ? new Date(fila.fechaNacimiento + 'T12:00:00').toLocaleDateString('es-PE')
    : '—';
  const pct = Math.round((fila.controlesRealizados / Math.max(fila.controlesEsperados, 1)) * 100);

  return (
    <tr className="border-t border-slate-100 hover:bg-indigo-50/20">
      <td className="sticky left-0 z-10 max-w-[5rem] truncate bg-white px-2 text-[9px]" title={fila.microredActual}>
        {fila.microredActual ?? '—'}
      </td>
      <td className="sticky left-[5rem] z-10 max-w-[6rem] truncate bg-white px-2 text-[9px]" title={fila.ipressActual}>
        {fila.ipressActual ?? '—'}
      </td>
      <td className="sticky left-[11rem] z-10 bg-white px-1 tabular-nums">{fila.dni ?? '—'}</td>
      <td className="sticky left-[15rem] z-10 max-w-[9rem] truncate bg-white px-2 font-medium" title={fila.nombreCompleto}>
        {fila.nombreCompleto}
      </td>
      <td className="whitespace-nowrap tabular-nums text-slate-600">{fnac}</td>
      <td className="text-center">{fila.sexo ?? '—'}</td>
      <td className="text-center tabular-nums">{fila.edadAnios}</td>
      <td className="text-center tabular-nums">{fila.edadMeses}</td>
      <td className="text-center tabular-nums">{fila.edadDias}</td>
      <td className="text-center">
        <span className={`rounded px-1 py-0.5 text-[9px] font-bold tabular-nums ${pct >= 80 ? 'bg-emerald-100 text-emerald-800' : pct >= 50 ? 'bg-amber-100 text-amber-900' : 'bg-slate-100 text-slate-600'}`}>
          {fila.controlesRealizados}/{fila.controlesEsperados}
        </span>
      </td>
      {columnas.map((col) => {
        const c = fila.celdas[col.clave];
        const estilo = GRUPO_ESTILO[col.grupo];
        const estado = c?.estado ?? (c?.realizado ? 'realizado' : 'futuro');

        if (estado === 'realizado' && c) {
          const tooltip = mostrarDetalle
            ? [c.codigoCred, c.fecha, c.microred, c.ipress].filter(Boolean).join(' · ')
            : `Control ${c.codigoCred} · ${c.fecha ?? ''}`;
          return (
            <td key={col.clave} className={`border-l p-0.5 text-center ${estilo?.celda ?? ''}`}>
              <span
                className="inline-block min-w-[2.8rem] rounded px-0.5 py-0.5 text-[9px] font-semibold tabular-nums ring-1 ring-emerald-200"
                style={{ backgroundColor: 'rgba(16, 185, 129, 0.2)', color: '#047857' }}
                title={tooltip}
              >
                {c.valor ?? '✓'}
              </span>
            </td>
          );
        }

        if (estado === 'vencido' && c?.valor) {
          const tooltip = `Venció sin registro · debió controlarse ~${c.valor}${c.ventanaTexto ? `\nVentana: ${c.ventanaTexto}` : ''}`;
          return (
            <td key={col.clave} className={`border-l p-0.5 text-center ${estilo?.celda ?? ''}`}>
              <span
                className="inline-block min-w-[2.8rem] rounded px-0.5 py-0.5 text-[9px] font-bold tabular-nums ring-1 ring-red-200"
                style={{ backgroundColor: 'rgba(254, 202, 202, 0.85)', color: '#B91C1C' }}
                title={tooltip}
              >
                {c.valor}
              </span>
            </td>
          );
        }

        if (estado === 'pendiente' && c?.valor) {
          const tooltip = `En ventana · ideal ~${c.valor}${c.ventanaTexto ? `\n${c.ventanaTexto}` : ''}`;
          return (
            <td key={col.clave} className={`border-l p-0.5 text-center ${estilo?.celda ?? ''}`}>
              <span
                className="inline-block min-w-[2.8rem] rounded px-0.5 py-0.5 text-[9px] font-semibold tabular-nums ring-1 ring-amber-200"
                style={{ backgroundColor: 'rgba(253, 230, 138, 0.7)', color: '#92400E' }}
                title={tooltip}
              >
                {c.valor}
              </span>
            </td>
          );
        }

        return (
          <td key={col.clave} className={`border-l p-0.5 text-center ${estilo?.celda ?? ''}`}>
            <span className="text-slate-200">·</span>
          </td>
        );
      })}
    </tr>
  );
}

function agruparColumnas(cols: ControlCredColumna[]) {
  const map = new Map<string, ControlCredColumna[]>();
  for (const c of cols) {
    if (!map.has(c.grupo)) map.set(c.grupo, []);
    map.get(c.grupo)!.push(c);
  }
  return Array.from(map.entries()).map(([grupo, colsGrupo]) => ({ grupo, cols: colsGrupo }));
}
