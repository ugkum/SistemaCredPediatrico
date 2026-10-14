import { useCallback, useEffect, useState } from 'react';
import { consultaAtencionesApi, type ConsultaAtencionesFiltros } from '../api/consultaAtencionesClient';
import { Toast } from '../components/Toast';
import type { ConsultaAtencionFila, ConsultaAtencionesContexto, ConsultaAtencionesResultado } from '../types';

function fmtNum(v?: number) {
  if (v == null || Number.isNaN(v)) return '—';
  return v.toLocaleString('es-PE', { maximumFractionDigits: 2 });
}

const columnasExport = [
  ['numeroOrden', '#'],
  ['fechaAtencionTexto', 'Fecha'],
  ['dni', 'DNI'],
  ['nombreCompleto', 'Nombre'],
  ['poblacion', 'Poblacion'],
  ['modulo', 'Modulo'],
  ['codigoItem', 'Codigo'],
  ['valorLab', 'LAB'],
  ['descripcionItem', 'Descripcion'],
  ['ipress', 'IPRESS'],
  ['microRed', 'Microred'],
  ['talla', 'Talla'],
  ['peso', 'Peso'],
  ['hemoglobina', 'Hb'],
  ['edadAtencion', 'Edad atencion'],
  ['fechaResultadoHb', 'Fecha Hb']
] as const;

function valorExport(row: ConsultaAtencionFila, key: (typeof columnasExport)[number][0]) {
  const value = row[key];
  if (typeof value === 'number') return fmtNum(value);
  return value ?? '';
}

function descargarBlob(blob: Blob, nombre: string) {
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = nombre;
  a.click();
  URL.revokeObjectURL(url);
}

function nombreArchivo(base: string) {
  const stamp = new Date().toISOString().slice(0, 19).replace(/[-:T]/g, '');
  return `${base}-${stamp}`;
}

function escapeHtml(value: string) {
  return value.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
}

function exportarExcel(items: ConsultaAtencionFila[]) {
  const filas = items
    .map((row) =>
      `<tr>${columnasExport
        .map(([key]) => `<td>${escapeHtml(String(valorExport(row, key)))}</td>`)
        .join('')}</tr>`
    )
    .join('');

  const html = `<!doctype html><html><head><meta charset="utf-8" /></head><body><table><thead><tr>${columnasExport
    .map(([, label]) => `<th>${label}</th>`)
    .join('')}</tr></thead><tbody>${filas}</tbody></table></body></html>`;

  descargarBlob(
    new Blob(['\ufeff', html], { type: 'application/vnd.ms-excel;charset=utf-8' }),
    `${nombreArchivo('consulta-atenciones')}.xls`
  );
}

function exportarPdf(items: ConsultaAtencionFila[], alcance?: string) {
  const filas = items
    .map((row) =>
      `<tr>${columnasExport
        .map(([key]) => `<td>${escapeHtml(String(valorExport(row, key)))}</td>`)
        .join('')}</tr>`
    )
    .join('');

  const html = `<!doctype html>
<html>
<head>
  <meta charset="utf-8" />
  <title>Consulta de atenciones</title>
  <style>
    body{font-family:Arial,sans-serif;color:#0f172a;margin:24px}
    h1{font-size:18px;margin:0 0 4px}
    p{font-size:11px;color:#475569;margin:0 0 14px}
    table{border-collapse:collapse;width:100%;font-size:9px}
    th,td{border:1px solid #cbd5e1;padding:4px;vertical-align:top}
    th{background:#f1f5f9;text-align:left}
    tr:nth-child(even){background:#f8fafc}
    @media print{@page{size:landscape;margin:10mm} body{margin:0}}
  </style>
</head>
<body>
  <h1>Consulta de atenciones</h1>
  <p>Orden: atenciones actuales a antiguas. Alcance: ${escapeHtml(alcance || 'No especificado')} - Total: ${items.length.toLocaleString('es-PE')}</p>
  <table>
    <thead><tr>${columnasExport.map(([, label]) => `<th>${label}</th>`).join('')}</tr></thead>
    <tbody>${filas}</tbody>
  </table>
</body>
</html>`;

  const win = window.open('', '_blank');
  if (!win) return;
  win.document.open();
  win.document.write(html);
  win.document.close();
  win.focus();
  setTimeout(() => win.print(), 250);
}

