import { Fragment, useMemo, useState } from 'react';
import type { HistorialItem } from '../types';

function estadoBadge(estado: string) {
  const ok = estado === 'Completado';
  const err = estado === 'Error';
  const cls = ok
    ? 'bg-emerald-50 text-emerald-700'
    : err
      ? 'bg-red-50 text-red-700'
      : 'bg-amber-50 text-amber-700';
  const txt = ok ? 'OK' : err ? 'Error' : estado;
  return <span className={`rounded px-1 py-px text-[10px] font-medium ${cls}`}>{txt}</span>;
}

function tipoCorto(tipo?: string) {
  if (!tipo) return '—';
  return tipo.replace('Maestro', 'M.').replace('Nominal', 'Nom.');
}

function fmtFecha(iso?: string) {
  if (!iso) return '—';
  return new Date(iso).toLocaleString('es-PE', {
    day: '2-digit',
    month: '2-digit',
    year: '2-digit',
    hour: '2-digit',
    minute: '2-digit'
  });
}

interface Props {
  items: HistorialItem[];
  maxHeight?: string;
  searchable?: boolean;
  /** Muestra columna Nom. en lugar de Pac./Ctrl. para cargas nominal */
  variant?: 'default' | 'nominal';
}

export function HistorialTable({ items, maxHeight = 'min(52vh, 420px)', searchable = false, variant = 'default' }: Props) {
  const [q, setQ] = useState('');
  const [expandedId, setExpandedId] = useState<number | null>(null);

  const filtered = useMemo(() => {
    if (!q.trim()) return items;
    const term = q.trim().toLowerCase();
    return items.filter(
      (h) =>
        String(h.idImportacion).includes(term) ||
        h.tipoCarga?.toLowerCase().includes(term) ||
        h.estado.toLowerCase().includes(term) ||
        h.mensajeError?.toLowerCase().includes(term)
    );
  }, [items, q]);

  return (
    <div className="cred-panel flex flex-col overflow-hidden">
      {searchable && (
        <div className="border-b border-slate-100 px-2 py-1.5">
          <input
            type="search"
            placeholder="Buscar #, tipo, estado…"
            className="w-full rounded border border-slate-200 px-2 py-1 text-[11px]"
            value={q}
            onChange={(e) => setQ(e.target.value)}
          />
        </div>
      )}
      <div className="cred-scroll flex-1" style={{ maxHeight }}>
        <table className="cred-table cred-table-dense">
          <thead>
            <tr>
              <th>#</th>
              <th>Tipo</th>
              <th>Estado</th>
              {variant === 'nominal' ? (
                <>
                  <th>Nom.</th>
                  <th>Filas</th>
                </>
              ) : (
                <>
                  <th>Pac.</th>
                  <th>Ctrl.</th>
                </>
              )}
              <th>%</th>
              <th>Fecha</th>
            </tr>
          </thead>
          <tbody>
            {filtered.length === 0 && (
              <tr>
                <td colSpan={7} className="py-8 text-center text-slate-400">
                  {items.length === 0 ? 'Sin registros' : 'Sin coincidencias'}
                </td>
              </tr>
            )}
            {filtered.map((h) => {
              const hasError = h.estado === 'Error' && !!h.mensajeError;
              const expanded = expandedId === h.idImportacion;
              return (
                <Fragment key={h.idImportacion}>
                  <tr
                    className={hasError ? 'cursor-pointer hover:bg-red-50/30' : undefined}
                    onClick={() => hasError && setExpandedId(expanded ? null : h.idImportacion)}
                  >
                    <td>
                      <a
                        href={`/Importacion/Detalle/${h.idImportacion}`}
                        className="font-medium text-minsa-green hover:underline"
                        onClick={(e) => e.stopPropagation()}
                      >
                        {h.idImportacion}
                      </a>
                    </td>
                    <td title={h.tipoCarga}>{tipoCorto(h.tipoCarga)}</td>
                    <td>{estadoBadge(h.estado)}</td>
                    {variant === 'nominal' ? (
                      <>
                        <td className="tabular-nums text-slate-500">{h.nominalCargado ?? '—'}</td>
                        <td className="tabular-nums text-slate-500">{h.filasProcesadas ?? '—'}</td>
                      </>
                    ) : (
                      <>
                        <td className="tabular-nums text-slate-500">{h.pacientesProcesados ?? '—'}</td>
                        <td className="tabular-nums text-slate-500">{h.controlesProcesados ?? '—'}</td>
                      </>
                    )}
                    <td className="tabular-nums">{h.progresoPorcentaje}</td>
                    <td className="text-slate-400">{fmtFecha(h.fechaInicio)}</td>
                  </tr>
                  {hasError && expanded && (
                    <tr className="bg-red-50/50">
                      <td colSpan={7} className="py-2 text-[10px] text-red-700">
                        {h.mensajeError}
                      </td>
                    </tr>
                  )}
                </Fragment>
              );
            })}
          </tbody>
        </table>
      </div>
    </div>
  );
}
