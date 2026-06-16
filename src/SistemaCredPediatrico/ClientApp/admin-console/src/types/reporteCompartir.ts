export type ReporteTono = 'ok' | 'warn' | 'danger' | 'info' | 'neutral';

export type ReporteMetrica = {
  label: string;
  value: string | number;
  tone?: ReporteTono;
};

export type ReporteFila = {
  titulo: string;
  subtitulo?: string;
  badge?: string;
  badgeTone?: ReporteTono;
  columnas?: string[];
};

export type ReporteBarra = {
  label: string;
  valor: number;
};

export type ReporteSeccion = {
  titulo: string;
  metricas?: ReporteMetrica[];
  filas?: ReporteFila[];
  barras?: ReporteBarra[];
  nota?: string;
};

export type ReporteCompartir = {
  titulo: string;
  subtitulo?: string;
  alcance: string;
  periodo: string;
  generadoEn: string;
  secciones: ReporteSeccion[];
  resumenWhatsApp: string;
  nombreArchivo: string;
};

export function fechaReporteAhora(): string {
  return new Date().toLocaleString('es-PE', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit'
  });
}

export function slugArchivo(texto: string): string {
  return texto
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/[^a-zA-Z0-9]+/g, '-')
    .replace(/^-|-$/g, '')
    .slice(0, 48)
    .toLowerCase();
}
