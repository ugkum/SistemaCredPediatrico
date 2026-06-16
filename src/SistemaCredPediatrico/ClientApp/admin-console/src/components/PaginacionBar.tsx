interface Props {
  pagina: number;
  total: number;
  tamano: number;
  onChange: (pagina: number) => void;
}

export function PaginacionBar({ pagina, total, tamano, onChange }: Props) {
  const totalPaginas = Math.max(1, Math.ceil(total / tamano));
  if (total === 0) return null;

  return (
    <div className="flex flex-wrap items-center justify-between gap-2 text-[11px] text-slate-500">
      <span>
        {total.toLocaleString('es-PE')} registro{total !== 1 ? 's' : ''} — página {pagina} de {totalPaginas}
      </span>
      <div className="flex gap-1">
        <button
          type="button"
          className="cred-btn-ghost text-xs"
          disabled={pagina <= 1}
          onClick={() => onChange(Math.max(1, pagina - 1))}
        >
          Anterior
        </button>
        <button
          type="button"
          className="cred-btn-ghost text-xs"
          disabled={pagina >= totalPaginas}
          onClick={() => onChange(pagina + 1)}
        >
          Siguiente
        </button>
      </div>
    </div>
  );
}
