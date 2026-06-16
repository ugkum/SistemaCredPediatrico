export type MaestroTipo = 'MaestroPaciente' | 'MaestroPersonal' | 'MaestroRegistrador' | 'Nominal';

export type MaestroApiSlug = 'maestro-paciente' | 'maestro-personal' | 'maestro-registrador';

export type CargaCtxKey =
  | 'maestroPaciente'
  | 'maestroPersonal'
  | 'maestroRegistrador'
  | 'nominal'
  | 'sincronizarCred';

export type ImportacionTab = 'maestros' | 'nominal' | 'limpieza' | 'historial';

export interface MaestroUploadConfig {
  api: MaestroApiSlug;
  label: string;
  hint: string;
  ctxKey: Exclude<CargaCtxKey, 'nominal' | 'sincronizarCred'>;
  color: 'green' | 'blue' | 'teal' | 'amber';
}

export interface MensajeApi {
  mensaje: string;
}

export interface JobProgreso {
  activo?: boolean;
  idImportacion: number;
  tipo?: string;
  estado: string;
  progresoPorcentaje: number;
  faseActual?: string;
  filasProcesadas?: number;
  filasTotales?: number;
  pacientesCargados?: number;
  pacientesProcesados?: number;
  controlesProcesados?: number;
  nominalCargado?: number;
  mensajeError?: string;
  completado?: boolean;
}

export interface StagingResumen {
  pacientes: number;
  personal: number;
  registradores: number;
  nominal: number;
  nominalPendiente: number;
  pacientesSistema: number;
}

export interface ImportacionContexto {
  maestrosCargados: boolean;
  maestrosEstablecimientos?: number;
  mapeoOk: number;
  mapeoPendientes: number;
  staging: StagingResumen;
  trabajoActivo?: JobProgreso | null;
  cargas: {
    maestroPaciente: JobProgreso | null;
    maestroPersonal: JobProgreso | null;
    maestroRegistrador: JobProgreso | null;
    nominal: JobProgreso | null;
    sincronizarCred: JobProgreso | null;
  };
}

export interface HistorialItem {
  idImportacion: number;
  tipoCarga?: string;
  estado: string;
  progresoPorcentaje: number;
  fechaInicio?: string;
  fechaFin?: string;
  pacientesProcesados?: number;
  controlesProcesados?: number;
  nominalCargado?: number;
  filasProcesadas?: number;
  mensajeError?: string;
}

export interface GestionPanel {
  stagingPacientes: number;
  stagingPersonal: number;
  stagingRegistradores: number;
  stagingNominal: number;
  pacientesImportados: number;
  controlesImportados: number;
  maestrosEstablecimientos: number;
  maestrosCargados: boolean;
  nominalPorMes: {
    anio: number;
    mes: number;
    periodoTexto: string;
    filasStaging: number;
    controlesProduccion: number;
    pacientesDistintos: number;
    procesado: boolean;
  }[];
}

export interface MaestrosNacionalContexto {
  cargados: boolean;
  carpeta: string;
  archivos: (string | null)[];
  ultimaCarga?: {
    id: number;
    estado: string;
    establecimientos: number;
    ups: number;
    cpms: number;
    catalogos: number;
    fechaFin?: string;
  };
  cargaActivaId?: number | null;
}

export interface CalidadMesDisponible {
  anio: number;
  mes: number;
  periodoTexto: string;
  filasNominal: number;
}

export interface CalidadContexto {
  anioDefault: number;
  mesDefault: number;
  rol: string;
  alcanceTexto?: string;
  mesesDisponibles: CalidadMesDisponible[];
  microredes?: { id: number; nombre: string }[];
  ipress?: { id: number; nombre: string }[];
}

export interface CalidadResumenCategoria {
  categoria: string;
  categoriaLabel: string;
  cantidad: number;
}

export interface CalidadResumenError {
  codigo: string;
  mensaje: string;
  categoria: string;
  cantidad: number;
  esperadoCoquito?: string;
}

export interface CalidadResumen {
  anio: number;
  mes: number;
  periodoTexto: string;
  totalFilasNominal: number;
  totalObservaciones: number;
  totalCitas: number;
  porCategoria: CalidadResumenCategoria[];
  topErrores: CalidadResumenError[];
}

