import { useEffect, useState } from 'react';
import { licenciasApi } from '../api/licenciasClient';
import type { LicenciaAcceso } from '../types';

export function LicenciaBanner() {
  const [info, setInfo] = useState<LicenciaAcceso | null>(null);

  useEffect(() => {
    licenciasApi.miRed().then(setInfo).catch(() => {});
  }, []);

  const mostrarRenovar =
    info?.esResponsablePago && !info.esGratis && (info.montoMensual ?? 0) > 0;

  if (!info?.mensajeBanner && !mostrarRenovar) return null;

  const cls =
    info?.nivelBanner === 'danger'
      ? 'border-red-300 bg-red-50 text-red-900'
      : info?.nivelBanner === 'warning'
        ? 'border-amber-300 bg-amber-50 text-amber-950'
        : 'border-blue-200 bg-blue-50 text-blue-900';

  return (
    <div className={`border-b px-3 py-2 text-[11px] ${cls}`} role="status">
      <div className="flex flex-wrap items-center gap-2">
        <div className="flex-1 min-w-0">
          <strong className="font-semibold">UGKUM INNOVA</strong>
          {info?.mensajeBanner && (
            <>
              <span className="mx-1">—</span>
              {info.mensajeBanner}
            </>
          )}
        </div>
        {mostrarRenovar && (
          <a
            href="/RenovarLicencia"
            className="shrink-0 rounded bg-slate-900 px-2 py-0.5 text-[10px] font-medium text-white no-underline hover:bg-slate-800"
          >
            Renovar licencia
          </a>
        )}
      </div>
    </div>
  );
}