export function ConsultaAtencionesConsole() {
  const [ctx, setCtx] = useState<ConsultaAtencionesContexto | null>(null);
  const [resultado, setResultado] = useState<ConsultaAtencionesResultado | null>(null);
  const [loading, setLoading] = useState(false);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);

  const [draft, setDraft] = useState<ConsultaAtencionesFiltros>({
    dni: '',
    apellido: ''
  });

  const notify = (msg: string, type: 'ok' | 'err' = 'ok') => {
    setToast({ type, msg });
    setTimeout(() => setToast(null), 5000);
  };

  useEffect(() => {
    consultaAtencionesApi.contexto(draft.filtroMicro).then(setCtx).catch(() => {});
  }, [draft.filtroMicro]);

  const buscar = useCallback(async (filtros: ConsultaAtencionesFiltros) => {
    if (!filtros.dni?.trim() && !filtros.apellido?.trim()) {
      notify('Indique DNI o apellidos para buscar', 'err');
      return;
    }
    setLoading(true);
    try {
      const res = await consultaAtencionesApi.buscar(filtros);
      setResultado(res);
      if (res.total === 0) notify('Sin atenciones registradas para ese paciente', 'err');
      else if (res.truncado)
        notify(`Se muestran ${res.maxResultados.toLocaleString('es-PE')} atenciones — refine DNI o apellidos`);
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error al buscar', 'err');
      setResultado(null);
    } finally {
      setLoading(false);
    }
  }, []);

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <div>
          <p className="text-xs font-medium text-slate-800">Consulta total de atenciones por paciente</p>
          <p className="mt-0.5 text-[11px] text-slate-500">
            Busque por DNI o apellidos y obtenga <strong>todas</strong> las atenciones del nominal HIS, ordenadas
            cronológicamente. Alcance: {ctx?.alcanceTexto ?? '…'}
          </p>
          <p className="mt-1 text-[10px] text-slate-400">
            Si no hay resultados, confirme que importó el <strong>maestro de pacientes</strong> HIS (mismo Id_Paciente
            que el nominal).
          </p>
        </div>
      </div>

      <div className="cred-panel cred-panel-pad space-y-3">
        <div className="flex flex-wrap items-end gap-2">
          <label className="flex min-w-[9rem] flex-col gap-0.5">
            <span className="text-[10px] font-medium uppercase tracking-wide text-slate-400">DNI</span>
            <input
              type="search"
              placeholder="Ej. 72345678"
              className="rounded border border-slate-200 px-2 py-1 text-xs"
              value={draft.dni ?? ''}
              onKeyDown={(e) => e.key === 'Enter' && (e.preventDefault(), buscar(draft))}
              onChange={(e) => setDraft((d) => ({ ...d, dni: e.target.value }))}
            />
          </label>

          <label className="flex min-w-[12rem] flex-1 flex-col gap-0.5">
            <span className="text-[10px] font-medium uppercase tracking-wide text-slate-400">
              Apellidos o nombres
            </span>
            <input
              type="search"
              placeholder="Apellido paterno, materno o nombres"
              className="rounded border border-slate-200 px-2 py-1 text-xs"
              value={draft.apellido ?? ''}
              onKeyDown={(e) => e.key === 'Enter' && (e.preventDefault(), buscar(draft))}
              onChange={(e) => setDraft((d) => ({ ...d, apellido: e.target.value }))}
            />
          </label>

          <div className="cred-filter-actions">
            <button
              type="button"
              className="cred-btn-primary text-xs"
              disabled={loading}
              onClick={() => buscar(draft)}
            >
              {loading ? 'Buscando…' : 'Buscar'}
            </button>
          </div>
        </div>

        <p className="text-[10px] text-slate-400">
          Use DNI para un solo paciente o apellidos para listar coincidencias. Resultado: historial completo con talla,
          peso, Hb, IPRESS y edad en cada atención.
        </p>

        {resultado && (
          <div className="flex flex-wrap items-center justify-between gap-2">
            <p className="text-[11px] text-slate-600">
              <strong className="tabular-nums">{resultado.total.toLocaleString('es-PE')}</strong> atenciones de actual a antiguo
              {resultado.truncado && (
                <span className="ml-1 text-amber-700">
                  (max. {resultado.maxResultados.toLocaleString('es-PE')} - use DNI exacto)
                </span>
              )}
            </p>
            {resultado.items.length > 0 && (
              <div className="flex flex-wrap items-center gap-1.5">
                <button
                  type="button"
                  className="cred-btn cred-btn-ghost text-[11px]"
                  onClick={() => exportarExcel(resultado.items)}
                >
                  <i className="fas fa-file-excel mr-1 text-emerald-700" />
                  Excel
                </button>
                <button
                  type="button"
                  className="cred-btn cred-btn-ghost text-[11px]"
                  onClick={() => exportarPdf(resultado.items, ctx?.alcanceTexto)}
                >
                  <i className="fas fa-file-pdf mr-1 text-red-700" />
                  PDF
                </button>
              </div>
            )}
          </div>
        )}
      </div>

      {resultado && resultado.items.length > 0 && (
        <div className="cred-panel cred-panel-pad overflow-x-auto">
          <table className="cred-table w-full min-w-[980px] text-[11px]">
            <thead>
              <tr>
                <th>#</th>
                <th>Fecha</th>
                <th>DNI</th>
                <th>Nombre</th>
                <th>Población</th>
                <th>Módulo</th>
                <th>Código / LAB</th>
                <th>IPRESS</th>
                <th>Microred</th>
                <th>Talla</th>
                <th>Peso</th>
                <th>Hb</th>
                <th>Edad atención</th>
                <th>Fecha Hb</th>
              </tr>
            </thead>
            <tbody>
              {resultado.items.map((r) => (
                <tr key={`${r.numeroOrden}-${r.fechaAtencion}-${r.codigoItem}`}>
                  <td className="tabular-nums text-slate-400">{r.numeroOrden}</td>
                  <td className="whitespace-nowrap tabular-nums">{r.fechaAtencionTexto}</td>
                  <td className="tabular-nums">{r.dni || '—'}</td>
                  <td>{r.nombreCompleto || '—'}</td>
                  <td>
                    <span
                      className={
                        r.poblacion === 'Gestante'
                          ? 'cred-chip-warn'
                          : r.poblacion === 'Niño CRED'
                            ? 'cred-chip-ok'
                            : ''
                      }
                    >
                      {r.poblacion}
                    </span>
                  </td>
                  <td>{r.modulo}</td>
                  <td>
                    <span className="font-mono text-[10px]">{r.codigoItem}</span>
                    {r.valorLab && <span className="ml-1 text-slate-500">LAB {r.valorLab}</span>}
                    {r.descripcionItem && (
                      <div className="text-[10px] text-slate-400">{r.descripcionItem}</div>
                    )}
                  </td>
                  <td>{r.ipress || '—'}</td>
                  <td>{r.microRed || '—'}</td>
                  <td className="tabular-nums">{fmtNum(r.talla)}</td>
                  <td className="tabular-nums">{fmtNum(r.peso)}</td>
                  <td className="tabular-nums">{fmtNum(r.hemoglobina)}</td>
                  <td>{r.edadAtencion || '—'}</td>
                  <td className="tabular-nums">{r.fechaResultadoHb ?? '—'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}


