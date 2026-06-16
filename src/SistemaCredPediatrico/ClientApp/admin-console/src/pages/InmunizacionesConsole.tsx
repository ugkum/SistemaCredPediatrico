import { SeguimientoModuloConsole } from './SeguimientoModuloConsole';

export function InmunizacionesConsole() {
  return (
    <SeguimientoModuloConsole
      modulo="vacunas"
      titulo="Inmunizaciones — RN a 5 años"
      subtitulo="Esquema por edad (BCG, Pentavalente, IPV, SPR…)"
    />
  );
}

export function AnemiaConsole() {
  return (
    <SeguimientoModuloConsole
      modulo="anemia"
      titulo="Anemia — tamizaje y tratamiento"
      subtitulo="Hb 6M, 9M, 12M, 24M · D509 LEV/MOD/SEV"
    />
  );
}

export function SuplementacionConsole() {
  return (
    <SeguimientoModuloConsole
      modulo="suplementacion"
      titulo="Suplementación — hierro y Vit A"
      subtitulo="SF/PO 4-11M · TA · Vitamina A COQUITO"
    />
  );
}
