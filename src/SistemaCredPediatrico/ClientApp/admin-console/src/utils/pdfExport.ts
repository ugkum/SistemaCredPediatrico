type CapturaOpts = {
  scale?: number;
  jpegQuality?: number;
};

async function capturarCanvas(element: HTMLElement, opts: CapturaOpts = {}) {
  const { default: html2canvas } = await import('html2canvas');
  const altura = element.scrollHeight;
  const scale =
    opts.scale ?? (altura > 5000 ? 1.15 : altura > 3200 ? 1.3 : altura > 2000 ? 1.4 : 1.5);

  return html2canvas(element, {
    scale,
    useCORS: true,
    logging: false,
    backgroundColor: '#ffffff',
    windowWidth: element.scrollWidth,
    windowHeight: element.scrollHeight
  });
}

function canvasAJpegBlob(canvas: HTMLCanvasElement, quality: number): Promise<Blob> {
  return new Promise((resolve, reject) => {
    canvas.toBlob(
      (blob) => (blob ? resolve(blob) : reject(new Error('No se pudo generar la imagen'))),
      'image/jpeg',
      quality
    );
  });
}

/** Imagen JPEG optimizada — ideal para WhatsApp (liviana, vista previa en el chat). */
export async function elementoAImagenBlob(
  element: HTMLElement,
  opts: CapturaOpts = {}
): Promise<Blob> {
  const quality = opts.jpegQuality ?? 0.84;
  const canvas = await capturarCanvas(element, opts);
  return canvasAJpegBlob(canvas, quality);
}

/** PDF con JPEG interno — mucho más liviano que PNG embebido. */
export async function elementoAPdfBlob(element: HTMLElement): Promise<Blob> {
  const [{ jsPDF }] = await Promise.all([import('jspdf')]);
  const canvas = await capturarCanvas(element, { jpegQuality: 0.88 });
  const imgData = canvas.toDataURL('image/jpeg', 0.88);

  const pdf = new jsPDF('p', 'mm', 'a4');
  const pageWidth = pdf.internal.pageSize.getWidth();
  const pageHeight = pdf.internal.pageSize.getHeight();
  const imgWidth = pageWidth;
  const imgHeight = (canvas.height * imgWidth) / canvas.width;

  let heightLeft = imgHeight;
  let position = 0;

  pdf.addImage(imgData, 'JPEG', 0, position, imgWidth, imgHeight, undefined, 'FAST');
  heightLeft -= pageHeight;

  while (heightLeft > 0) {
    position -= pageHeight;
    pdf.addPage();
    pdf.addImage(imgData, 'JPEG', 0, position, imgWidth, imgHeight, undefined, 'FAST');
    heightLeft -= pageHeight;
  }

  return pdf.output('blob');
}

export function nombreImagenDesdePdf(nombrePdf: string): string {
  return nombrePdf.replace(/\.pdf$/i, '.jpg');
}

export function formatearPeso(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(0)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

export function descargarBlob(blob: Blob, nombreArchivo: string): void {
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = nombreArchivo;
  a.click();
  URL.revokeObjectURL(url);
}

export async function compartirArchivoNativo(blob: Blob, nombreArchivo: string): Promise<boolean> {
  if (!navigator.share || !navigator.canShare) return false;

  const mime = blob.type || 'application/octet-stream';
  const file = new File([blob], nombreArchivo, { type: mime });
  const payload: ShareData = { files: [file], title: nombreArchivo };

  if (!navigator.canShare(payload)) return false;

  try {
    await navigator.share(payload);
    return true;
  } catch (e) {
    if (e instanceof DOMException && e.name === 'AbortError') return true;
    return false;
  }
}

/** Reserva una pestaña en el clic del usuario (antes de awaits) para evitar popup bloqueado. */
export function reservarVentanaWhatsApp(): Window | null {
  try {
    const w = window.open('about:blank', '_blank');
    if (w) {
      w.document.title = 'WhatsApp';
      w.document.body.innerHTML =
        '<p style="font-family:system-ui,sans-serif;padding:24px;color:#334155">Generando reporte… WhatsApp se abrirá en un momento.</p>';
    }
    return w;
  } catch {
    return null;
  }
}

const WHATSAPP_MAX_CHARS = 900;

export function urlWhatsAppTexto(texto: string): string {
  const msg = texto.slice(0, WHATSAPP_MAX_CHARS);
  return `https://api.whatsapp.com/send?text=${encodeURIComponent(msg)}`;
}

export function abrirWhatsAppTexto(texto: string, ventanaReservada?: Window | null): void {
  const url = urlWhatsAppTexto(texto);

  if (ventanaReservada && !ventanaReservada.closed) {
    ventanaReservada.location.href = url;
    ventanaReservada.focus();
    return;
  }

  const esMovil = /Android|iPhone|iPad|iPod/i.test(navigator.userAgent);
  if (esMovil) {
    window.location.assign(url);
    return;
  }

  const a = document.createElement('a');
  a.href = url;
  a.target = '_blank';
  a.rel = 'noopener noreferrer';
  document.body.appendChild(a);
  a.click();
  a.remove();
}
