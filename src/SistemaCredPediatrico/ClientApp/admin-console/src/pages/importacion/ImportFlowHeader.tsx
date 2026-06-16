import { MetricStrip } from '../../components/MetricStrip';
import type { ImportacionContexto } from '../../types';
import { buildFlowSteps } from './importacionUtils';

interface Props {
  ctx: ImportacionContexto;
}

export function ImportFlowHeader({ ctx }: Props) {
  const steps = buildFlowSteps(ctx.staging);
  const { staging } = ctx;

  return (
    <div className="space-y-2">
      <div className="cred-panel cred-panel-pad">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div className="min-w-0">
            <p className="text-xs font-medium text-slate-800">Importar tramas HIS</p>
            <p className="mt-0.5 text-[11px] text-slate-500">
              Maestros → Nominal → Sincronizar CRED · CSV HIS (ANSI/Windows-1252 o UTF-8)
            </p>
          </div>
          <div className="flex shrink-0 flex-wrap gap-1.5">
            <a href="/HisConfig/Mapeo" className="cred-btn-ghost text-[11px]">
              <i className="fas fa-link" aria-hidden /> Mapeo IPRESS
            </a>
            <a href="/HisGestion" className="cred-btn-ghost text-[11px]">
              <i className="fas fa-database" aria-hidden /> Gestión
            </a>
          </div>
        </div>

        <ol className="mt-3 flex flex-wrap items-center gap-1">
          {steps.map((step, i) => (
            <li key={step.id} className="flex items-center gap-1">
              <span
                className={`inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-[10px] font-medium ${
                  step.done
                    ? 'bg-emerald-100 text-emerald-800'
                    : step.active
                      ? 'bg-sky-100 text-sky-800 ring-1 ring-sky-200'
                      : 'bg-slate-100 text-slate-500'
                }`}
              >
                <span
                  className={`flex h-4 w-4 items-center justify-center rounded-full text-[9px] ${
                    step.done ? 'bg-emerald-600 text-white' : 'bg-white/80 text-current'
                  }`}
                >
                  {step.done ? '✓' : step.id}
                </span>
                {step.label}
              </span>
              {i < steps.length - 1 && (
                <i className="fas fa-chevron-right text-[8px] text-slate-300" aria-hidden />
              )}
            </li>
          ))}
        </ol>
      </div>

      <MetricStrip
        items={[
          { label: 'Paciente', value: staging.pacientes.toLocaleString('es-PE') },
          { label: 'Personal', value: staging.personal.toLocaleString('es-PE') },
          { label: 'Registrador', value: staging.registradores.toLocaleString('es-PE') },
          { label: 'Nominal', value: staging.nominal.toLocaleString('es-PE') },
          { label: 'Nom. pendiente', value: staging.nominalPendiente.toLocaleString('es-PE') },
          { label: 'En sistema', value: staging.pacientesSistema.toLocaleString('es-PE') }
        ]}
      />
    </div>
  );
}
