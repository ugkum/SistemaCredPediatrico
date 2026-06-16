import { useState } from 'react';

interface Props {
  label: string;
  confirm: string;
  variant?: 'danger' | 'ghost' | 'link';
  onAction: () => Promise<void>;
}

export function ConfirmAction({ label, confirm, variant = 'ghost', onAction }: Props) {
  const [loading, setLoading] = useState(false);

  const run = async () => {
    if (!window.confirm(confirm)) return;
    setLoading(true);
    try {
      await onAction();
    } finally {
      setLoading(false);
    }
  };

  if (variant === 'link') {
    return (
      <button type="button" className="cred-btn-link" disabled={loading} onClick={run}>
        {loading ? '…' : label}
      </button>
    );
  }

  const cls = variant === 'danger' ? 'cred-btn-danger' : 'cred-btn-ghost';
  return (
    <button type="button" className={cls} disabled={loading} onClick={run}>
      {loading ? '…' : label}
    </button>
  );
}
