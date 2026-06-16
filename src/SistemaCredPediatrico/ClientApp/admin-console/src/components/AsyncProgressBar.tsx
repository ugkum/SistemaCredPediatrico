interface Props {
  label: string;
  pct: number;
  active: boolean;
  done?: boolean;
  tone?: 'danger' | 'primary';
}

export function AsyncProgressBar({ label, pct, active, done, tone = 'danger' }: Props) {
  if (!active && !done) return null;

  const bar = tone === 'danger' ? 'bg-red-500' : 'bg-minsa-green';

  return (
    <div className="mt-1.5 space-y-0.5">
      <div className="flex justify-between gap-2 text-[10px] text-slate-500">
        <span className="truncate">{done ? 'Completado' : label}</span>
        <span className="tabular-nums">{done ? 100 : pct}%</span>
      </div>
      <div className="h-1 overflow-hidden rounded-full bg-slate-200">
        <div
          className={`h-full rounded-full transition-all duration-300 ${bar} ${active && !done ? 'animate-pulse' : ''}`}
          style={{ width: `${done ? 100 : pct}%` }}
        />
      </div>
    </div>
  );
}
