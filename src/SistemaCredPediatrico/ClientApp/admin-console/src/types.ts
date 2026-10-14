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

export interface CalidadResumen {
  anio: number;
  mes: number;
  periodoTexto: string;
  totalFilasNominal: number;
  totalObservaciones: number;
  totalCitas: number;
  porCategoria: CalidadResumenCategoria[];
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
  maestroPacientesStaging?: number;
  pacientesSistema?: number;
  avisoMaestro?: string;
  microredes?: { id: number; nombre: string }[];
  ipress?: { id: number; nombre: string }[];
}

export interface ArchivoPlanoConteo {
  total: number;
  maxPermitido: number;
  puedeExportar: boolean;
}

export interface ConsultaAtencionesContexto {
  rol: string;
  alcanceTexto?: string;
  microredes?: { id: number; nombre: string }[];
  ipress?: { id: number; nombre: string }[];
}

export interface ConsultaAtencionFila {
  numeroOrden: number;
  fechaAtencion: string;
  fechaAtencionTexto: string;
  dni: string;
  nombreCompleto: string;
  poblacion: string;
  modulo: string;
  codigoItem: string;
  descripcionItem: string;
  valorLab?: string;
  ipress: string;
  microRed: string;
  talla?: number;
  peso?: number;
  hemoglobina?: number;
  edadAtencion: string;
  fechaResultadoHb?: string;
}

export interface ConsultaAtencionesResultado {
  total: number;
  maxResultados: number;
  truncado: boolean;
  items: ConsultaAtencionFila[];
}

export interface SeguimientoTab {
  clave: string;
  etiqueta: string;
  cantidad: number;
}

export interface SeguimientoColumna {
  clave: string;
  etiqueta: string;
  grupo?: string;
  codigoDx?: string;
}

export interface SeguimientoResumenColumna {
  clave: string;
  total: number;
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
  edadAnios?: number;
  edadMeses?: number;
  edadDias?: number;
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
  resumenColumnas?: SeguimientoResumenColumna[];
}

export interface ControlCredColumna {
  clave: string;
  etiqueta: string;
  grupo: string;
}

export interface ControlCredCelda {
  estado: 'realizado' | 'vencido' | 'pendiente' | 'futuro';
  realizado: boolean;
  valor?: string;
  fecha?: string;
  fechaEsperada?: string;
  ventanaTexto?: string;
  ipress?: string;
  microred?: string;
  codigoCred?: string;
  cantidadDuplicados?: number;
  alertaFecha?: boolean;
  alertaFechaTexto?: string;
  lote?: string;
  pagina?: number;
  registro?: number;
  hoja?: number;
  trazabilidad?: string;
  duplicadosDetalle?: string[];
}

export interface ControlCredFila {
  idPacienteHis: number;
  dni?: string;
  historiaClinica?: string;
  nombreCompleto: string;
  fechaNacimiento?: string;
  sexo?: string;
  edadTexto: string;
  edadAnios: number;
  edadMeses: number;
  edadDias: number;
  microredActual?: string;
  ipressActual?: string;
  controlesRealizados: number;
  controlesEsperados: number;
  celdas: Record<string, ControlCredCelda>;
}

export interface ControlCredContexto {
  rol: string;
  alcanceTexto?: string;
  fnacDesdeDefault: string;
  fnacHastaDefault: string;
  mostrarDetalleEstablecimiento: boolean;
  microredes: { id: number; nombre: string }[];
  ipress: { id: number; nombre: string }[];
  columnas: ControlCredColumna[];
}

export interface ControlCredPagina {
  total: number;
  pagina: number;
  tamano: number;
  totalControles: number;
  fnacDesde: string;
  fnacHasta: string;
  modoBusqueda: boolean;
  columnas: ControlCredColumna[];
  items: ControlCredFila[];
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
  rolesDisponibles?: string[];
  usarMaestroHis?: boolean;
  disasHis?: string[];
  redes?: { id: number; nombre: string; region?: string }[];
  microredes?: { id: number; nombre: string }[];
  ipress?: { id: number; nombre: string }[];
}

