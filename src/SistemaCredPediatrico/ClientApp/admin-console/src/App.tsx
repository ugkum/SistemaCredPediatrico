import { ProduccionConsole } from './pages/ProduccionConsole';
import { SeguimientoControlCredConsole } from './pages/SeguimientoControlCredConsole';
import { RegistroCredConsole } from './pages/RegistroCredConsole';
import { AnemiaConsole, InmunizacionesConsole, SuplementacionConsole } from './pages/InmunizacionesConsole';
import { ArchivoPlanoConsole } from './pages/ArchivoPlanoConsole';
import { ConsultaAtencionesConsole } from './pages/ConsultaAtencionesConsole';
import { CalendarioConsole } from './pages/CalendarioConsole';
import { CalidadDatosConsole } from './pages/CalidadDatosConsole';
import { ConveniosFedConsole } from './pages/ConveniosFedConsole';
import { DashboardConsole } from './pages/DashboardConsole';
import { ImportacionConsole } from './pages/ImportacionConsole';
import { MaestrosNacionalConsole } from './pages/MaestrosNacionalConsole';
import { OrganizacionConsole } from './pages/OrganizacionConsole';
import { UsuarioCrearConsole } from './pages/UsuarioCrearConsole';
import { UsuarioEditarConsole } from './pages/UsuarioEditarConsole';
import { LicenciasRedConsole } from './pages/LicenciasRedConsole';
import { SaasConfiguracionConsole } from './pages/SaasConfiguracionConsole';
import { RenovarLicenciaPage } from './pages/RenovarLicenciaPage';
import { UsuariosConsole } from './pages/UsuariosConsole';

export type AppPage =
  | 'importacion'
  | 'maestros-nacional'
  | 'convenios-fed'
  | 'calidad-datos'
  | 'dashboard'
  | 'calendario'
  | 'usuarios'
  | 'usuarios-crear'
  | 'usuarios-editar'
  | 'organizacion'
  | 'licencias-red'
  | 'saas-configuracion'
  | 'renovar-licencia'
  | 'inmunizaciones'
  | 'anemia'
  | 'suplementacion'
  | 'archivo-plano'
  | 'consulta-atenciones'
  | 'registro-cred'
  | 'seguimiento-control-cred'
  | 'produccion';

interface Props {
  page: AppPage;
  userId?: string;
}

export function App({ page, userId }: Props) {
  if (page === 'renovar-licencia') return <RenovarLicenciaPage />;
  if (page === 'dashboard') return <DashboardConsole />;
  if (page === 'calendario') return <CalendarioConsole />;
  if (page === 'usuarios') return <UsuariosConsole />;
  if (page === 'usuarios-crear') return <UsuarioCrearConsole />;
  if (page === 'usuarios-editar') return <UsuarioEditarConsole userId={userId ?? ''} />;
  if (page === 'organizacion') return <OrganizacionConsole />;
  if (page === 'licencias-red') return <LicenciasRedConsole />;
  if (page === 'saas-configuracion') return <SaasConfiguracionConsole />;
  if (page === 'maestros-nacional') return <MaestrosNacionalConsole />;
  if (page === 'convenios-fed') return <ConveniosFedConsole />;
  if (page === 'calidad-datos') return <CalidadDatosConsole />;
  if (page === 'inmunizaciones') return <InmunizacionesConsole />;
  if (page === 'anemia') return <AnemiaConsole />;
  if (page === 'suplementacion') return <SuplementacionConsole />;
  if (page === 'archivo-plano') return <ArchivoPlanoConsole />;
  if (page === 'consulta-atenciones') return <ConsultaAtencionesConsole />;
  if (page === 'registro-cred') return <RegistroCredConsole />;
  if (page === 'seguimiento-control-cred') return <SeguimientoControlCredConsole />;
  if (page === 'produccion') return <ProduccionConsole />;
  return <ImportacionConsole />;
}
