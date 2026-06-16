import { useCallback, useEffect, useState } from 'react';
import { importacionApi, type GestionLimpiarAccion, type LimpiarNominalMesBody } from '../api/importacionClient';
import { ActiveJobBanner } from '../components/ActiveJobBanner';
import { HistorialTable } from '../components/HistorialTable';
import { TabBar } from '../components/TabBar';
import { Toast } from '../components/Toast';
import { useToast } from '../hooks/useToast';
import type { GestionPanel, HistorialItem, ImportacionContexto, ImportacionTab } from '../types';
import { ImportFlowHeader } from './importacion/ImportFlowHeader';
import { ImportLimpiezaTab } from './importacion/ImportLimpiezaTab';
import { ImportMaestrosTab } from './importacion/ImportMaestrosTab';
import { ImportNominalTab } from './importacion/ImportNominalTab';
import {
  anyJobBusy,
  IMPORT_TABS,
  jobBusy,
  parseImportTabFromUrl,
  stagingTotal,
  syncImportTabToUrl
} from './importacion/importacionUtils';

function ImportacionSkeleton() {
  return (
    <div className="space-y-2 animate-pulse">
      <div className="cred-panel h-20" />
      <div className="grid grid-cols-6 gap-2">
        {Array.from({ length: 6 }).map((_, i) => (
          <div key={i} className="cred-panel h-12" />
        ))}
      </div>
      <div className="cred-panel h-48" />
    </div>
  );
}

export function ImportacionConsole() {
  const { toast, notify } = useToast();
  const [tab, setTab] = useState<ImportacionTab>(() => parseImportTabFromUrl() ?? 'maestros');
  const [ctx, setCtx] = useState<ImportacionContexto | null>(null);
  const [panel, setPanel] = useState<GestionPanel | null>(null);
  const [historial, setHistorial] = useState<HistorialItem[]>([]);
  const [loading, setLoading] = useState(true);

  const refresh = useCallback(async () => {
    const [c, h] = await Promise.all([importacionApi.contexto(), importacionApi.historial()]);
    setCtx(c);
    setHistorial(h);
    if (tab === 'limpieza') setPanel(await importacionApi.panel());
  }, [tab]);

  useEffect(() => {
    setLoading(true);
    refresh()
      .catch((e) => notify(e instanceof Error ? e.message : 'Error al cargar', 'err'))
      .finally(() => setLoading(false));
  }, [refresh, notify]);

  useEffect(() => {
    if (!anyJobBusy(ctx)) return;
    const id = window.setInterval(() => refresh().catch(() => {}), 2500);
    return () => window.clearInterval(id);
  }, [ctx, refresh]);

  useEffect(() => {
    if (tab === 'limpieza' && !panel) {
      importacionApi.panel().then(setPanel).catch((e) => notify(e.message, 'err'));
    }
  }, [tab, panel, notify]);

  useEffect(() => {
    syncImportTabToUrl(tab);
  }, [tab]);

  const refreshPanel = async () => {
    setPanel(await importacionApi.panel());
    await refresh();
  };

  const handleSync = async () => {
    const r = await importacionApi.sincronizarCred();
    notify(r.mensaje);
    await refresh();
  };

  const handleLimpiar = async (accion: GestionLimpiarAccion, body?: LimpiarNominalMesBody) => {
    const r = await importacionApi.limpiar(accion, body);
    notify(r.mensaje);
    await refreshPanel();
  };

  const tabLabels = IMPORT_TABS.map((t) => {
    let suffix = '';
    if (t.id === 'historial' && historial.length) suffix = ` (${historial.length})`;
    if (t.id === 'limpieza' && panel) suffix = ` (${stagingTotal(panel).toLocaleString('es-PE')})`;
    return { id: t.id, label: `${t.label}${suffix}` };
  });

  const statusChips = ctx ? (
    <>
      {!ctx.maestrosCargados && (
        <span className="cred-chip-warn" title="SuperAdmin debe cargar catálogo maestros UGKUM INNOVA">
          Catálogo maestros UGKUM pendiente
        </span>
      )}
      {ctx.mapeoPendientes > 0 && (
        <a href="/HisConfig/Mapeo" className="cred-chip-warn hover:underline">
          {ctx.mapeoPendientes} IPRESS sin mapear
        </a>
      )}
      {ctx.maestrosCargados && (
        <span className="cred-chip-ok">{ctx.maestrosEstablecimientos ?? 0} establecimientos HIS</span>
      )}
    </>
  ) : null;

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      {loading && !ctx && <ImportacionSkeleton />}

      {ctx && (
        <>
          <ImportFlowHeader ctx={ctx} />

          {ctx.trabajoActivo && jobBusy(ctx.trabajoActivo) && (
            <ActiveJobBanner
              job={ctx.trabajoActivo}
              onCancel={async () => {
                const r = await importacionApi.cancelar(ctx.trabajoActivo!.idImportacion);
                notify(r.mensaje);
                await refresh();
              }}
            />
          )}

          <TabBar tabs={tabLabels} active={tab} onChange={(id) => setTab(id as ImportacionTab)} trailing={statusChips} />

          {tab === 'maestros' && (
            <ImportMaestrosTab
              ctx={ctx}
              historial={historial}
              onSync={handleSync}
              onUploadMaestro={async (api, label, file) => {
                await importacionApi.subirMaestro(api, file);
                notify(`Carga de ${label} iniciada`);
                await refresh();
              }}
            />
          )}

          {tab === 'nominal' && (
            <ImportNominalTab
              ctx={ctx}
              historial={historial}
              onSync={handleSync}
              onUploadNominal={async (file) => {
                await importacionApi.subirNominal(file);
                notify('Nominal cargado en staging');
                await refresh();
              }}
            />
          )}

          {tab === 'limpieza' && panel && <ImportLimpiezaTab panel={panel} onLimpiar={handleLimpiar} />}

          {tab === 'historial' && (
            <HistorialTable items={historial} maxHeight="min(65vh, 520px)" searchable />
          )}
        </>
      )}
    </div>
  );
}
