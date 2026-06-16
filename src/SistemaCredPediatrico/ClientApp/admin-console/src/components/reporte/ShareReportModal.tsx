import { useCallback, useRef, useState } from 'react';
import type { ReporteCompartir } from '../../types/reporteCompartir';
import {
  abrirWhatsAppTexto,
  compartirArchivoNativo,
  descargarBlob,
  elementoAImagenBlob,
  elementoAPdfBlob,
  formatearPeso,
  nombreImagenDesdePdf,
  reservarVentanaWhatsApp
} from '../../utils/pdfExport';
import { ReportDocument } from './ReportDocument';

type Props = {
  reporte: ReporteCompartir;
  onClose: () => void;
};

export function ShareReportModal({ reporte, onClose }: Props) {
  const docRef = useRef<HTMLDivElement>(null);
  const [generando, setGenerando] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [ultimoPeso, setUltimoPeso] = useState<string | null>(null);

  const generarPdf = useCallback(async () => {
    if (!docRef.current) throw new Error('No se pudo renderizar el reporte');
    return elementoAPdfBlob(docRef.current);
  }, []);

  const generarImagen = useCallback(async () => {
    if (!docRef.current) throw new Error('No se pudo renderizar el reporte');
    return elementoAImagenBlob(docRef.current);
  }, []);

  const descargar = async () => {
    setGenerando(true);
    setError(null);
    try {
      const blob = await generarPdf();
      setUltimoPeso(formatearPeso(blob.size));
      descargarBlob(blob, reporte.nombreArchivo);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Error al generar PDF');
    } finally {
      setGenerando(false);
    }
  };

  const descargarImagen = async () => {
    setGenerando(true);
    setError(null);
    try {
      const blob = await generarImagen();
      const nombre = nombreImagenDesdePdf(reporte.nombreArchivo);
      setUltimoPeso(formatearPeso(blob.size));
      descargarBlob(blob, nombre);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Error al generar imagen');
    } finally {
      setGenerando(false);
    }
  };

  const enviarWhatsApp = async () => {
    setGenerando(true);
    setError(null);
    const puedeNativo = !!(navigator.share && navigator.canShare);
    const ventanaWa = puedeNativo ? null : reservarVentanaWhatsApp();
    const nombreImagen = nombreImagenDesdePdf(reporte.nombreArchivo);

    try {
      const blob = await generarImagen();
      setUltimoPeso(formatearPeso(blob.size));
      const compartido = await compartirArchivoNativo(blob, nombreImagen);

      if (compartido) {
        ventanaWa?.close();
        return;
      }

      descargarBlob(blob, nombreImagen);
      abrirWhatsAppTexto(
        `${reporte.resumenWhatsApp}\n\nAdjunte la imagen descargada (${nombreImagen}, ${formatearPeso(blob.size)}).`,
        ventanaWa
      );
    } catch (e) {
      ventanaWa?.close();
      setError(e instanceof Error ? e.message : 'Error al compartir');
    } finally {
      setGenerando(false);
    }
  };

  return (
    <div
      className="fixed inset-0 z-[100] flex items-end justify-center bg-slate-900/50 p-2 sm:items-center sm:p-4"
      onClick={onClose}
    >
      <div
        className="flex max-h-[96vh] w-full max-w-3xl flex-col overflow-hidden rounded-xl bg-white shadow-2xl"
        onClick={(e) => e.stopPropagation()}
      >
        {/* Toolbar */}
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 bg-slate-50 px-4 py-3">
          <div>
            <p className="text-xs font-semibold text-slate-800">Vista previa del reporte</p>
            <p className="text-[10px] text-slate-500">{reporte.nombreArchivo}</p>
          </div>
          <div className="flex flex-wrap items-center gap-1.5">
            <button
              type="button"
              className="cred-btn-ghost text-[11px]"
              disabled={generando}
              onClick={onClose}
            >
              Cerrar
            </button>
            <button
              type="button"
              className="cred-btn-ghost text-[11px]"
              disabled={generando}
              onClick={descargarImagen}
            >
              <i className="fas fa-image mr-1 text-sky-600" aria-hidden />
              {generando ? 'Generando…' : 'Imagen'}
            </button>
            <button
              type="button"
              className="cred-btn-ghost text-[11px]"
              disabled={generando}
              onClick={descargar}
            >
              <i className="fas fa-file-pdf mr-1 text-red-600" aria-hidden />
              {generando ? 'Generando…' : 'PDF'}
            </button>
            <button
              type="button"
              className="cred-btn-whatsapp text-[11px]"
              disabled={generando}
              onClick={enviarWhatsApp}
            >
              <i className="fab fa-whatsapp mr-1" aria-hidden />
              {generando ? 'Generando…' : 'WhatsApp'}
            </button>
          </div>
        </div>

        {error ? (
          <p className="border-b border-red-100 bg-red-50 px-4 py-2 text-[11px] text-red-700">{error}</p>
        ) : null}

        <p className="border-b border-emerald-50 bg-emerald-50/60 px-4 py-2 text-[10px] text-emerald-800">
          <strong>WhatsApp</strong> envía una imagen JPG optimizada (liviana, se ve en el chat).{' '}
          <strong>PDF</strong> e <strong>Imagen</strong> para descargar o imprimir.
          {ultimoPeso ? <span className="ml-1 text-emerald-600">Último archivo: ~{ultimoPeso}</span> : null}
        </p>

        {/* Preview scroll */}
        <div className="cred-scroll flex-1 overflow-y-auto bg-slate-100 p-3 sm:p-4">
          <ReportDocument reporte={reporte} innerRef={docRef} />
        </div>
      </div>
    </div>
  );
}
