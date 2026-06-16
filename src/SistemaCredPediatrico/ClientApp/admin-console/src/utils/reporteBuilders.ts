import { BRAND } from '../branding';
import type { CalendarioEvento, IndicadoresBucalDashboard, IndicadoresMaternoDashboard, IndicadoresMaternoFila, ProduccionDashboard, SeguimientoFila } from '../types';
import type {
  ReporteCompartir,
  ReporteFila,
  ReporteMetrica,
  ReporteSeccion,
  ReporteTono
} from '../types/reporteCompartir';
import { fechaReporteAhora, slugArchivo } from '../types/reporteCompartir';

const MESES = [
  'Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio',
  'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'
];

export type CalendarioEstadoFiltro = 'todos' | 'realizado' | 'vencido' | 'proximo' | 'pendiente';

function estadoEvento(e: CalendarioEvento): CalendarioEstadoFiltro {
  if (e.realizado) return 'realizado';
  const est = (e.estado || '').toLowerCase();
  if (est.includes('vencido')) return 'vencido';
  if (est.includes('próximo') || est.includes('proximo')) return 'proximo';
  return 'pendiente';
}

function tonoEstado(est: CalendarioEstadoFiltro): ReporteTono {
  if (est === 'realizado') return 'ok';
  if (est === 'vencido') return 'danger';
  if (est === 'proximo') return 'warn';
  return 'info';
}

function filtrarEventos(eventos: CalendarioEvento[], filtro: CalendarioEstadoFiltro) {
  if (filtro === 'todos') return eventos;
  return eventos.filter((e) => estadoEvento(e) === filtro);
}

function eventoAFila(e: CalendarioEvento): ReporteFila {
  const est = estadoEvento(e);
  const labels: Record<CalendarioEstadoFiltro, string> = {
    realizado: 'Realizado',
    vencido: 'Vencido',
    proximo: 'Próximo',
    pendiente: 'Pendiente',
    todos: ''
  };
  return {
    titulo: e.nombreCompleto,
    subtitulo: `${e.grupo} · Control ${e.numeroControl}${e.dni ? ` · DNI ${e.dni}` : ''}`,
    badge: labels[est],
    badgeTone: tonoEstado(est)
  };
}

export function reporteCalendarioMes(opts: {
  alcance: string;
  anio: number;
  mes: number;
  eventos: CalendarioEvento[];
  filtro: CalendarioEstadoFiltro;
}): ReporteCompartir {
  const periodo = `${MESES[opts.mes - 1] ?? opts.mes} ${opts.anio}`;
  const filtrados = filtrarEventos(opts.eventos, opts.filtro);

  const r = { realizados: 0, vencidos: 0, proximos: 0, pendientes: 0 };
  for (const e of opts.eventos) {
    const s = estadoEvento(e);
    if (s === 'realizado') r.realizados++;
    else if (s === 'vencido') r.vencidos++;
    else if (s === 'proximo') r.proximos++;
    else r.pendientes++;
  }

  const metricas: ReporteMetrica[] = [
    { label: 'Realizados', value: r.realizados, tone: 'ok' },
    { label: 'Vencidos', value: r.vencidos, tone: 'danger' },
    { label: 'Próximos', value: r.proximos, tone: 'warn' },
    { label: 'Pendientes', value: r.pendientes, tone: 'info' }
  ];

  const titulos: Record<CalendarioEstadoFiltro, string> = {
    todos: 'Resumen mensual',
    realizado: 'Controles realizados',
    vencido: 'Controles vencidos',
    proximo: 'Controles próximos',
    pendiente: 'Controles pendientes'
  };

  const secciones: ReporteSeccion[] = [];

  if (opts.filtro === 'todos') {
    secciones.push({ titulo: 'Indicadores del mes', metricas });
    if (r.vencidos > 0) {
      secciones.push({
        titulo: 'Detalle — vencidos (prioridad)',
        filas: filtrarEventos(opts.eventos, 'vencido').slice(0, 40).map(eventoAFila),
        nota:
          r.vencidos > 40
            ? `Mostrando 40 de ${r.vencidos} vencidos. Exporte desde el sistema para listado completo.`
            : undefined
      });
    }
  } else {
    secciones.push({
      titulo: titulos[opts.filtro],
      metricas: [{ label: 'Total', value: filtrados.length, tone: tonoEstado(opts.filtro) }],
      filas: filtrados.slice(0, 50).map(eventoAFila),
      nota:
        filtrados.length > 50
          ? `Mostrando 50 de ${filtrados.length} registros.`
          : undefined
    });
  }

  const slug = opts.filtro === 'todos' ? 'resumen-mes' : opts.filtro;

  return {
    titulo: 'Calendario CRED',
    subtitulo: titulos[opts.filtro],
    alcance: opts.alcance,
    periodo,
    generadoEn: fechaReporteAhora(),
    secciones,
    resumenWhatsApp: [
      '📋 *Calendario CRED*',
      `🏥 ${opts.alcance}`,
      `📅 ${periodo}`,
      '',
      `✅ ${r.realizados} · 🔴 ${r.vencidos} · 🟡 ${r.proximos} · 🔵 ${r.pendientes}`,
      '',
      `Adjunto imagen del reporte con el detalle. ${BRAND.whatsAppFirma}.`
    ].join('\n'),
    nombreArchivo: `cred-calendario-${slug}-${opts.anio}-${String(opts.mes).padStart(2, '0')}.pdf`
  };
}

