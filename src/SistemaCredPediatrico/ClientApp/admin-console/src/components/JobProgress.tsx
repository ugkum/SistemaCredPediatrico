interface Props {
  fase?: string;
  pct: number;
  error?: string;
  active?: boolean;
  color?: 'green' | 'blue' | 'teal' | 'amber';
  compact?: boolean;
}

const barColors = {
  green: 'bg-cred-ok',
  blue: 'bg-cred-info',
  teal: 'bg-teal-500',
  amber: 'bg-cred-warn'
};

export function JobProgress({ fase, pct, error, active, color = 'green', compact }: Props) {
  if (!active && !error) return null;

  if (error) {
    return <p className="text-[11px] text-red-600">{error}</p>;
  }

  return (
    <div className={compact ? 'space-y-0.5' : 'space-y-1'}>
      <div className="flex items-center justify-between gap-2 text-[10px] text-slate-500">
        <span className="truncate">{fase ?? 'Procesando…'}</span>
        <span className="tabular-nums">{pct}%</span>
      </div>
      <div className="h-1 overflow-hidden rounded-full bg-slate-200">
        <div
          className={`h-full rounded-full transition-all duration-500 ${barColors[color]}`}
          style={{ width: `${Math.min(100, pct)}%` }}
        />
      </div>
    </div>
  );
}
