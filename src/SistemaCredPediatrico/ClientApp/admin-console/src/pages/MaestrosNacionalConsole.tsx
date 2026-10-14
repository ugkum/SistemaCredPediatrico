import { useCallback, useEffect, useRef, useState } from 'react';

import { maestrosNacionalApi } from '../api/maestrosNacionalClient';

import { JobProgress } from '../components/JobProgress';

import { MetricStrip } from '../components/MetricStrip';

import { Toast } from '../components/Toast';

import type { MaestrosNacionalContexto, MaestrosNacionalProgreso, SyncOrganizacionEstado } from '../types';



export function MaestrosNacionalConsole() {

  const [ctx, setCtx] = useState<MaestrosNacionalContexto | null>(null);

  const [progreso, setProgreso] = useState<MaestrosNacionalProgreso | null>(null);

  const [syncEstado, setSyncEstado] = useState<SyncOrganizacionEstado | null>(null);

  const [loading, setLoading] = useState(false);

  const [uploading, setUploading] = useState(false);

  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);

  const folderInputRef = useRef<HTMLInputElement>(null);



  const refresh = useCallback(async () => {

    const c = await maestrosNacionalApi.contexto();

    setCtx(c);

    if (c.cargaActivaId) setProgreso(await maestrosNacionalApi.progreso(c.cargaActivaId));

    else setProgreso(null);

  }, []);



  const refreshSync = useCallback(async () => {

    const e = await maestrosNacionalApi.syncEstado();

    setSyncEstado(e);

    return e;

  }, []);



  useEffect(() => {

    refresh().catch((e) => setToast({ type: 'err', msg: e.message }));

    refreshSync().catch(() => {});

  }, [refresh, refreshSync]);



  useEffect(() => {

    if (!ctx?.cargaActivaId) return;

    const id = setInterval(() => refresh().catch(() => {}), 2500);

    return () => clearInterval(id);

  }, [ctx?.cargaActivaId, refresh]);



  useEffect(() => {

    if (!syncEstado?.enProceso) return;

    const id = setInterval(() => {

      refreshSync()

        .then((e) => {

          if (e.completado && !e.enProceso) {

            if (e.error) setToast({ type: 'err', msg: e.error });

            else if (e.mensaje) setToast({ type: 'ok', msg: e.mensaje });

          }

        })

        .catch(() => {});

    }, 2500);

    return () => clearInterval(id);

  }, [syncEstado?.enProceso, refreshSync]);



  const notify = (msg: string, type: 'ok' | 'err' = 'ok') => {

    setToast({ type, msg });

    setTimeout(() => setToast(null), 5000);

  };



  const busy = !!ctx?.cargaActivaId && progreso && !progreso.completado;

  const syncBusy = !!syncEstado?.enProceso;



  const run = async (fn: () => Promise<{ mensaje: string }>) => {

    setLoading(true);

    try {

      notify((await fn()).mensaje);

      await refresh();

    } catch (e) {

      notify(e instanceof Error ? e.message : 'Error', 'err');

    } finally {

      setLoading(false);

    }

  };



  const onSyncOrganizacion = async () => {

    setLoading(true);

    try {

      const res = await maestrosNacionalApi.sincronizarOrganizacion();

      notify(res.mensaje);

      await refreshSync();

    } catch (e) {

      notify(e instanceof Error ? e.message : 'Error', 'err');

    } finally {

      setLoading(false);

    }

  };



  const onFolderSelected = async (e: React.ChangeEvent<HTMLInputElement>) => {

    const files = e.target.files;

    if (!files?.length) return;

    setUploading(true);

    try {

      const res = await maestrosNacionalApi.subirYCargar(files);

      notify(res.mensaje);

      await refresh();

    } catch (err) {

      notify(err instanceof Error ? err.message : 'Error al subir CSV', 'err');

    } finally {

      setUploading(false);

      e.target.value = '';

    }

  };



  return (

    <div className="cred-shell">

      {toast && <Toast type={toast.type} message={toast.msg} />}



      {ctx && (

        <MetricStrip

          items={[

            { label: 'IPRESS', value: ctx.ultimaCarga?.establecimientos ?? '—' },

            { label: 'UPS', value: ctx.ultimaCarga?.ups ?? '—' },

            { label: 'CPMS', value: ctx.ultimaCarga?.cpms ?? '—' },

            { label: 'Catálogos', value: ctx.ultimaCarga?.catalogos ?? '—' },

            { label: 'Estado', value: ctx.cargados ? 'OK' : 'Pend.' }

          ]}

        />

      )}



      <div className="cred-panel cred-panel-pad space-y-2">

        <p className="text-[11px] text-slate-500">

          Seleccione la carpeta <strong>MaestrosHisCsv</strong> de su PC (ej.{' '}

          <code className="text-slate-600">C:\HISMINSA\MaestrosHisCsv</code>). El navegador sube los CSV al servidor y luego carga.

        </p>



        <div className="flex flex-wrap items-center justify-between gap-2">

          <p className="truncate text-[10px] text-slate-400">

            Servidor: <code>{ctx?.carpeta ?? '…'}</code>

            {ctx && ctx.archivos.length > 0 && ` · ${ctx.archivos.length} CSV`}

          </p>

          <div className="flex flex-wrap gap-1">

            <input

              ref={folderInputRef}

              type="file"

              className="hidden"

              // @ts-expect-error webkitdirectory para elegir carpeta en Chrome/Edge

              webkitdirectory=""

              directory=""

              multiple

              accept=".csv"

              disabled={loading || uploading || !!busy || syncBusy}

              onChange={onFolderSelected}

            />

            <button

              type="button"

              className="cred-btn-primary"

              disabled={loading || uploading || !!busy || syncBusy}

              onClick={() => folderInputRef.current?.click()}

            >

              {uploading ? 'Subiendo CSV…' : busy ? 'Cargando…' : syncBusy ? 'Sincronizando…' : 'Seleccionar carpeta HIS'}

            </button>

            {ctx && ctx.archivos.length > 0 && (

              <button

                type="button"

                className="cred-btn-ghost"

                disabled={loading || uploading || !!busy || syncBusy}

                onClick={() => run(async () => maestrosNacionalApi.cargarTodos())}

              >

                Recargar CSV del servidor

              </button>

            )}

            <button

              type="button"

              className="cred-btn-ghost"

              disabled={loading || uploading || !!busy || syncBusy}

              onClick={onSyncOrganizacion}

            >

              {syncBusy ? 'Sync en curso…' : 'Sync organización'}

            </button>

          </div>

        </div>



        {syncBusy && (

          <JobProgress

            fase="Sincronizando redes, microredes e IPRESS (~20.000 registros)..."

            pct={0}

            active

            color="green"

          />

        )}



        {progreso && (

          <>

            <JobProgress

              fase={progreso.faseActual}

              pct={progreso.progresoPorcentaje}

              error={progreso.estado === 'Error' ? progreso.mensajeError : undefined}

              active={!!busy}

              color="blue"

            />

            {busy && (

              <div className="flex flex-wrap items-center justify-between gap-2">

                <div className="flex flex-wrap gap-3 text-[10px] text-slate-500">

                  <span>Est: {progreso.establecimientos}</span>

                  <span>UPS: {progreso.ups}</span>

                  <span>CPMS: {progreso.cpms}</span>

                  <span>Cat: {progreso.catalogos}</span>

                </div>

                <button

                  type="button"

                  className="cred-btn-ghost text-red-600"

                  onClick={() => run(maestrosNacionalApi.cancelarCarga)}

                >

                  Cancelar carga

                </button>

              </div>

            )}

          </>

        )}

      </div>



      {ctx && ctx.archivos.length > 0 && (

        <div className="cred-panel cred-scroll cred-panel-pad" style={{ maxHeight: 'min(35vh, 280px)' }}>

          <p className="mb-1 text-[10px] font-medium uppercase tracking-wide text-slate-400">

            CSV en servidor ({ctx.archivos.length})

          </p>

          <ul className="space-y-0.5 font-mono text-[11px] text-slate-600">

            {ctx.archivos.map((f) => (

              <li key={f} className="truncate">

                {f}

              </li>

            ))}

          </ul>

        </div>

      )}

    </div>

  );

}