export function reporteCalendarioDia(opts: {
  alcance: string;
  fechaIso: string;
  eventos: CalendarioEvento[];
}): ReporteCompartir {
  const [y, m, d] = opts.fechaIso.slice(0, 10).split('-').map(Number);
  const dt = new Date(y, m - 1, d);
  const periodo = dt.toLocaleDateString('es-PE', {
    weekday: 'long',
    day: 'numeric',
    month: 'long',
    year: 'numeric'
  });

  return {
    titulo: 'Calendario CRED',
    subtitulo: 'Controles del día',
    alcance: opts.alcance,
    periodo,
    generadoEn: fechaReporteAhora(),
    secciones: [
      {
        titulo: 'Listado del día',
        metricas: [{ label: 'Controles', value: opts.eventos.length, tone: 'info' }],
        filas: opts.eventos.map(eventoAFila)
      }
    ],
    resumenWhatsApp: [
      '📋 *Calendario CRED — día*',
      `🏥 ${opts.alcance}`,
      `📅 ${periodo}`,
      `👶 ${opts.eventos.length} control(es)`,
      '',
      `Adjunto imagen del reporte. ${BRAND.whatsAppFirma}.`
    ].join('\n'),
    nombreArchivo: `cred-calendario-dia-${opts.fechaIso.slice(0, 10)}.pdf`
  };
}

export function reporteSeguimientoModulo(opts: {
  tituloModulo: string;
  alcance: string;
  periodo: string;
  tabLabel: string;
  total: number;
  conteosTabs: { etiqueta: string; cantidad: number }[];
  filas: SeguimientoFila[];
}): ReporteCompartir {
  const secciones: ReporteSeccion[] = [
    {
      titulo: 'Resumen',
      metricas: [
        { label: 'Grupo / filtro', value: opts.tabLabel || 'Todos', tone: 'neutral' },
        { label: 'Total niños', value: opts.total, tone: opts.total > 0 ? 'info' : 'warn' }
      ]
    }
  ];

  if (opts.conteosTabs.length > 1) {
    secciones.push({
      titulo: 'Por categoría',
      barras: opts.conteosTabs.map((t) => ({ label: t.etiqueta, valor: t.cantidad }))
    });
  }

  if (opts.total > 0) {
    secciones.push({
      titulo: 'Listado de niños',
      filas: opts.filas.slice(0, 40).map((f) => ({
        titulo: f.nombreCompleto,
        subtitulo: [f.edadTexto, f.ipress, f.dni ? `DNI ${f.dni}` : ''].filter(Boolean).join(' · '),
        badge: f.tabGrupo || undefined,
        badgeTone: 'neutral' as ReporteTono
      })),
      nota:
        opts.total > 40
          ? `Muestra 40 de ${opts.total}. Use Excel en el módulo para listado completo.`
          : undefined
    });
  }

  return {
    titulo: opts.tituloModulo,
    subtitulo: opts.tabLabel || 'Seguimiento',
    alcance: opts.alcance,
    periodo: opts.periodo,
    generadoEn: fechaReporteAhora(),
    secciones,
    resumenWhatsApp: [
      `📋 *${opts.tituloModulo}*`,
      `🏥 ${opts.alcance}`,
      `📅 ${opts.periodo}`,
      `📂 ${opts.tabLabel || 'Todos'}: *${opts.total}* niño(s)`,
      '',
      `Adjunto imagen del reporte. ${BRAND.whatsAppFirma}.`
    ].join('\n'),
    nombreArchivo: `${slugArchivo(opts.tituloModulo)}-${slugArchivo(opts.tabLabel || 'todos')}.pdf`
  };
}

