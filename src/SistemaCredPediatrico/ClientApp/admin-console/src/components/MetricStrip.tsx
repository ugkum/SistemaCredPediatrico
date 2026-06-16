interface Metric {
  label: string;
  value: string | number;
}

interface Props {
  items: Metric[];
}

export function MetricStrip({ items }: Props) {
  return (
    <div className="grid grid-cols-2 gap-1.5 sm:grid-cols-4 lg:grid-cols-6">
      {items.map((m) => (
        <div key={m.label} className="cred-metric">
          <span className="cred-metric-val">{m.value}</span>
          <span className="cred-metric-lbl">{m.label}</span>
        </div>
      ))}
    </div>
  );
}