export interface CalidadObservacion {
  id: string;
  categoria: string;
  codigoError: string;
  mensaje: string;
  esperadoCoquito?: string;
  microred?: string;
  establecimiento?: string;
  tipoDoc?: string;
  dni?: string;
  paciente?: string;
  fechaAtencion?: string;
  idCita: number;
  dx?: string;
  lab?: string;
  edadTexto?: string;
  personal?: string;
  codigoLote?: string;
  trazabilidad?: string;
  pagina: number;
  registro: number;
}

export interface CalidadObservacionesPagina {
  total: number;
  pagina: number;
  tamano: number;
  items: CalidadObservacion[];
}

export interface CalidadAnalisis {
  resumen: CalidadResumen;
  observaciones: CalidadObservacionesPagina;
}

export interface ArchivoPlanoContexto {
  rol: string;
  alcanceTexto?: string;
  microredes?: { id: number; nombre: string }[];
  ipress?: { id: number; nombre: string }[];
}

export interface ArchivoPlanoConteo {
  total: number;
  maxPermitido: number;
  puedeExportar: boolean;
}

export interface SeguimientoTab {
  clave: string;
  etiqueta: string;
  cantidad: number;
}

export interface SeguimientoColumna {
  clave: string;
  etiqueta: string;
}

export interface SeguimientoCelda {
  realizado: boolean;
  valor?: string;
  fecha?: string;
}

export interface SeguimientoFila {
  idPacienteHis: number;
  dni?: string;
  historiaClinica?: string;
  nombreCompleto: string;
  fechaNacimiento?: string;
  edadTexto: string;
  tabGrupo: string;
  ipress?: string;
  ultimaAtencion?: string;
  trazabilidad?: string;
  celdas: Record<string, SeguimientoCelda>;
}

export interface SeguimientoModuloContexto {
  modulo: string;
  moduloLabel: string;
  anioDefault: number;
  mesDefault: number;
  alcanceTexto?: string;
  rol: string;
  mostrarFiltrosFecha: boolean;
  microredes: { id: number; nombre: string }[];
  ipress: { id: number; nombre: string }[];
  tabs: SeguimientoTab[];
  columnas: SeguimientoColumna[];
}

export interface SeguimientoModuloPagina {
  total: number;
  pagina: number;
  tamano: number;
  totalNominal: number;
  totalDesdeHis: number;
  items: SeguimientoFila[];
  conteosTabs: SeguimientoTab[];
  columnas: SeguimientoColumna[];
}

export interface RegistroCredContexto {
  rol: string;
  alcanceTexto?: string;
  anioDefault: number;
  mesDefault: number;
  mostrarFiltrosFecha: boolean;
  microredes: { id: number; nombre: string }[];
  ipress: { id: number; nombre: string }[];
}

export interface RegistroCredFila {
  idControl: number;
  idPaciente: number;
  fechaAtencion: string;
  dni?: string;
  historiaClinica?: string;
  nombreCompleto: string;
  fechaNacimiento: string;
  sexo: string;
  edadTexto: string;
  numeroControl: number;
  peso?: number;
  talla?: number;
  perimetroCefalico?: number;
  dxNut: string;
  dxDes: string;
  hemoglobina?: number;
  vitaminaA?: string;
  polimaltosado?: string;
  sulfatoFerroso?: string;
  importadoHis: boolean;
  codigoLote?: string;
  paginaNominal?: number;
  registroNominal?: number;
  trazabilidad?: string;
  hisIdCita?: number;
  tieneObservacionCoquito?: boolean;
  cantidadObservacionesCoquito?: number;
  observacionesCoquito?: RegistroCoquitoObservacion[];
}

export interface RegistroCoquitoObservacion {
  codigoError: string;
  categoria: string;
  categoriaLabel: string;
  mensaje: string;
  esperadoCoquito?: string;
  dx?: string;
  lab?: string;
}

export interface RegistroCredPagina {
  items: RegistroCredFila[];
  total: number;
  pagina: number;
  tamano: number;
  totalPaginas: number;
  totalImportados: number;
  maxControles: number;
  conteosGrupo: Record<string, number>;
  totalConObservacionesCoquito?: number;
}

export interface FedPadronResumen {
  idImportacion: number;
  fechaCarga: string;
  archivoNombre?: string;
  totalFilas: number;
  filasDenominador: number;
  activo: boolean;
}

export interface FedFicha {
  codigo: string;
  titulo: string;
  meta?: string;
}