export function reporteProduccion(opts: {
  tipo: 'personal' | 'registrador';
  alcance: string;
  periodo: string;
  data: ProduccionDashboard;
}): ReporteCompartir {
  const esReg = opts.tipo === 'registrador';
  const titulo = esReg ? 'Producción HIS — Registrador' : 'Producción HIS — Personal';
  const atencion = esReg ? 'Digitaciones' : 'Atenciones';

  const variacion =
    opts.data.totalMesAnterior > 0
      ? Math.round(
          ((opts.data.totalAtenciones - opts.data.totalMesAnterior) / opts.data.totalMesAnterior) *
            100
        )
      : null;

  const metricas: ReporteMetrica[] = [
    { label: atencion, value: opts.data.totalAtenciones.toLocaleString('es-PE'), tone: 'info' },
    { label: esReg ? 'Registradores' : 'Profesionales', value: opts.data.totalActores, tone: 'neutral' },
    { label: 'Pacientes', value: opts.data.totalPacientes.toLocaleString('es-PE'), tone: 'ok' },
    {
      label: 'Mes anterior',
      value: opts.data.totalMesAnterior.toLocaleString('es-PE'),
      tone: 'neutral'
    }
  ];

  if (variacion != null) {
    metricas.push({
      label: 'Variación',
      value: `${variacion > 0 ? '+' : ''}${variacion}%`,
      tone: variacion >= 0 ? 'ok' : 'danger'
    });
  }

  const secciones: ReporteSeccion[] = [{ titulo: 'Indicadores del periodo', metricas }];

  if (opts.data.porIpress.length > 0) {
    secciones.push({
      titulo: 'Por IPRESS',
      barras: opts.data.porIpress.slice(0, 10).map((x) => ({ label: x.etiqueta, valor: x.total }))
    });
  }

  if (opts.data.topActores.length > 0) {
    secciones.push({
      titulo: `Top ${esReg ? 'registradores' : 'profesionales'}`,
      filas: opts.data.topActores.slice(0, 10).map((a) => ({
        titulo: a.actor,
        subtitulo: a.ipress,
        badge: `${a.atenciones} ${atencion.toLowerCase()}`,
        badgeTone: 'ok' as ReporteTono
      }))
    });
  }

  if (variacion != null && variacion < -10) {
    secciones.push({
      titulo: 'Observación',
      nota: 'La producción está por debajo del mes anterior. Se recomienda revisar avance con los establecimientos.'
    });
  }

  return {
    titulo,
    subtitulo: opts.periodo,
    alcance: opts.alcance,
    periodo: opts.periodo,
    generadoEn: fechaReporteAhora(),
    secciones,
    resumenWhatsApp: [
      `📋 *${titulo}*`,
      `🏥 ${opts.alcance}`,
      `📅 ${opts.periodo}`,
      `📊 ${atencion}: *${opts.data.totalAtenciones.toLocaleString('es-PE')}*`,
      variacion != null ? `📈 Variación: ${variacion > 0 ? '+' : ''}${variacion}%` : '',
      '',
      `Adjunto imagen del reporte. ${BRAND.whatsAppFirma}.`
    ]
      .filter(Boolean)
      .join('\n'),
    nombreArchivo: `produccion-${opts.tipo}-${slugArchivo(opts.alcance)}.pdf`
  };
}

