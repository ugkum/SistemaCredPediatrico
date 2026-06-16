import type { ReactNode } from 'react';

interface Tab<T extends string> {
  id: T;
  label: string;
}

interface Props<T extends string> {
  tabs: Tab<T>[];
  active: T;
  onChange: (id: T) => void;
  trailing?: ReactNode;
}

export function TabBar<T extends string>({ tabs, active, onChange, trailing }: Props<T>) {
  return (
    <div className="flex flex-wrap items-center justify-between gap-2">
      <nav className="cred-tabs flex-1">
        {tabs.map((t) => (
          <button
            key={t.id}
            type="button"
            className={active === t.id ? 'cred-tab-active' : 'cred-tab'}
            onClick={() => onChange(t.id)}
          >
            {t.label}
          </button>
        ))}
      </nav>
      {trailing && <div className="flex flex-wrap items-center gap-1 pb-1">{trailing}</div>}
    </div>
  );
}