export interface EditarUsuarioPayload {
  nombre: string;
  apellido: string;
  email: string;
  idMicrored?: number;
  idIpress?: number;
  rol?: string;
  activo?: boolean;
  idRed?: number;
  disaHis?: string;
  redHis?: string;
  microRedHis?: string;
  idEstablecimientoHis?: number;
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

export interface SyncOrganizacionEstado {
  enProceso: boolean;
  completado: boolean;
  error?: string;
  mensaje?: string;
  redes: number;
  micros: number;
  ipress: number;
}

export interface LicenciaAcceso {
  puedeAcceder: boolean;
  esSuperAdmin?: boolean;
  esResponsablePago?: boolean;
  requiereRenovacion?: boolean;
  idRed?: number;
  nombreRed?: string;
  plan?: string;
  estado?: string;
  esGratis?: boolean;
  montoMensual?: number | null;
  diasRestantes?: number | null;
  nivelBanner?: string | null;
  mensajeBanner?: string | null;
  mensajeBloqueo?: string | null;
}

export interface PagoOpciones {
  puedePagar: boolean;
  idRed?: number;
  montoMensual: number;
  moneda: string;
  plan?: string;
  fechaFin?: string | null;
  manualHabilitado: boolean;
  culqiHabilitado: boolean;
  culqiPublicKey?: string | null;
  numeroYape?: string | null;
  numeroPlin?: string | null;
  titularCuenta?: string | null;
  instruccionesManual?: string | null;
  instruccionesCliente?: string | null;
  razonSocial?: string | null;
  mensaje?: string | null;
}

export interface SaasConfiguracionPago {
  ruc?: string | null;
  razonSocial?: string | null;
  titularCuenta?: string | null;
  banco: string;
  numeroCuenta?: string | null;
  cci?: string | null;
  emailComprobante?: string | null;
  manualHabilitado: boolean;
  numeroYape?: string | null;
  numeroPlin?: string | null;
  autoAprobarManual: boolean;
  culqiHabilitado: boolean;
  culqiPublicKey?: string | null;
  culqiSecretKeyEnmascarada?: string | null;
  tieneCulqiSecretKey: boolean;
  instruccionesCliente?: string | null;
  fechaActualizacion?: string | null;
  culqiListo: boolean;
  manualListo: boolean;
  aviso?: string | null;
  soloLecturaFallback?: boolean;
}

export interface SaasConfiguracionPagoGuardar {
  ruc?: string;
  razonSocial?: string;
  titularCuenta?: string;
  banco?: string;
  numeroCuenta?: string;
  cci?: string;
  emailComprobante?: string;
  manualHabilitado: boolean;
  numeroYape?: string;
  numeroPlin?: string;
  autoAprobarManual: boolean;
  culqiHabilitado: boolean;
  culqiPublicKey?: string;
  culqiSecretKey?: string;
  instruccionesCliente?: string;
}

export interface CulqiIniciarPago {
  publicKey: string;
  amountCentimos: number;
  monto: number;
  meses: number;
  orderId?: string | null;
  modo: string;
  titulo: string;
  emailSugerido?: string | null;
}

export interface RegistrarPagoManual {
  metodo: string;
  referenciaOperacion: string;
  meses: number;
  monto?: number;
  notas?: string;
}

export interface RedPago {
  id: number;
  idRed: number;
  nombreRed: string;
  monto: number;
  moneda: string;
  meses: number;
  metodo: string;
  estado: string;
  referenciaOperacion?: string | null;
  idPasarela?: string | null;
  notas?: string | null;
  fechaRegistro: string;
  fechaProcesado?: string | null;
}

export interface RedLicencia {
  idRed: number;
  nombreRed: string;
  region: string;
  plan: string;
  estado: string;
  esGratis: boolean;
  fechaInicio?: string | null;
  fechaFin?: string | null;
  montoMensual: number;
  moneda: string;
  notas?: string | null;
  diasRestantes?: number | null;
  usuarios: number;
  microredes: number;
  ipress: number;
  pacientes: number;
}

export interface RedLicenciaGuardar {
  plan: string;
  estado: string;
  esGratis: boolean;
  fechaInicio?: string | null;
  fechaFin?: string | null;
  montoMensual: number;
  moneda: string;
  notas?: string | null;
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

export interface ProduccionMatriz {
  columnas: string[];
  filas: { actor: string; total: number; valores: number[] }[];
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
  porTurnoSimple: ProduccionAgrupacion[];
  porDiaSemana: ProduccionAgrupacion[];
  matrizActorDia: ProduccionMatriz | null;
  matrizActorIpress: ProduccionMatriz | null;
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
  turnosSimpleLeyenda: ProduccionTurnoLeyenda[];
}