export function alcanceLabel(opts: {
  alcanceTexto?: string;
  microredes?: { id: number; nombre: string }[];
  ipress?: { id: number; nombre: string }[];
  filtroMicro?: number;
  filtroIpress?: number;
}): string {
  if (opts.filtroIpress && opts.ipress?.length) {
    const ip = opts.ipress.find((i) => i.id === opts.filtroIpress);
    if (ip) return ip.nombre;
  }
  if (opts.filtroMicro && opts.microredes?.length) {
    const mr = opts.microredes.find((m) => m.id === opts.filtroMicro);
    if (mr) return `Microred ${mr.nombre}`;
  }
  return opts.alcanceTexto ?? 'Alcance actual';
}

export function periodoLabel(anio: number, mes: number, dia?: number): string {
  const base = `${MESES[mes - 1] ?? mes} ${anio}`;
  return dia ? `${dia}/${String(mes).padStart(2, '0')}/${anio}` : base;
}

export function periodoMaternoLabel(anio: number, mes?: number): string {
  return mes ? `${MESES[mes - 1] ?? mes} ${anio}` : `Año ${anio}`;
}

const AGRUPAR_MATERNO: Record<string, string> = {
  mes: 'Tendencia mensual',
  ipress: 'Por IPRESS',
  microred: 'Por microred'
};

export function reporteIndicadoresMaterno(opts: {
  alcance: string;
  periodo: string;
  agrupar: string;
  data: IndicadoresMaternoDashboard;
  tituloExtra?: string;
  pctFila?: (f: IndicadoresMaternoFila) => number;
}): ReporteCompartir {
  const r = opts.data.resumen;
  const vista = AGRUPAR_MATERNO[opts.agrupar] ?? opts.agrupar;
  const pctDeFila = opts.pctFila ?? ((f) => f.pctControladas);

  const metricas: ReporteMetrica[] = [
    { label: 'Gestantes captadas', value: r.gestanteCaptada, tone: 'info' },
    { label: '% Controladas', value: `${r.pctControladas}%`, tone: r.pctControladas >= 70 ? 'ok' : 'warn' },
    { label: '% Suplementadas', value: `${r.pctSuplementadas}%`, tone: r.pctSuplementadas >= 70 ? 'ok' : 'warn' },
    { label: '% I trimestre', value: `${r.pctITrimestre}%`, tone: r.pctITrimestre >= 70 ? 'ok' : 'warn' },
    { label: '% Adolescentes', value: `${r.pctAdolescentes}%`, tone: 'neutral' },
    { label: '% Parto inst.', value: `${r.pctPartoInst}%`, tone: r.pctPartoInst >= 70 ? 'ok' : 'warn' }
  ];

  const secciones: ReporteSeccion[] = [
    { titulo: 'Resumen del periodo', metricas }
  ];

  if (opts.data.filas.length > 0) {
    const tituloDetalle = opts.tituloExtra ?? `% Controladas — ${vista}`;
    secciones.push({
      titulo: tituloDetalle,
      barras: opts.data.filas.slice(0, 12).map((f) => ({
        label: f.etiqueta,
        valor: pctDeFila(f)
      })),
      nota: `Vista: ${vista}. Valores en porcentaje.`
    });
    const bajo = opts.data.filas.filter((f) => pctDeFila(f) < 60 && f.gestanteCaptada > 0);
    if (bajo.length > 0 && !opts.tituloExtra) {
      secciones.push({
        titulo: 'Por debajo de 60%',
        filas: bajo.slice(0, 15).map((f) => ({
          titulo: f.etiqueta,
          subtitulo: `Captadas: ${f.gestanteCaptada}`,
          badge: `${pctDeFila(f)}%`,
          badgeTone: 'danger' as ReporteTono
        }))
      });
    }
  }

  if (r.gestanteCaptada === 0) {
    secciones.push({
      titulo: 'Observación',
      nota: 'No hay gestantes captadas en el periodo. Verifique importación HIS (códigos Z359x).'
    });
  }

  const tituloReporte = opts.tituloExtra
    ? `Indicadores Materno — ${opts.tituloExtra}`
    : 'Indicadores de gestión — Materno';

  return {
    titulo: tituloReporte,
    subtitulo: vista,
    alcance: opts.alcance,
    periodo: opts.periodo,
    generadoEn: fechaReporteAhora(),
    secciones,
    resumenWhatsApp: [
      `📋 *${tituloReporte}*`,
      `🏥 ${opts.alcance}`,
      `📅 ${opts.periodo}`,
      `📊 Gestantes captadas: *${r.gestanteCaptada}*`,
      `✅ Controladas: *${r.pctControladas}%*`,
      `💊 Suplementadas: *${r.pctSuplementadas}%*`,
      `🤰 I trimestre: *${r.pctITrimestre}%*`,
      `👧 Adolescentes: *${r.pctAdolescentes}%*`,
      `🏥 Parto inst.: *${r.pctPartoInst}%*`,
      '',
      `Adjunto imagen del reporte. ${BRAND.whatsAppFirma}.`
    ].join('\n'),
    nombreArchivo: `indicadores-materno-${slugArchivo(opts.alcance)}-${slugArchivo(opts.periodo)}.pdf`
  };
}

