import type { ReactNode } from 'react';

interface Props {
  main: ReactNode;
  side: ReactNode;
  sideTitle?: string;
}

export function SplitPanel({ main, side, sideTitle = 'Historial reciente' }: Props) {
  return (
    <div className="cred-split">
      <div className="cred-split-col min-w-0">{main}</div>
      <aside className="cred-split-col cred-split-side min-w-0">
        <p className="cred-split-side-title">{sideTitle}</p>
        {side}
      </aside>
    </div>
  );
}
