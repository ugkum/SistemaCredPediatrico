import { useEffect, useRef, useState } from 'react';
import type { ReporteCompartir } from '../types/reporteCompartir';
import { ShareReportModal } from './reporte/ShareReportModal';

export type WhatsAppShareOption = {
  id: string;
  label: string;
  getReport: () => ReporteCompartir;
  disabled?: boolean;
};

type Props = {
  options: WhatsAppShareOption[];
  label?: string;
  disabled?: boolean;
  compact?: boolean;
};

export function WhatsAppShareMenu({ options, label = 'Compartir', disabled, compact }: Props) {
  const [open, setOpen] = useState(false);
  const [reporteActivo, setReporteActivo] = useState<ReporteCompartir | null>(null);
  const ref = useRef<HTMLDivElement>(null);

  const activas = options.filter((o) => !o.disabled);
  const soloUna = activas.length === 1;

  useEffect(() => {
    if (!open) return;
    const close = (e: MouseEvent) => {
      if (ref.current && !ref.current.contains(e.target as Node)) setOpen(false);
    };
    document.addEventListener('mousedown', close);
    return () => document.removeEventListener('mousedown', close);
  }, [open]);

  const abrirReporte = (opt: WhatsAppShareOption) => {
    setOpen(false);
    setReporteActivo(opt.getReport());
  };

  if (!activas.length || disabled) {
    return (
      <button type="button" className="cred-btn-whatsapp opacity-50" disabled title="Sin datos para compartir">
        <i className="fab fa-whatsapp" aria-hidden />
        {!compact && <span className="ml-1">{label}</span>}
      </button>
    );
  }

  const botonPrincipal = (
    <button
      type="button"
      className="cred-btn-whatsapp"
      title="Generar reporte PDF y compartir"
      onClick={() => (soloUna ? abrirReporte(activas[0]) : setOpen((v) => !v))}
    >
      <i className="fab fa-whatsapp" aria-hidden />
      {!compact && <span className="ml-1">{label}</span>}
      {!soloUna && <i className="fas fa-chevron-down ml-1 text-[9px] opacity-80" aria-hidden />}
    </button>
  );

  return (
    <>
      {soloUna ? (
        botonPrincipal
      ) : (
        <div className="relative inline-block" ref={ref}>
          {botonPrincipal}
          {open && (
            <div className="absolute right-0 z-30 mt-1 min-w-[220px] rounded-md border border-slate-200 bg-white py-1 shadow-lg">
              <p className="px-2.5 py-1 text-[9px] font-medium uppercase tracking-wide text-slate-400">
                Reporte PDF
              </p>
              {activas.map((opt) => (
                <button
                  key={opt.id}
                  type="button"
                  className="block w-full px-2.5 py-1.5 text-left text-[11px] text-slate-700 hover:bg-emerald-50"
                  onClick={() => abrirReporte(opt)}
                >
                  {opt.label}
                </button>
              ))}
            </div>
          )}
        </div>
      )}

      {reporteActivo && (
        <ShareReportModal reporte={reporteActivo} onClose={() => setReporteActivo(null)} />
      )}
    </>
  );
}
