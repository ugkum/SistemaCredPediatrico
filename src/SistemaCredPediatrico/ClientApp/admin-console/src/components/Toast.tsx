interface Props {
  type: 'ok' | 'err';
  message: string;
}

export function Toast({ type, message }: Props) {
  return <div className={type === 'ok' ? 'cred-toast-ok' : 'cred-toast-err'}>{message}</div>;
}
