import { ProduccionConsole } from './pages/ProduccionConsole';
import { RegistroCredConsole } from './pages/RegistroCredConsole';
import { AnemiaConsole, InmunizacionesConsole, SuplementacionConsole } from './pages/InmunizacionesConsole';
import { ArchivoPlanoConsole } from './pages/ArchivoPlanoConsole';
import { CalendarioConsole } from './pages/CalendarioConsole';
import { CalidadDatosConsole } from './pages/CalidadDatosConsole';
import { ConveniosFedConsole } from './pages/ConveniosFedConsole';
import { DashboardConsole } from './pages/DashboardConsole';
import { ImportacionConsole } from './pages/ImportacionConsole';
import { IndicadoresConsole } from './pages/IndicadoresConsole';
import { IndicadoresMaternoConsole } from './pages/IndicadoresMaternoConsole';
import { IndicadoresBucalConsole } from './pages/IndicadoresBucalConsole';
import { MaestrosNacionalConsole } from './pages/MaestrosNacionalConsole';
import { OrganizacionConsole } from './pages/OrganizacionConsole';
import { UsuarioCrearConsole } from './pages/UsuarioCrearConsole';
import { UsuarioEditarConsole } from './pages/UsuarioEditarConsole';
import { UsuariosConsole } from './pages/UsuariosConsole';

export type AppPage =
  | 'importacion'
  | 'maestros-nacional'
  | 'convenios-fed'
  | 'calidad-datos'
  | 'dashboard'
  | 'indicadores'
  | 'indicadores-materno'
  | 'indicadores-bucal'
  | 'calendario'
  | 'usuarios'
  | 'usuarios-crear'
  | 'usuarios-editar'
  | 'organizacion'
  | 'inmunizaciones'
  | 'anemia'
  | 'suplementacion'
  | 'archivo-plano'
  | 'registro-cred'
  | 'produccion';

interface Props {
  page: AppPage;
  userId?: string;
}

export function App({ page, userId }: Props) {
  if (page === 'dashboard') return <DashboardConsole />;
  if (page === 'indicadores') return <IndicadoresConsole />;
  if (page === 'indicadores-materno') return <IndicadoresMaternoConsole />;
  if (page === 'indicadores-bucal') return <IndicadoresBucalConsole />;
  if (page === 'calendario') return <CalendarioConsole />;
  if (page === 'usuarios') return <UsuariosConsole />;
  if (page === 'usuarios-crear') return <UsuarioCrearConsole />;
  if (page === 'usuarios-editar') return <UsuarioEditarConsole userId={userId ?? ''} />;
  if (page === 'organizacion') return <OrganizacionConsole />;
  if (page === 'maestros-nacional') return <MaestrosNacionalConsole />;
  if (page === 'convenios-fed') return <ConveniosFedConsole />;
  if (page === 'calidad-datos') return <CalidadDatosConsole />;
  if (page === 'inmunizaciones') return <InmunizacionesConsole />;
  if (page === 'anemia') return <AnemiaConsole />;
  if (page === 'suplementacion') return <SuplementacionConsole />;
  if (page === 'archivo-plano') return <ArchivoPlanoConsole />;
  if (page === 'registro-cred') return <RegistroCredConsole />;
  if (page === 'produccion') return <ProduccionConsole />;
  return <ImportacionConsole />;
}