export interface FedConveniosContexto {
  padrones: FedPadronResumen[];
  padronActivoId?: number;
  anioDefault: number;
  mesDefault: number;
  fichasSi02: FedFicha[];
  fichaMc03?: FedFicha;
  fichaMc02?: FedFicha;
  fichaMc01?: FedFicha;
  fichasMc01?: FedFicha[];
  fichasSi01?: FedFicha[];
  fichasSi03?: FedFicha[];
  fichasVi01?: FedFicha[];
  rol?: string;
  mostrarFiltrosOrg?: boolean;
  microredes?: { id: number; nombre: string }[];
  ipress?: { id: number; nombre: string }[];
}

export interface FedQuintilResumen {
  totalDistritos: number;
  distritosQ1Q2: number;
}

export interface FedQuintilImportResult {
  filasLeidas: number;
  distritosGuardados: number;
  distritosQ1Q2: number;
}

export interface FedSi02Criterio {
  codigo: string;
  descripcion: string;
  cumple: boolean;
  fecha?: string;
  fechaEsperada?: string;
  valor?: string;
}

export interface FedSi02Fila {
  microred?: string;
  establecimiento?: string;
  tipoDoc: string;
  numDoc?: string;
  nombreCompleto: string;
  fechaNacimiento?: string;
  edadDias: number;
  cumple: boolean;
  detalleCumplimiento?: string;
  criterios: FedSi02Criterio[];
}

export interface FedSi02Resumen {
  ficha: string;
  titulo: string;
  anio: number;
  mes: number;
  periodoTexto: string;
  denominador: number;
  numerador: number;
  porcentaje: number;
  metaTexto?: string;
}

export interface FedSi02Pagina {
  resumen: FedSi02Resumen;
  total: number;
  pagina: number;
  tamano: number;
  items: FedSi02Fila[];
  padron?: FedPadronResumen;
}

export interface FedPadronHisCompareFila {
  microred?: string;
  establecimiento?: string;
  padronTipoDoc?: string;
  padronNumDoc?: string;
  padronNombre: string;
  padronFechaNac?: string;
  hisNumDoc?: string;
  hisTipoDoc?: number;
  hisNombre?: string;
  hisIdPaciente?: number;
  coincidenciaNominal: boolean;
  documentoCoincide: boolean;
  estado: string;
  recomendacion: string;
}

export interface FedPadronHisComparePagina {
  total: number;
  pagina: number;
  tamano: number;
  coincidencias: number;
  actualizarDni: number;
  sinCoincidencia: number;
  items: FedPadronHisCompareFila[];
}

export interface DashboardMetrica {
  label: string;
  valor: number;
  tono: string;
}

export interface DashboardGraficoPunto {
  label: string;
  valor: number;
  valor2?: number;
}

export interface DashboardAlerta {
  idPaciente: number;
  nombre: string;
  dni: string;
  detalle: string;
  badge: string;
  fecha?: string;
  dias?: number;
}

export interface DashboardTablaFila {
  nombre: string;
  pacientes: number;
  controlesMes: number;
  alertas: number;
  esGrupo: boolean;
  nivel: number;
}

export interface DashboardOpcion {
  id: number;
  nombre: string;
}

export interface DashboardFiltros {
  microredId?: number;
  ipressId?: number;
  microredes: DashboardOpcion[];
  ipress: DashboardOpcion[];
}

export interface DashboardAccion {
  label: string;
  url: string;
  tono: string;
}

export interface DashboardControlReciente {
  idPaciente: number;
  nombre: string;
  dni: string;
  fecha: string;
  grupo: string;
  numeroControl: number;
}

export interface CredDashboard {
  rol: string;
  titulo: string;
  subtitulo: string;
  metricas: DashboardMetrica[];
  tabla: DashboardTablaFila[];
  tendenciaMensual: DashboardGraficoPunto[];
  tendenciaSemanal: DashboardGraficoPunto[];
  distribucionEdad: DashboardGraficoPunto[];
  distribucionSexo: DashboardGraficoPunto[];
  porRed: DashboardGraficoPunto[];
  vencidos: DashboardAlerta[];
  proximos: DashboardAlerta[];
  anemia: DashboardAlerta[];
  controlesRecientes: DashboardControlReciente[];
  filtros?: DashboardFiltros;
  acciones: DashboardAccion[];
}

