import { useEffect, useState, type ReactNode } from 'react';
import { licenciasApi } from '../api/licenciasClient';
import type { AppPage } from '../App';
import type { LicenciaAcceso } from '../types';

type Props = {
  page: AppPage;
  children: ReactNode;
};

/** Redirige JefeRed a pantalla de pago cuando la licencia venció (estilo Betano). */
export function LicenciaGate({ page, children }: Props) {
  const [licencia, setLicencia] = useState<LicenciaAcceso | null>(null);
  const [checked, setChecked] = useState(false);

  useEffect(() => {
    if (page === 'renovar-licencia') {
      setChecked(true);
      return;
    }
    licenciasApi
      .miRed()
      .then((l) => {
        setLicencia(l);
        if (l.requiereRenovacion) {
          window.location.href = '/RenovarLicencia';
        }
      })
      .catch(() => {})
      .finally(() => setChecked(true));
  }, [page]);

  if (page === 'renovar-licencia') return <>{children}</>;

  if (!checked) return null;

  if (licencia && !licencia.puedeAcceder && !licencia.requiereRenovacion) {
    return (
      <div className="mx-auto max-w-md rounded-lg border border-red-200 bg-red-50 p-6 text-center text-sm text-red-900">
        <p className="font-semibold">Licencia no vigente</p>
        <p className="mt-2">{licencia.mensajeBloqueo}</p>
        <p className="mt-2 text-xs text-red-700">Contacte al Jefe de Red de su red.</p>
      </div>
    );
  }

  return <>{children}</>;
}
