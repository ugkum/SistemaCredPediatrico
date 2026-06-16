import { useEffect, useRef, useState } from 'react';
import { AsyncProgressBar } from './AsyncProgressBar';

interface Props {
  title: string;
  detail: string;
  confirm: string;
  count?: number;
  variant?: 'danger' | 'outline';
  onAction: () => Promise<void>;
  disabled?: boolean;
}

export function DeleteAction({
  title,
  detail,
  confirm,
  count,
  variant = 'outline',
  onAction,
  disabled
}: Props) {
  const [running, setRunning] = useState(false);
  const [done, setDone] = useState(false);
  const [pct, setPct] = useState(0);
  const timer = useRef<ReturnType<typeof setInterval>>();

  useEffect(() => () => clearInterval(timer.current), []);

  const run = async () => {
    if (!window.confirm(confirm)) return;
    setRunning(true);
    setDone(false);
    setPct(12);
    timer.current = setInterval(() => {
      setPct((p) => (p >= 88 ? p : p + 6));
    }, 180);
    try {
      await onAction();
      setPct(100);
      setDone(true);
    } finally {
      clearInterval(timer.current);
      setTimeout(() => {
        setRunning(false);
        setDone(false);
        setPct(0);
      }, 700);
    }
  };

  const btnCls =
    variant === 'danger'
      ? 'cred-btn-danger text-xs px-3 py-1.5'
      : 'cred-btn-ghost text-xs px-3 py-1.5 border-red-100 text-red-700 hover:bg-red-50';

  return (
    <div
      className={`rounded-md border px-3 py-2 transition ${
        running ? 'border-red-200 bg-red-50/50' : 'border-slate-100 bg-slate-50/30'
      }`}
    >
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="min-w-0 flex-1">
          <p className="text-xs font-medium text-slate-800">{title}</p>
          <p className="text-[11px] text-slate-500">
            {detail}
            {count !== undefined && (
              <span className="ml-1 tabular-nums text-slate-400">({count.toLocaleString('es-PE')} registros)</span>
            )}
          </p>
        </div>
        <button type="button" className={btnCls} disabled={disabled || running} onClick={run}>
          {running ? 'Eliminando…' : 'Eliminar'}
        </button>
      </div>
      <AsyncProgressBar
        label={`Eliminando: ${title.toLowerCase()}…`}
        pct={pct}
        active={running}
        done={done}
        tone="danger"
      />
    </div>
  );
}