export interface HisIndicadoresPaciente {
  idPaciente: number;
  nombreCompleto: string;
  dni: string;
  ipress: string;
  controlesRealizados: number;
  controlesPendientes: number;
  edadMeses: number;
}

export interface HisIndicadoresCodigo {
  codigoItem: string;
  descripcion: string;
  cantidad: number;
}

export interface HisIndicadoresUltimaImportacion {
  idImportacion: number;
  estado: string;
  fechaInicio: string;
  pacientesProcesados: number;
  controlesProcesados: number;
}

export interface HisIndicadoresDashboard {
  titulo: string;
  subtitulo: string;
  pacientesImportados: number;
  controlesRealizados: number;
  controlesPendientes: number;
  controlesVencidos: number;
  hemoglobinasRegistradas: number;
  establecimientosMapeados: number;
  establecimientosSinMapear: number;
  catalogoCpmsCargado: number;
  catalogoUpsCargado: number;
  pacientesRecientes: HisIndicadoresPaciente[];
  codigosFrecuentes: HisIndicadoresCodigo[];
  ultimaImportacion?: HisIndicadoresUltimaImportacion | null;
  acciones: DashboardAccion[];
}

export interface CalendarioOpcion {
  id: number;
  nombre: string;
}

export interface CalendarioContexto {
  rol: string;
  alcanceTexto?: string;
  anioDefault: number;
  mesDefault: number;
  microredes: CalendarioOpcion[];
  ipress: CalendarioOpcion[];
}

export interface CalendarioEvento {
  id: string;
  title: string;
  start: string;
  color: string;
  idPaciente: number;
  nombreCompleto: string;
  dni?: string;
  grupo: string;
  numeroControl: number;
  estado: string;
  extras: string;
  realizado: boolean;
}

export interface CalendarioEventosRespuesta {
  anio: number;
  mes: number;
  eventos: CalendarioEvento[];
  total: number;
  truncado: boolean;
}

export interface UsuariosContexto {
  rol: string;
  puedeCrear: boolean;
  urlCrear: string;
}

export interface UsuarioFila {
  id: string;
  dni: string;
  nombre: string;
  apellido: string;
  email: string;
  rol: string;
  asignacion: string;
  activo: boolean;
}

export interface PaginaUsuarios {
  pagina: number;
  tamano: number;
  total: number;
  activos: number;
  inactivos: number;
  items: UsuarioFila[];
}

export interface CrearUsuarioContexto {
  rolCreador: string;
  rolesDisponibles: string[];
  usarMaestroHis: boolean;
  disasHis: string[];
  microredes?: { id: number; nombre: string }[];
  ipress?: { id: number; nombre: string }[];
}

export interface CrearUsuarioPayload {
  dni: string;
  nombre: string;
  apellido: string;
  email: string;
  rol: string;
  idRed?: number;
  idMicrored?: number;
  idIpress?: number;
  disaHis?: string;
  redHis?: string;
  microRedHis?: string;
  idEstablecimientoHis?: number;
}

export interface UsuarioDetalle {
  id: string;
  dni: string;
  nombre: string;
  apellido: string;
  email: string;
  rol: string;
  activo: boolean;
  idRed?: number | null;
  idMicrored?: number | null;
  idIpress?: number | null;
  asignacion: string;
}

export interface EditarUsuarioDetalle {
  usuario: UsuarioDetalle;
  rolEditor: string;
  microredes?: { id: number; nombre: string }[];
  ipress?: { id: number; nombre: string }[];
}

export interface EditarUsuarioPayload {
  nombre: string;
  apellido: string;
  email: string;
  idMicrored?: number;
  idIpress?: number;
}

export interface OrgContexto {
  rol: string;
  esSuperAdmin: boolean;
  idRedAlcance?: number | null;
  redes: { id: number; nombre: string }[];
  urls: { crearRed: string; crearMicrored: string; crearIpress: string };
}

export interface RedFila {
  idRed: number;
  nombre: string;
  region: string;
  provincia: string;
  distrito: string;
  diresa: string;
  microredes: number;
}

export interface PaginaRedes {
  pagina: number;
  tamano: number;
  total: number;
  items: RedFila[];
}

export interface MicroredFila {
  idMicrored: number;
  idRed: number;
  nombreRed: string;
  nombre: string;
  ipress: number;
}

