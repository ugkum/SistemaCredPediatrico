import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  ComposedChart,
  LabelList,
  Line,
  LineChart,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis
} from 'recharts';
import type { DashboardGraficoPunto } from '../types';

const PALETTE = ['#1B5E20', '#2e7d32', '#4e73df', '#6b7c8f', '#9a7b3a', '#e74a3b'];

const tipStyle = {
  fontSize: 11,
  borderRadius: 4,
  border: '1px solid #e2e8f0'
};

export function ChartLine({ data, dual }: { data: DashboardGraficoPunto[]; dual?: boolean }) {
  if (!data.length) return <EmptyChart />;
  return (
    <ResponsiveContainer width="100%" height={140}>
      <LineChart data={data} margin={{ top: 4, right: 4, left: -20, bottom: 0 }}>
        <CartesianGrid strokeDasharray="3 3" stroke="#f1f5f9" />
        <XAxis dataKey="label" tick={{ fontSize: 10 }} />
        <YAxis tick={{ fontSize: 10 }} width={28} />
        <Tooltip contentStyle={tipStyle} />
        <Line type="monotone" dataKey="valor" name="Controles" stroke="#1B5E20" strokeWidth={2} dot={{ r: 2 }} />
        {dual && (
          <Line type="monotone" dataKey="valor2" name="Pacientes" stroke="#4e73df" strokeWidth={1.5} dot={{ r: 2 }} />
        )}
      </LineChart>
    </ResponsiveContainer>
  );
}

export function ChartBar({ data, horizontal }: { data: DashboardGraficoPunto[]; horizontal?: boolean }) {
  if (!data.length) return <EmptyChart />;
  return (
    <ResponsiveContainer width="100%" height={horizontal ? 100 : 140}>
      <BarChart
        data={data}
        layout={horizontal ? 'vertical' : 'horizontal'}
        margin={{ top: 4, right: 4, left: horizontal ? 4 : -20, bottom: 0 }}
      >
        <CartesianGrid strokeDasharray="3 3" stroke="#f1f5f9" />
        {horizontal ? (
          <>
            <XAxis type="number" tick={{ fontSize: 10 }} />
            <YAxis type="category" dataKey="label" tick={{ fontSize: 10 }} width={72} />
          </>
        ) : (
          <>
            <XAxis dataKey="label" tick={{ fontSize: 10 }} />
            <YAxis tick={{ fontSize: 10 }} width={28} />
          </>
        )}
        <Tooltip contentStyle={tipStyle} />
        <Bar dataKey="valor" name="Cantidad" radius={[3, 3, 0, 0]}>
          {data.map((_, i) => (
            <Cell key={i} fill={PALETTE[i % PALETTE.length]} />
          ))}
        </Bar>
      </BarChart>
    </ResponsiveContainer>
  );
}

export function ChartDonut({
  data,
  showLabels,
  sliceLabels
}: {
  data: DashboardGraficoPunto[];
  showLabels?: boolean;
  /** Muestra nombre + valor en cada porción (donuts de resumen) */
  sliceLabels?: boolean;
}) {
  if (!data.length) return <EmptyChart />;
  const total = data.reduce((s, d) => s + d.valor, 0);
  return (
    <ResponsiveContainer width="100%" height={140}>
      <PieChart>
        <Pie
          data={data}
          dataKey="valor"
          nameKey="label"
          cx="50%"
          cy="50%"
          innerRadius={36}
          outerRadius={56}
          paddingAngle={2}
          label={
            showLabels
              ? (props) => {
                  const pct = total > 0 ? Math.round((props.value / total) * 100) : 0;
                  if (pct < 8) return null;
                  if (sliceLabels) return `${props.name}\n${props.value}`;
                  return `${pct}%`;
                }
              : undefined
          }
          labelLine={showLabels}
        >
          {data.map((_, i) => (
            <Cell key={i} fill={PALETTE[i % PALETTE.length]} />
          ))}
        </Pie>
        <Tooltip contentStyle={tipStyle} />
      </PieChart>
    </ResponsiveContainer>
  );
}

function EmptyChart() {
  return <div className="flex h-[140px] items-center justify-center text-[11px] text-slate-400">Sin datos</div>;
}

export interface ComboPctPunto {
  label: string;
  meta: number;
  logro: number;
  pct: number;
}

export function ChartComboPct({
  data,
  height = 160,
  showLabels = true,
  metaName = 'Captadas',
  logroName = 'Logro'
}: {
  data: ComboPctPunto[];
  height?: number;
  showLabels?: boolean;
  metaName?: string;
  logroName?: string;
}) {
  if (!data.length) return <EmptyChart />;
  const etiquetasBarra = showLabels && data.length <= 12;
  const etiquetasPct = showLabels;
  return (
    <ResponsiveContainer width="100%" height={height}>
      <ComposedChart
        data={data}
        margin={{ top: etiquetasPct ? 22 : 8, right: 8, left: -16, bottom: 0 }}
      >
        <CartesianGrid strokeDasharray="3 3" stroke="#f1f5f9" />
        <XAxis
          dataKey="label"
          tick={{ fontSize: 10 }}
          interval={0}
          angle={data.length > 8 ? -35 : 0}
          textAnchor={data.length > 8 ? 'end' : 'middle'}
          height={data.length > 8 ? 48 : 24}
        />
        <YAxis yAxisId="left" tick={{ fontSize: 10 }} width={32} />
        <YAxis yAxisId="right" orientation="right" domain={[0, 100]} tick={{ fontSize: 10 }} width={28} unit="%" />
        <Tooltip contentStyle={tipStyle} formatter={(v: number, name: string) => (name === '%' ? `${v}%` : v)} />
        <Bar yAxisId="left" dataKey="meta" name={metaName} fill="#93c5fd" radius={[2, 2, 0, 0]} maxBarSize={28}>
          {etiquetasBarra && (
            <LabelList dataKey="meta" position="top" style={{ fontSize: 9, fill: '#64748b' }} />
          )}
        </Bar>
        <Bar yAxisId="left" dataKey="logro" name={logroName} fill="#4c1d95" radius={[2, 2, 0, 0]} maxBarSize={28}>
          {etiquetasBarra && (
            <LabelList dataKey="logro" position="top" style={{ fontSize: 9, fill: '#4c1d95', fontWeight: 600 }} />
          )}
        </Bar>
        <Line
          yAxisId="right"
          type="monotone"
          dataKey="pct"
          name="%"
          stroke="#db2777"
          strokeWidth={2}
          dot={{ r: 3, fill: '#db2777' }}
        >
          {etiquetasPct && (
            <LabelList
              dataKey="pct"
              position="top"
              offset={8}
              formatter={(v: number) => `${v}%`}
              style={{ fontSize: 9, fill: '#db2777', fontWeight: 700 }}
            />
          )}
        </Line>
      </ComposedChart>
    </ResponsiveContainer>
  );
}
