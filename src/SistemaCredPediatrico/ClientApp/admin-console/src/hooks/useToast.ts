import { useCallback, useState } from 'react';

export type ToastKind = 'ok' | 'err';

export interface ToastState {
  type: ToastKind;
  msg: string;
}

export function useToast(durationMs = 4000) {
  const [toast, setToast] = useState<ToastState | null>(null);

  const notify = useCallback(
    (msg: string, type: ToastKind = 'ok') => {
      setToast({ type, msg });
      window.setTimeout(() => setToast(null), durationMs);
    },
    [durationMs]
  );

  const dismiss = useCallback(() => setToast(null), []);

  return { toast, notify, dismiss };
}