export interface PaginaMicroredes {
  pagina: number;
  tamano: number;
  total: number;
  items: MicroredFila[];
}

export interface IpressFila {
  idIpress: number;
  idMicrored: number;
  nombreMicrored: string;
  nombre: string;
  codigoRenipress?: string;
  direccion?: string;
}

export interface PaginaIpress {
  pagina: number;
  tamano: number;
  total: number;
  items: IpressFila[];
}

export interface MaestrosNacionalProgreso {
  id: number;
  estado: string;
  faseActual?: string;
  progresoPorcentaje: number;
  establecimientos: number;
  ups: number;
  cpms: number;
  catalogos: number;
  mensajeError?: string;
  completado?: boolean;
}

export interface ProduccionAgrupacion {
  clave: string;
  etiqueta: string;
  total: number;
  porcentaje: number;
}

export interface ProduccionSerie {
  label: string;
  clave: string;
  total: number;
}

export interface ProduccionTurnoLeyenda {
  clave: string;
  etiqueta: string;
  horario: string;
}

export interface ProduccionDashboard {
  tipo: 'personal' | 'registrador';
  rol: string;
  vistaRol: string;
  periodoTexto: string;
  desde: string;
  hasta: string;
  granularidad: string;
  totalAtenciones: number;
  totalActores: number;
  totalPacientes: number;
  totalMesAnterior: number;
  serieTemporal: ProduccionSerie[];
  porSexo: ProduccionAgrupacion[];
  porTurno: ProduccionAgrupacion[];
  porIpress: ProduccionAgrupacion[];
  porMicrored: ProduccionAgrupacion[];
  porTipoDocumento: ProduccionAgrupacion[];
  porActor: ProduccionAgrupacion[];
  porEtnia: ProduccionAgrupacion[];
  topActores: { actor: string; ipress: string; atenciones: number; pacientes: number }[];
  filtros: {
    microredes: { id: number; nombre: string }[];
    ipress: { id: number; nombre: string }[];
  };
  turnosLeyenda: ProduccionTurnoLeyenda[];
}

export interface IndicadoresMaternoResumen {
  gestanteCaptada: number;
  gestanteControlada: number;
  gestanteSuplementada: number;
  gestanteITrimestre: number;
  adolescente: number;
  partoInstitucional: number;
  pctControladas: number;
  pctSuplementadas: number;
  pctITrimestre: number;
  pctAdolescentes: number;
  pctPartoInst: number;
}

export interface IndicadoresMaternoFila {
  clave: string;
  etiqueta: string;
  mes: number;
  microRed?: string;
  nombreEstablecimiento?: string;
  gestanteCaptada: number;
  gestanteControlada: number;
  gestanteSuplementada: number;
  gestanteITrimestre: number;
  adolescente: number;
  partoInstitucional: number;
  pctControladas: number;
  pctSuplementadas: number;
  pctITrimestre: number;
  pctAdolescentes: number;
  pctPartoInst: number;
}

export interface IndicadoresMaternoDashboard {
  titulo: string;
  subtitulo: string;
  rol: string;
  anio: number;
  mes?: number | null;
  agrupar: string;
  resumen: IndicadoresMaternoResumen;
  filas: IndicadoresMaternoFila[];
  filtros: {
    mostrarMicrored: boolean;
    mostrarIpress: boolean;
    agrupacionesPermitidas: string[];
    microredes: { id: number; nombre: string }[];
    ipress: { id: number; nombre: string }[];
  };
}

export interface IndicadoresBucalCategoria {
  clave: string;
  etiqueta: string;
  primera: number;
  segunda: number;
  pct: number;
  metaPlanificada?: number | null;
  pctMeta?: number | null;
}

export interface IndicadoresBucalGrafico {
  id: string;
  titulo: string;
  modo: '1ra2da' | 'metaEjec' | string;
  categorias: IndicadoresBucalCategoria[];
}

export interface IndicadoresBucalDashboard {
  titulo: string;
  subtitulo: string;
  rol: string;
  anio: number;
  mes?: number | null;
  agrupar: string;
  tieneMetasConfiguradas?: boolean;
  graficos: IndicadoresBucalGrafico[];
  filtros: {
    mostrarMicrored: boolean;
    mostrarIpress: boolean;
    agrupacionesPermitidas: string[];
    microredes: { id: number; nombre: string }[];
    ipress: { id: number; nombre: string }[];
  };
}
