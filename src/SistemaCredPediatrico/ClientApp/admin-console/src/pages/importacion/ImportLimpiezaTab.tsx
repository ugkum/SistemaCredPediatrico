import { DeleteAction } from '../../components/DeleteAction';
import { MetricStrip } from '../../components/MetricStrip';
import type { GestionPanel } from '../../types';
import type { GestionLimpiarAccion } from '../../api/importacionClient';

interface Props {
  panel: GestionPanel;
  onLimpiar: (accion: GestionLimpiarAccion, body?: { anio: number; mes: number }) => Promise<void>;
}

export function ImportLimpiezaTab({ panel, onLimpiar }: Props) {
  return (
    <div className="space-y-2">
      <MetricStrip
        items={[
          { label: 'Staging paciente', value: panel.stagingPacientes },
          { label: 'Staging personal', value: panel.stagingPersonal },
          { label: 'Staging registrador', value: panel.stagingRegistradores },
          { label: 'Staging nominal', value: panel.stagingNominal },
          { label: 'Pacientes sistema', value: panel.pacientesImportados },
          { label: 'Controles', value: panel.controlesImportados }
        ]}
      />

      <div className="cred-panel cred-panel-pad">
        <p className="cred-section-title">Borrar tablas staging (antes de reimportar maestros)</p>
        <div className="space-y-1.5">
          <DeleteAction
            variant="danger"
            title="Eliminar los tres maestros"
            detail="Paciente, personal y registrador en staging"
            count={panel.stagingPacientes + panel.stagingPersonal + panel.stagingRegistradores}
            confirm={`¿Eliminar los tres maestros staging? (${(panel.stagingPacientes + panel.stagingPersonal + panel.stagingRegistradores).toLocaleString('es-PE')} registros)`}
            onAction={() => onLimpiar('maestros-staging')}
          />
          <DeleteAction
            title="Eliminar maestro paciente"
            detail="Tabla MAESTRO_PACIENTE en staging"
            count={panel.stagingPacientes}
            confirm={`¿Eliminar maestro paciente staging? (${panel.stagingPacientes.toLocaleString('es-PE')} registros)`}
            onAction={() => onLimpiar('pacientes-staging')}
          />
          <DeleteAction
            title="Eliminar maestro personal"
            detail="Tabla MAESTRO_PERSONAL en staging"
            count={panel.stagingPersonal}
            confirm={`¿Eliminar maestro personal staging? (${panel.stagingPersonal.toLocaleString('es-PE')} registros)`}
            onAction={() => onLimpiar('personal-staging')}
          />
          <DeleteAction
            title="Eliminar maestro registrador"
            detail="Tabla MAESTRO_REGISTRADOR en staging"
            count={panel.stagingRegistradores}
            confirm={`¿Eliminar maestro registrador staging? (${panel.stagingRegistradores.toLocaleString('es-PE')} registros)`}
            onAction={() => onLimpiar('registradores-staging')}
          />
        </div>
      </div>

      <div className="cred-panel cred-panel-pad space-y-2">
        <p className="cred-section-title">Limpieza avanzada (irreversible)</p>
        <DeleteAction
          variant="danger"
          title="Eliminar pacientes importados"
          detail="Quita pacientes y dependencias del sistema"
          count={panel.pacientesImportados}
          confirm="¿Eliminar TODOS los pacientes importados del sistema? Esta acción es irreversible."
          onAction={() => onLimpiar('pacientes-importados')}
        />

        {panel.nominalPorMes.length > 0 && (
          <>
            <p className="cred-section-title pt-1">Nominal por periodo</p>
            <div className="cred-scroll rounded border border-slate-100" style={{ maxHeight: 'min(36vh, 320px)' }}>
              <table className="cred-table">
                <thead>
                  <tr>
                    <th>Periodo</th>
                    <th>Staging</th>
                    <th>Controles</th>
                    <th>Pacientes</th>
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  {panel.nominalPorMes.map((n) => (
                    <tr key={`${n.anio}-${n.mes}`}>
                      <td>{n.periodoTexto}</td>
                      <td className="tabular-nums">{n.filasStaging}</td>
                      <td className="tabular-nums">{n.controlesProduccion}</td>
                      <td className="tabular-nums">{n.pacientesDistintos}</td>
                      <td className="text-right text-[11px]">
                        <button
                          type="button"
                          className="cred-btn-link"
                          onClick={async () => {
                            if (!window.confirm(`¿Eliminar nominal y controles de ${n.periodoTexto}?`)) return;
                            await onLimpiar('nominal-mes', { anio: n.anio, mes: n.mes });
                          }}
                        >
                          Eliminar periodo
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </>
        )}
      </div>
    </div>
  );
}
