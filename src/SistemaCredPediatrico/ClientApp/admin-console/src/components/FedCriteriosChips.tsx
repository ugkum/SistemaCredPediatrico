import type { FedSi02Criterio } from '../types';

interface Props {
  criterios: FedSi02Criterio[];
  compact?: boolean;
}

export function FedCriteriosChips({ criterios, compact }: Props) {
  if (!criterios.length) return null;

  return (
    <div className={`flex flex-wrap gap-1 ${compact ? '' : 'mt-1'}`}>
      {criterios.map((c) => {
        const ok = c.cumple;
        const label = ok
          ? `${c.codigo}${c.fecha ? ` ${c.fecha.slice(5)}` : ''}`
          : `${c.codigo} ~${c.fechaEsperada ?? '?'}`;

        return (
          <span
            key={c.codigo}
            title={`${c.descripcion}${ok && c.fecha ? `\nRecibido: ${c.fecha}` : !ok && c.fechaEsperada ? `\nVentana esperada: ${c.fechaEsperada}` : ''}`}
            className={`rounded px-1 py-0.5 font-mono text-[9px] font-medium leading-tight ${
              ok
                ? 'bg-emerald-100 text-emerald-800 ring-1 ring-emerald-200'
                : 'bg-amber-100 text-amber-900 ring-1 ring-amber-300'
            }`}
          >
            {label}
          </span>
        );
      })}
    </div>
  );
}