export function reporteIndicadoresBucal(opts: {
  alcance: string;
  periodo: string;
  data: IndicadoresBucalDashboard;
  graficoId?: string;
}): ReporteCompartir {
  const graficos = opts.graficoId
    ? opts.data.graficos.filter((g) => g.id === opts.graficoId)
    : opts.data.graficos;

  const metricas: ReporteMetrica[] = graficos.flatMap((g) =>
    g.categorias.slice(0, 3).map((c) => ({
      label: `${g.titulo.slice(0, 24)}… ${c.etiqueta.slice(0, 16)}`,
      value: g.modo === 'metaEjec' ? `${c.pct}%` : `${c.segunda}/${c.primera}`,
      tone: c.pct >= 70 ? 'ok' as ReporteTono : c.pct >= 40 ? 'warn' as ReporteTono : 'neutral' as ReporteTono
    }))
  ).slice(0, 8);

  const secciones: ReporteSeccion[] = graficos.map((g) => ({
    titulo: g.titulo,
    barras: g.categorias.map((c) => ({
      label: c.etiqueta,
      valor: c.pct
    })),
    nota: g.modo === 'metaEjec'
      ? `Meta / Ejecutado · ${g.categorias.map((c) => `${c.etiqueta}: ${c.segunda}/${c.primera}`).join(' · ')}`
      : `1RA / 2DA · ${g.categorias.map((c) => `${c.etiqueta}: ${c.segunda}/${c.primera}`).join(' · ')}`
  }));

  const tituloReporte = opts.graficoId
    ? `Indicadores Salud Bucal — ${graficos[0]?.titulo ?? ''}`
    : 'Indicadores Salud Bucal';

  const lineasWa = graficos.flatMap((g) =>
    g.categorias.map((c) =>
      `• ${c.etiqueta}: *${c.pct}%* (${g.modo === 'metaEjec' ? `${c.segunda}/${c.primera}` : `2DA ${c.segunda} / 1RA ${c.primera}`})`
    )
  ).slice(0, 12);

  return {
    titulo: tituloReporte,
    subtitulo: 'Odontología',
    alcance: opts.alcance,
    periodo: opts.periodo,
    generadoEn: fechaReporteAhora(),
    secciones: [{ titulo: 'Resumen', metricas }, ...secciones],
    resumenWhatsApp: [
      `🦷 *${tituloReporte}*`,
      `🏥 ${opts.alcance}`,
      `📅 ${opts.periodo}`,
      ...lineasWa,
      '',
      `Adjunto imagen del reporte. ${BRAND.whatsAppFirma}.`
    ].join('\n'),
    nombreArchivo: `indicadores-bucal-${slugArchivo(opts.alcance)}-${slugArchivo(opts.periodo)}.pdf`
  };
}
