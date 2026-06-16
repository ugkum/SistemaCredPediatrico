import { useCallback, useEffect, useState } from 'react';
import { fedApi } from '../api/fedClient';
import { FedCriteriosChips } from '../components/FedCriteriosChips';
import { MetricStrip } from '../components/MetricStrip';
import { PaginacionBar } from '../components/PaginacionBar';
import { TabBar } from '../components/TabBar';
import { Toast } from '../components/Toast';
import type {
  FedConveniosContexto,
  FedPadronHisComparePagina,
  FedSi02Pagina
} from '../types';

const MESES = [
  'Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio',
  'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'
];

const AREAS = [
  { id: 'ped', label: 'FED Pediátrico' },
  { id: 'mat', label: 'FED Materno' }
];

const MODULOS_PED = [
  { id: 'si02', label: 'SI-02 Hierro' },
  { id: 'mc03', label: 'MC-03 Paquete RN' },
  { id: 'mc02', label: 'MC-02 Paquete <12M' },
  { id: 'compare', label: 'Conciliación padrón-HIS' }
];

const MODULOS_MAT = [
  { id: 'si01', label: 'SI-01 Hierro gestante' },
  { id: 'si03', label: 'SI-03 Adolescente' },
  { id: 'vi01', label: 'VI-01 Violencia' },
  { id: 'mc01', label: 'MC-01 Paquete gestante' }
];

const FICHAS_SI01 = [
  { id: 'SI-01.01', label: 'SI-01.01 Captación' },
  { id: 'SI-01.02', label: 'SI-01.02 Anemia' },
  { id: 'SI-01.03', label: 'SI-01.03 Sin anemia' }
];

const FICHAS_SI03 = [
  { id: 'SI-03.01', label: 'SI-03.01 Dosaje Hb' },
  { id: 'SI-03.02', label: 'SI-03.02 Prestaciones' }
];

const FICHAS_VI01 = [
  { id: 'VI-01.01', label: 'VI-01.01 Tamizaje +' },
  { id: 'VI-01.02', label: 'VI-01.02 Paquete CSM' }
];

const FICHAS_MC01 = [
  { id: 'depto', label: 'MC-01 Depto' },
  { id: 'q1q2', label: 'MC-01 Q1-Q2' }
] as const;

const FICHAS = [
  { id: 'SI-02.01', label: 'SI-02.01 CP 4M+Hb6M' },
  { id: 'SI-02.02', label: 'SI-02.02 Premat/BPN' },
  { id: 'SI-02.03', label: 'SI-02.03 Con anemia' },
  { id: 'SI-02.04', label: 'SI-02.04 Sin anemia' }
];

const ESTADOS_COMPARE = [
  { id: '', label: 'Todos' },
  { id: 'ACTUALIZAR_DNI', label: 'Actualizar DNI' },
  { id: 'SIN_COINCIDENCIA', label: 'Sin coincidencia' },
  { id: 'COINCIDE', label: 'Coincide' },
  { id: 'DOC_DIFIERE', label: 'Doc difiere' }
];

function estadoBadge(estado: string) {
  if (estado === 'ACTUALIZAR_DNI') return 'bg-amber-100 text-amber-900';
  if (estado === 'SIN_COINCIDENCIA') return 'bg-slate-100 text-slate-600';
  if (estado === 'COINCIDE' || estado === 'COINCIDE_CNV') return 'bg-emerald-100 text-emerald-800';
  if (estado === 'DOC_DIFIERE') return 'bg-red-100 text-red-700';
  return 'bg-slate-100 text-slate-600';
}

export function ConveniosFedConsole() {
  const hoy = new Date();
  const [area, setArea] = useState('ped');
  const [modulo, setModulo] = useState('si02');
  const [ctx, setCtx] = useState<FedConveniosContexto | null>(null);
  const [ficha, setFicha] = useState('SI-02.01');
  const [anio, setAnio] = useState(hoy.getFullYear());
  const [mes, setMes] = useState(hoy.getMonth() + 1);
  const [idPadron, setIdPadron] = useState<number | undefined>();
  const [filtroMicro, setFiltroMicro] = useState<number | undefined>();
  const [filtroIpress, setFiltroIpress] = useState<number | undefined>();
  const [estadoCompare, setEstadoCompare] = useState('');
  const [pagina, setPagina] = useState(1);
  const [data, setData] = useState<FedSi02Pagina | null>(null);
  const [mc03Data, setMc03Data] = useState<FedSi02Pagina | null>(null);
  const [mc02Data, setMc02Data] = useState<FedSi02Pagina | null>(null);
  const [mc01Data, setMc01Data] = useState<FedSi02Pagina | null>(null);
  const [si01Data, setSi01Data] = useState<FedSi02Pagina | null>(null);
  const [si03Data, setSi03Data] = useState<FedSi02Pagina | null>(null);
  const [vi01Data, setVi01Data] = useState<FedSi02Pagina | null>(null);
  const [fichaSi01, setFichaSi01] = useState('SI-01.01');
  const [fichaSi03, setFichaSi03] = useState('SI-03.01');
  const [fichaVi01, setFichaVi01] = useState('VI-01.01');
  const [compareData, setCompareData] = useState<FedPadronHisComparePagina | null>(null);
  const [loading, setLoading] = useState(false);
  const [uploading, setUploading] = useState(false);
  const [fichaMc01, setFichaMc01] = useState<'depto' | 'q1q2'>('depto');
  const [quintilResumen, setQuintilResumen] = useState<{ totalDistritos: number; distritosQ1Q2: number } | null>(null);
  const [uploadingQuintiles, setUploadingQuintiles] = useState(false);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);

  const notify = (msg: string, type: 'ok' | 'err' = 'ok') => {
    setToast({ type, msg });
    setTimeout(() => setToast(null), 5000);
  };

  const cargarContexto = useCallback(async (micro?: number) => {
    const c = await fedApi.contexto(micro);
    setCtx(c);
    setIdPadron((prev) => prev ?? c.padronActivoId);
    setAnio(c.anioDefault);
    setMes(c.mesDefault);
    return c;
  }, []);

  useEffect(() => {
    cargarContexto(filtroMicro).catch(() => notify('No se pudo cargar contexto FED', 'err'));
  }, [cargarContexto, filtroMicro]);

  const evaluar = useCallback(async () => {
    if (!idPadron) return;
    setLoading(true);
    try {
      const res = await fedApi.evaluarSi02({
        ficha, anio, mes, idPadron, filtroMicro, filtroIpress, pagina, tamano: 50
      });
      setData(res);
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error al evaluar', 'err');
    } finally {
      setLoading(false);
    }
  }, [ficha, anio, mes, idPadron, filtroMicro, filtroIpress, pagina]);

  const evaluarMc03 = useCallback(async () => {
    if (!idPadron) return;
    setLoading(true);
    try {
      const res = await fedApi.evaluarMc03({
        anio, mes, idPadron, filtroMicro, filtroIpress, pagina, tamano: 50
      });
      setMc03Data(res);
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error al evaluar MC-03', 'err');
    } finally {
      setLoading(false);
    }
  }, [anio, mes, idPadron, filtroMicro, filtroIpress, pagina]);

  const evaluarMc02 = useCallback(async () => {
    if (!idPadron) return;
    setLoading(true);
    try {
      const res = await fedApi.evaluarMc02({
        anio, mes, idPadron, filtroMicro, filtroIpress, pagina, tamano: 50
      });
      setMc02Data(res);
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error al evaluar MC-02', 'err');
    } finally {
      setLoading(false);
    }
  }, [anio, mes, idPadron, filtroMicro, filtroIpress, pagina]);

  useEffect(() => {
    if (area !== 'mat') return;
    fedApi.resumenQuintiles()
      .then(setQuintilResumen)
      .catch(() => setQuintilResumen(null));
  }, [area]);

  const evaluarMc01 = useCallback(async () => {
    setLoading(true);
    try {
      const res = await fedApi.evaluarMc01({
        anio, mes, variante: fichaMc01, filtroMicro, filtroIpress, pagina, tamano: 50
      });
      setMc01Data(res);
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error al evaluar MC-01', 'err');
    } finally {
      setLoading(false);
    }
  }, [anio, mes, fichaMc01, filtroMicro, filtroIpress, pagina]);

  const evaluarSi01 = useCallback(async () => {
    setLoading(true);
    try {
      const res = await fedApi.evaluarSi01({
        ficha: fichaSi01, anio, mes, filtroMicro, filtroIpress, pagina, tamano: 50
      });
      setSi01Data(res);
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error al evaluar SI-01', 'err');
    } finally {
      setLoading(false);
    }
  }, [fichaSi01, anio, mes, filtroMicro, filtroIpress, pagina]);

  const evaluarSi03 = useCallback(async () => {
    setLoading(true);
    try {
      const res = await fedApi.evaluarSi03({
        ficha: fichaSi03, anio, mes, filtroMicro, filtroIpress, pagina, tamano: 50
      });
      setSi03Data(res);
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error al evaluar SI-03', 'err');
    } finally {
      setLoading(false);
    }
  }, [fichaSi03, anio, mes, filtroMicro, filtroIpress, pagina]);

  const evaluarVi01 = useCallback(async () => {
    setLoading(true);
    try {
      const res = await fedApi.evaluarVi01({
        ficha: fichaVi01, anio, mes, filtroMicro, filtroIpress, pagina, tamano: 50
      });
      setVi01Data(res);
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error al evaluar VI-01', 'err');
    } finally {
      setLoading(false);
    }
  }, [fichaVi01, anio, mes, filtroMicro, filtroIpress, pagina]);

  const comparar = useCallback(async () => {
    if (!idPadron) return;
    setLoading(true);
    try {
      const res = await fedApi.compararPadronHis({
        idPadron, filtroMicro, filtroIpress,
        estado: estadoCompare || undefined, pagina, tamano: 50
      });
      setCompareData(res);
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error al comparar', 'err');
    } finally {
      setLoading(false);
    }
  }, [idPadron, filtroMicro, filtroIpress, estadoCompare, pagina]);

  useEffect(() => {
    if (area === 'mat') {
      if (modulo === 'mc01') evaluarMc01();
      else if (modulo === 'si01') evaluarSi01();
      else if (modulo === 'si03') evaluarSi03();
      else if (modulo === 'vi01') evaluarVi01();
      return;
    }
    if (!idPadron) return;
    if (modulo === 'si02') evaluar();
    else if (modulo === 'mc03') evaluarMc03();
    else if (modulo === 'mc02') evaluarMc02();
    else comparar();
  }, [area, modulo, fichaMc01, fichaSi01, fichaSi03, fichaVi01, evaluar, evaluarMc03, evaluarMc02, evaluarMc01, evaluarSi01, evaluarSi03, evaluarVi01, comparar, idPadron]);

  const onUpload = async (file: File) => {
    setUploading(true);
    try {
      const res = await fedApi.importarPadron(file);
      notify(`Padrón cargado: ${res.filasDenominador} niños con DNI/CNV de ${res.totalFilas} filas`);
      await cargarContexto(filtroMicro);
      setIdPadron(res.idImportacion);
      setPagina(1);
    } catch (e) {
      notify(e instanceof Error ? e.message : 'Error al importar', 'err');
    } finally {
      setUploading(false);
    }
  };

  const onMicroChange = (v: number | undefined) => {
    setFiltroMicro(v);
    setFiltroIpress(undefined);
    setPagina(1);
  };

  const res = data?.resumen;
  const resMc03 = mc03Data?.resumen;
  const resMc02 = mc02Data?.resumen;
  const resMc01 = mc01Data?.resumen;
  const resSi01 = si01Data?.resumen;
  const resSi03 = si03Data?.resumen;
  const resVi01 = vi01Data?.resumen;
  const mostrarMicro = (ctx?.rol === 'JefeRed' || ctx?.rol === 'Informatica') && (ctx?.microredes?.length ?? 0) > 0;
  const mostrarIpress = (ctx?.ipress?.length ?? 0) > 0;

  const filtrosOrg = (
    <>
      {mostrarMicro && (
        <label className="flex flex-col gap-0.5">
          <span className="text-[10px] font-medium uppercase text-slate-400">Microred</span>
          <select
            className="max-w-[10rem] rounded border border-slate-200 px-2 py-1 text-xs"
            value={filtroMicro ?? ''}
            onChange={(e) => onMicroChange(e.target.value ? Number(e.target.value) : undefined)}
          >
            <option value="">Todas</option>
            {ctx!.microredes!.map((m) => (
              <option key={m.id} value={m.id}>{m.nombre}</option>
            ))}
          </select>
        </label>
      )}
      {mostrarIpress && (
        <label className="flex flex-col gap-0.5">
          <span className="text-[10px] font-medium uppercase text-slate-400">IPRESS</span>
          <select
            className="max-w-[12rem] rounded border border-slate-200 px-2 py-1 text-xs"
            value={filtroIpress ?? ''}
            onChange={(e) => { setFiltroIpress(e.target.value ? Number(e.target.value) : undefined); setPagina(1); }}
          >
            <option value="">Todas</option>
            {ctx!.ipress!.map((i) => (
              <option key={i.id} value={i.id}>{i.nombre}</option>
            ))}
          </select>
        </label>
      )}
    </>
  );

  return (
    <div className="cred-shell space-y-2">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <p className="text-xs font-semibold text-slate-800">Convenios FED</p>
            <p className="mt-0.5 text-[11px] text-slate-500">
              Padrón nominal (denominador) + HIS MINSA (numerador)
            </p>
          </div>
          <label className="cred-btn-primary cursor-pointer text-xs">
            {uploading ? 'Importando…' : 'Subir padrón Excel'}
            <input
              type="file"
              accept=".xlsx,.xlsm"
              className="hidden"
              disabled={uploading}
              onChange={(e) => {
                const f = e.target.files?.[0];
                if (f) onUpload(f);
                e.target.value = '';
              }}
            />
          </label>
        </div>

        {ctx && ctx.padrones.length > 0 && area === 'ped' && (
          <div className="mt-3 flex flex-wrap items-end gap-2 border-t border-slate-100 pt-3">
            <label className="flex flex-col gap-0.5">
              <span className="text-[10px] font-medium uppercase text-slate-400">Padrón activo</span>
              <select
                className="max-w-xs rounded border border-slate-200 px-2 py-1 text-xs"
                value={idPadron ?? ''}
                onChange={(e) => { setIdPadron(Number(e.target.value)); setPagina(1); }}
              >
                {ctx.padrones.map((p) => (
                  <option key={p.idImportacion} value={p.idImportacion}>
                    {p.archivoNombre ?? `#${p.idImportacion}`} — {p.filasDenominador} denom. ({new Date(p.fechaCarga).toLocaleDateString('es-PE')})
                  </option>
                ))}
              </select>
            </label>
            {filtrosOrg}
          </div>
        )}

        {!idPadron && area === 'ped' && (
          <p className="mt-3 rounded border border-amber-200 bg-amber-50 px-3 py-2 text-xs text-amber-900">
            Suba el archivo <strong>PADRON ACTUALIZADO.xlsx</strong> (pestaña Padron_Nominal, encabezado fila 5).
          </p>
        )}
      </div>

      <TabBar
        tabs={AREAS}
        active={area}
        onChange={(id) => {
          setArea(id);
          setModulo(id === 'mat' ? 'si01' : 'si02');
          setPagina(1);
        }}
      />

      {(area === 'mat' || idPadron) && (
        <>
          <TabBar
            tabs={area === 'mat' ? MODULOS_MAT : MODULOS_PED}
            active={modulo}
            onChange={(id) => { setModulo(id); setPagina(1); }}
          />

          {modulo === 'si02' && (
            <>
              <TabBar tabs={FICHAS} active={ficha} onChange={(id) => { setFicha(id); setPagina(1); }} />

              <div className="cred-panel cred-panel-pad flex flex-wrap items-end gap-2">
                <label className="flex flex-col gap-0.5">
                  <span className="text-[10px] font-medium uppercase text-slate-400">Año</span>
                  <select className="rounded border border-slate-200 px-2 py-1 text-xs" value={anio} onChange={(e) => { setAnio(Number(e.target.value)); setPagina(1); }}>
                    {[anio - 1, anio, anio + 1].map((y) => <option key={y} value={y}>{y}</option>)}
                  </select>
                </label>
                <label className="flex flex-col gap-0.5">
                  <span className="text-[10px] font-medium uppercase text-slate-400">Mes</span>
                  <select className="rounded border border-slate-200 px-2 py-1 text-xs" value={mes} onChange={(e) => { setMes(Number(e.target.value)); setPagina(1); }}>
                    {MESES.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
                  </select>
                </label>
                <button type="button" className="cred-btn-primary text-xs" disabled={loading} onClick={() => evaluar()}>
                  {loading ? '…' : 'Actualizar'}
                </button>
                <a
                  className="cred-btn-ghost text-xs no-underline"
                  href={fedApi.exportarSi02({ ficha, anio, mes, idPadron, filtroMicro, filtroIpress })}
                  download
                >
                  Exportar Excel
                </a>
              </div>

              {res && (
                <MetricStrip
                  items={[
                    { label: 'Denominador', value: res.denominador },
                    { label: 'Numerador', value: res.numerador },
                    { label: '% avance', value: `${res.porcentaje}%` },
                    { label: 'Periodo', value: res.periodoTexto }
                  ]}
                />
              )}

              {res && (
                <p className="px-1 text-[11px] text-slate-500">{res.titulo} · {res.metaTexto}</p>
              )}

              <div className="cred-panel cred-panel-pad p-0 overflow-hidden">
                <div className="cred-scroll" style={{ maxHeight: 'min(62vh, 560px)' }}>
                  <table className="cred-table min-w-[960px] text-[11px]">
                    <thead>
                      <tr>
                        <th>Microred</th>
                        <th>IPRESS</th>
                        <th>Doc</th>
                        <th>Niño</th>
                        <th>F.Nac</th>
                        <th>Edad días</th>
                        <th>Cumple</th>
                        <th>Detalle / qué falta</th>
                      </tr>
                    </thead>
                    <tbody>
                      {!data?.items.length && (
                        <tr>
                          <td colSpan={8} className="py-10 text-center text-slate-400">
                            {loading ? 'Evaluando…' : 'Sin niños en denominador para este mes/ficha'}
                          </td>
                        </tr>
                      )}
                      {data?.items.map((f) => (
                        <tr key={`${f.numDoc}-${f.nombreCompleto}`} className={f.cumple ? '' : 'bg-red-50/30'}>
                          <td className="max-w-[6rem] truncate text-[10px]" title={f.microred}>{f.microred ?? '—'}</td>
                          <td className="max-w-[8rem] truncate text-[10px]" title={f.establecimiento}>{f.establecimiento ?? '—'}</td>
                          <td className="whitespace-nowrap font-mono text-[10px]">{f.tipoDoc} {f.numDoc}</td>
                          <td className="font-medium">{f.nombreCompleto}</td>
                          <td className="tabular-nums">{f.fechaNacimiento ?? '—'}</td>
                          <td className="text-center tabular-nums">{f.edadDias}</td>
                          <td className="text-center">
                            {f.cumple ? (
                              <span className="rounded bg-emerald-100 px-1.5 py-0.5 text-[10px] font-medium text-emerald-800">Sí</span>
                            ) : (
                              <span className="rounded bg-red-100 px-1.5 py-0.5 text-[10px] font-medium text-red-700">No</span>
                            )}
                          </td>
                          <td className="max-w-md text-[10px] text-slate-600">
                            <span className="block">{f.detalleCumplimiento}</span>
                            <FedCriteriosChips criterios={f.criterios} />
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
                {data && data.total > 0 && (
                  <PaginacionBar pagina={pagina} total={data.total} tamano={data.tamano} onChange={setPagina} />
                )}
              </div>
            </>
          )}

          {modulo === 'mc03' && (
            <>
              <div className="cred-panel cred-panel-pad flex flex-wrap items-end gap-2">
                <label className="flex flex-col gap-0.5">
                  <span className="text-[10px] font-medium uppercase text-slate-400">Año</span>
                  <select className="rounded border border-slate-200 px-2 py-1 text-xs" value={anio} onChange={(e) => { setAnio(Number(e.target.value)); setPagina(1); }}>
                    {[anio - 1, anio, anio + 1].map((y) => <option key={y} value={y}>{y}</option>)}
                  </select>
                </label>
                <label className="flex flex-col gap-0.5">
                  <span className="text-[10px] font-medium uppercase text-slate-400">Mes</span>
                  <select className="rounded border border-slate-200 px-2 py-1 text-xs" value={mes} onChange={(e) => { setMes(Number(e.target.value)); setPagina(1); }}>
                    {MESES.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
                  </select>
                </label>
                <button type="button" className="cred-btn-primary text-xs" disabled={loading} onClick={() => evaluarMc03()}>
                  {loading ? '…' : 'Actualizar'}
                </button>
                <a
                  className="cred-btn-ghost text-xs no-underline"
                  href={fedApi.exportarMc03({ anio, mes, idPadron, filtroMicro, filtroIpress })}
                  download
                >
                  Exportar Excel
                </a>
              </div>

              {ctx?.fichaMc03 && (
                <p className="px-1 text-[11px] text-slate-500">
                  <strong>{ctx.fichaMc03.codigo}</strong> — {ctx.fichaMc03.titulo} · {ctx.fichaMc03.meta}
                </p>
              )}

              {resMc03 && (
                <MetricStrip
                  items={[
                    { label: 'Denominador', value: resMc03.denominador },
                    { label: 'Numerador', value: resMc03.numerador },
                    { label: '% avance', value: `${resMc03.porcentaje}%` },
                    { label: 'Periodo', value: resMc03.periodoTexto }
                  ]}
                />
              )}

              <p className="px-1 text-[10px] text-slate-400">
                Denominador: RN que cumplen 29 días en el mes · SIS/Sin seguro · Excluye prematuro/BPN (requiere CNV en línea).
              </p>

              <div className="cred-panel cred-panel-pad p-0 overflow-hidden">
                <div className="cred-scroll" style={{ maxHeight: 'min(62vh, 560px)' }}>
                  <table className="cred-table min-w-[960px] text-[11px]">
                    <thead>
                      <tr>
                        <th>Microred</th>
                        <th>IPRESS</th>
                        <th>Doc</th>
                        <th>Niño</th>
                        <th>F.Nac</th>
                        <th>Edad días</th>
                        <th>Cumple</th>
                        <th>Detalle / qué falta</th>
                      </tr>
                    </thead>
                    <tbody>
                      {!mc03Data?.items.length && (
                        <tr>
                          <td colSpan={8} className="py-10 text-center text-slate-400">
                            {loading ? 'Evaluando…' : 'Sin RN de 29 días en denominador para este mes'}
                          </td>
                        </tr>
                      )}
                      {mc03Data?.items.map((f) => (
                        <tr key={`mc03-${f.numDoc}-${f.nombreCompleto}`} className={f.cumple ? '' : 'bg-red-50/30'}>
                          <td className="max-w-[6rem] truncate text-[10px]" title={f.microred}>{f.microred ?? '—'}</td>
                          <td className="max-w-[8rem] truncate text-[10px]" title={f.establecimiento}>{f.establecimiento ?? '—'}</td>
                          <td className="whitespace-nowrap font-mono text-[10px]">{f.tipoDoc} {f.numDoc}</td>
                          <td className="font-medium">{f.nombreCompleto}</td>
                          <td className="tabular-nums">{f.fechaNacimiento ?? '—'}</td>
                          <td className="text-center tabular-nums">{f.edadDias}</td>
                          <td className="text-center">
                            {f.cumple ? (
                              <span className="rounded bg-emerald-100 px-1.5 py-0.5 text-[10px] font-medium text-emerald-800">Sí</span>
                            ) : (
                              <span className="rounded bg-red-100 px-1.5 py-0.5 text-[10px] font-medium text-red-700">No</span>
                            )}
                          </td>
                          <td className="max-w-md text-[10px] text-slate-600">
                            <span className="block">{f.detalleCumplimiento}</span>
                            <FedCriteriosChips criterios={f.criterios} />
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
                {mc03Data && mc03Data.total > 0 && (
                  <PaginacionBar pagina={pagina} total={mc03Data.total} tamano={mc03Data.tamano} onChange={setPagina} />
                )}
              </div>
            </>
          )}

          {modulo === 'mc02' && (
            <>
              <div className="cred-panel cred-panel-pad flex flex-wrap items-end gap-2">
                <label className="flex flex-col gap-0.5">
                  <span className="text-[10px] font-medium uppercase text-slate-400">Año</span>
                  <select className="rounded border border-slate-200 px-2 py-1 text-xs" value={anio} onChange={(e) => { setAnio(Number(e.target.value)); setPagina(1); }}>
                    {[anio - 1, anio, anio + 1].map((y) => <option key={y} value={y}>{y}</option>)}
                  </select>
                </label>
                <label className="flex flex-col gap-0.5">
                  <span className="text-[10px] font-medium uppercase text-slate-400">Mes</span>
                  <select className="rounded border border-slate-200 px-2 py-1 text-xs" value={mes} onChange={(e) => { setMes(Number(e.target.value)); setPagina(1); }}>
                    {MESES.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
                  </select>
                </label>
                <button type="button" className="cred-btn-primary text-xs" disabled={loading} onClick={() => evaluarMc02()}>
                  {loading ? '…' : 'Actualizar'}
                </button>
                <a
                  className="cred-btn-ghost text-xs no-underline"
                  href={fedApi.exportarMc02({ anio, mes, idPadron, filtroMicro, filtroIpress })}
                  download
                >
                  Exportar Excel
                </a>
              </div>

              {ctx?.fichaMc02 && (
                <p className="px-1 text-[11px] text-slate-500">
                  <strong>{ctx.fichaMc02.codigo}</strong> — {ctx.fichaMc02.titulo} · {ctx.fichaMc02.meta}
                </p>
              )}

              {resMc02 && (
                <MetricStrip
                  items={[
                    { label: 'Denominador', value: resMc02.denominador },
                    { label: 'Numerador', value: resMc02.numerador },
                    { label: '% avance', value: `${resMc02.porcentaje}%` },
                    { label: 'Periodo', value: resMc02.periodoTexto }
                  ]}
                />
              )}

              <p className="px-1 text-[10px] text-slate-400">
                Hierro vía <strong>99199.17 COQUITO</strong> (Valor_Lab) · multimicronutrientes 99199.19 · chips verdes = recibido · ámbar = ventana esperada.
              </p>

              <div className="cred-panel cred-panel-pad p-0 overflow-hidden">
                <div className="cred-scroll" style={{ maxHeight: 'min(62vh, 560px)' }}>
                  <table className="cred-table min-w-[1100px] text-[11px]">
                    <thead>
                      <tr>
                        <th>Microred</th>
                        <th>IPRESS</th>
                        <th>Doc</th>
                        <th>Niño</th>
                        <th>F.Nac</th>
                        <th>Edad días</th>
                        <th>Cumple</th>
                        <th>Criterios / fechas</th>
                      </tr>
                    </thead>
                    <tbody>
                      {!mc02Data?.items.length && (
                        <tr>
                          <td colSpan={8} className="py-10 text-center text-slate-400">
                            {loading ? 'Evaluando…' : 'Sin niños <12 meses en denominador'}
                          </td>
                        </tr>
                      )}
                      {mc02Data?.items.map((f) => (
                        <tr key={`mc02-${f.numDoc}-${f.nombreCompleto}`} className={f.cumple ? '' : 'bg-red-50/30'}>
                          <td className="max-w-[6rem] truncate text-[10px]" title={f.microred}>{f.microred ?? '—'}</td>
                          <td className="max-w-[8rem] truncate text-[10px]" title={f.establecimiento}>{f.establecimiento ?? '—'}</td>
                          <td className="whitespace-nowrap font-mono text-[10px]">{f.tipoDoc} {f.numDoc}</td>
                          <td className="font-medium">{f.nombreCompleto}</td>
                          <td className="tabular-nums">{f.fechaNacimiento ?? '—'}</td>
                          <td className="text-center tabular-nums">{f.edadDias}</td>
                          <td className="text-center">
                            {f.cumple ? (
                              <span className="rounded bg-emerald-100 px-1.5 py-0.5 text-[10px] font-medium text-emerald-800">Sí</span>
                            ) : (
                              <span className="rounded bg-red-100 px-1.5 py-0.5 text-[10px] font-medium text-red-700">No</span>
                            )}
                          </td>
                          <td className="max-w-lg text-[10px] text-slate-600">
                            <span className="block">{f.detalleCumplimiento}</span>
                            <FedCriteriosChips criterios={f.criterios} />
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
                {mc02Data && mc02Data.total > 0 && (
                  <PaginacionBar pagina={pagina} total={mc02Data.total} tamano={mc02Data.tamano} onChange={setPagina} />
                )}
              </div>
            </>
          )}

          {modulo === 'si01' && (
            <>
              <TabBar
                tabs={FICHAS_SI01}
                active={fichaSi01}
                onChange={(id) => { setFichaSi01(id); setPagina(1); }}
              />

              <div className="cred-panel cred-panel-pad flex flex-wrap items-end gap-2">
                {filtrosOrg}
                <label className="flex flex-col gap-0.5">
                  <span className="text-[10px] font-medium uppercase text-slate-400">Año</span>
                  <select className="rounded border border-slate-200 px-2 py-1 text-xs" value={anio} onChange={(e) => { setAnio(Number(e.target.value)); setPagina(1); }}>
                    {[anio - 1, anio, anio + 1].map((y) => <option key={y} value={y}>{y}</option>)}
                  </select>
                </label>
                <label className="flex flex-col gap-0.5">
                  <span className="text-[10px] font-medium uppercase text-slate-400">Mes</span>
                  <select className="rounded border border-slate-200 px-2 py-1 text-xs" value={mes} onChange={(e) => { setMes(Number(e.target.value)); setPagina(1); }}>
                    {MESES.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
                  </select>
                </label>
                <button type="button" className="cred-btn-primary text-xs" disabled={loading} onClick={() => evaluarSi01()}>
                  {loading ? '…' : 'Actualizar'}
                </button>
                <a
                  className="cred-btn-ghost text-xs no-underline"
                  href={fedApi.exportarSi01({ ficha: fichaSi01, anio, mes, filtroMicro, filtroIpress })}
                  download
                >
                  Exportar Excel
                </a>
              </div>

              {ctx?.fichasSi01?.find((f) => f.codigo === fichaSi01) && (
                <p className="px-1 text-[11px] text-slate-500">
                  <strong>{fichaSi01}</strong> — {ctx!.fichasSi01!.find((f) => f.codigo === fichaSi01)!.titulo}
                  {' · '}{ctx!.fichasSi01!.find((f) => f.codigo === fichaSi01)!.meta}
                </p>
              )}

              {resSi01 && (
                <MetricStrip
                  items={[
                    { label: 'Denominador', value: resSi01.denominador },
                    { label: 'Numerador', value: resSi01.numerador },
                    { label: '% avance', value: `${resSi01.porcentaje}%` },
                    { label: 'Periodo', value: resSi01.periodoTexto }
                  ]}
                />
              )}

              <p className="px-1 text-[10px] text-slate-400">
                {fichaSi01 === 'SI-01.01' && 'Denominador: 1ra atención prenatal en el mes (Z349x/Z359x) · DNI · Numerador: captación <14 SG (Z3491/Z3591).'}
                {fichaSi01 === 'SI-01.02' && 'Denominador: inicio anemia (Hb+O990+hierro mismo día) últimos 120 días · Numerador: ≥4 entregas hierro + ≥3 dosajes Hb.'}
                {fichaSi01 === 'SI-01.03' && 'Denominador: parto institucional ≥37 SG · Hb 1er trim. · sin O990 · Numerador: 5 suplementos + 2do Hb (25-28 SG) + 3er Hb (37-40 SG).'}
                {' '}Datos HIS importados (CNV pendiente).
              </p>

              <div className="cred-panel cred-panel-pad p-0 overflow-hidden">
                <div className="cred-scroll" style={{ maxHeight: 'min(62vh, 560px)' }}>
                  <table className="cred-table min-w-[960px] text-[11px]">
                    <thead>
                      <tr>
                        <th>Microred</th>
                        <th>IPRESS</th>
                        <th>Doc</th>
                        <th>Gestante</th>
                        <th>{fichaSi01 === 'SI-01.03' ? 'F. parto' : 'F. ref.'}</th>
                        <th>{fichaSi01 === 'SI-01.03' ? 'SG parto' : 'SG'}</th>
                        <th>Cumple</th>
                        <th>Detalle / qué falta</th>
                      </tr>
                    </thead>
                    <tbody>
                      {!si01Data?.items.length && (
                        <tr>
                          <td colSpan={8} className="py-10 text-center text-slate-400">
                            {loading ? 'Evaluando…' : 'Sin gestantes en denominador para este mes'}
                          </td>
                        </tr>
                      )}
                      {si01Data?.items.map((f) => (
                        <tr key={`si01-${fichaSi01}-${f.numDoc}-${f.nombreCompleto}`} className={f.cumple ? '' : 'bg-red-50/30'}>
                          <td className="max-w-[6rem] truncate text-[10px]" title={f.microred}>{f.microred ?? '—'}</td>
                          <td className="max-w-[8rem] truncate text-[10px]" title={f.establecimiento}>{f.establecimiento ?? '—'}</td>
                          <td className="whitespace-nowrap font-mono text-[10px]">{f.tipoDoc} {f.numDoc}</td>
                          <td className="font-medium">{f.nombreCompleto}</td>
                          <td className="tabular-nums">{f.fechaNacimiento ?? '—'}</td>
                          <td className="text-center tabular-nums">{f.edadDias || '—'}</td>
                          <td className="text-center">
                            {f.cumple ? (
                              <span className="rounded bg-emerald-100 px-1.5 py-0.5 text-[10px] font-medium text-emerald-800">Sí</span>
                            ) : (
                              <span className="rounded bg-red-100 px-1.5 py-0.5 text-[10px] font-medium text-red-700">No</span>
                            )}
                          </td>
                          <td className="max-w-md text-[10px] text-slate-600">
                            <span className="block">{f.detalleCumplimiento}</span>
                            <FedCriteriosChips criterios={f.criterios} />
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
                {si01Data && si01Data.total > 0 && (
                  <PaginacionBar pagina={pagina} total={si01Data.total} tamano={si01Data.tamano} onChange={setPagina} />
                )}
              </div>
            </>
          )}

          {modulo === 'si03' && (
            <>
              <TabBar
                tabs={FICHAS_SI03}
                active={fichaSi03}
                onChange={(id) => { setFichaSi03(id); setPagina(1); }}
              />

              <div className="cred-panel cred-panel-pad flex flex-wrap items-end gap-2">
                {filtrosOrg}
                <label className="flex flex-col gap-0.5">
                  <span className="text-[10px] font-medium uppercase text-slate-400">Año</span>
                  <select className="rounded border border-slate-200 px-2 py-1 text-xs" value={anio} onChange={(e) => { setAnio(Number(e.target.value)); setPagina(1); }}>
                    {[anio - 1, anio, anio + 1].map((y) => <option key={y} value={y}>{y}</option>)}
                  </select>
                </label>
                <label className="flex flex-col gap-0.5">
                  <span className="text-[10px] font-medium uppercase text-slate-400">Mes</span>
                  <select className="rounded border border-slate-200 px-2 py-1 text-xs" value={mes} onChange={(e) => { setMes(Number(e.target.value)); setPagina(1); }}>
                    {MESES.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
                  </select>
                </label>
                <button type="button" className="cred-btn-primary text-xs" disabled={loading} onClick={() => evaluarSi03()}>
                  {loading ? '…' : 'Actualizar'}
                </button>
                <a
                  className="cred-btn-ghost text-xs no-underline"
                  href={fedApi.exportarSi03({ ficha: fichaSi03, anio, mes, filtroMicro, filtroIpress })}
                  download
                >
                  Exportar Excel
                </a>
              </div>

              {ctx?.fichasSi03?.find((f) => f.codigo === fichaSi03) && (
                <p className="px-1 text-[11px] text-slate-500">
                  <strong>{fichaSi03}</strong> — {ctx!.fichasSi03!.find((f) => f.codigo === fichaSi03)!.titulo}
                  {' · '}{ctx!.fichasSi03!.find((f) => f.codigo === fichaSi03)!.meta}
                </p>
              )}

              {resSi03 && (
                <MetricStrip
                  items={[
                    { label: 'Denominador', value: resSi03.denominador },
                    { label: 'Numerador', value: resSi03.numerador },
                    { label: '% avance', value: `${resSi03.porcentaje}%` },
                    { label: 'Periodo', value: resSi03.periodoTexto }
                  ]}
                />
              )}

              <p className="px-1 text-[10px] text-slate-400">
                {fichaSi03 === 'SI-03.01' && 'Denominador: adolescente mujer 12-17 años atendida en el mes · DNI · excl. gestantes/vacunas/telemedicina · Numerador: dosaje Hb mismo día.'}
                {fichaSi03 === 'SI-03.02' && 'Denominador: atendida en mes + Hb sin anemia (D509/D649) ~119 días antes · Numerador: hierro + consejería (99403) día índice + 2do Hb ~3 meses.'}
              </p>

              <div className="cred-panel cred-panel-pad p-0 overflow-hidden">
                <div className="cred-scroll" style={{ maxHeight: 'min(62vh, 560px)' }}>
                  <table className="cred-table min-w-[960px] text-[11px]">
                    <thead>
                      <tr>
                        <th>Microred</th>
                        <th>IPRESS</th>
                        <th>Doc</th>
                        <th>Adolescente</th>
                        <th>F. nac.</th>
                        <th>Edad</th>
                        <th>Cumple</th>
                        <th>Detalle / qué falta</th>
                      </tr>
                    </thead>
                    <tbody>
                      {!si03Data?.items.length && (
                        <tr>
                          <td colSpan={8} className="py-10 text-center text-slate-400">
                            {loading ? 'Evaluando…' : 'Sin adolescentes en denominador para este mes'}
                          </td>
                        </tr>
                      )}
                      {si03Data?.items.map((f) => (
                        <tr key={`si03-${fichaSi03}-${f.numDoc}-${f.nombreCompleto}`} className={f.cumple ? '' : 'bg-red-50/30'}>
                          <td className="max-w-[6rem] truncate text-[10px]" title={f.microred}>{f.microred ?? '—'}</td>
                          <td className="max-w-[8rem] truncate text-[10px]" title={f.establecimiento}>{f.establecimiento ?? '—'}</td>
                          <td className="whitespace-nowrap font-mono text-[10px]">{f.tipoDoc} {f.numDoc}</td>
                          <td className="font-medium">{f.nombreCompleto}</td>
                          <td className="tabular-nums">{f.fechaNacimiento ?? '—'}</td>
                          <td className="text-center tabular-nums">{f.edadDias ? `${f.edadDias}a` : '—'}</td>
                          <td className="text-center">
                            {f.cumple ? (
                              <span className="rounded bg-emerald-100 px-1.5 py-0.5 text-[10px] font-medium text-emerald-800">Sí</span>
                            ) : (
                              <span className="rounded bg-red-100 px-1.5 py-0.5 text-[10px] font-medium text-red-700">No</span>
                            )}
                          </td>
                          <td className="max-w-md text-[10px] text-slate-600">
                            <span className="block">{f.detalleCumplimiento}</span>
                            <FedCriteriosChips criterios={f.criterios} />
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
                {si03Data && si03Data.total > 0 && (
                  <PaginacionBar pagina={pagina} total={si03Data.total} tamano={si03Data.tamano} onChange={setPagina} />
                )}
              </div>
            </>
          )}

          {modulo === 'vi01' && (
            <>
              <TabBar
                tabs={FICHAS_VI01}
                active={fichaVi01}
                onChange={(id) => { setFichaVi01(id); setPagina(1); }}
              />

              <div className="cred-panel cred-panel-pad flex flex-wrap items-end gap-2">
                {filtrosOrg}
                <label className="flex flex-col gap-0.5">
                  <span className="text-[10px] font-medium uppercase text-slate-400">Año</span>
                  <select className="rounded border border-slate-200 px-2 py-1 text-xs" value={anio} onChange={(e) => { setAnio(Number(e.target.value)); setPagina(1); }}>
                    {[anio - 1, anio, anio + 1].map((y) => <option key={y} value={y}>{y}</option>)}
                  </select>
                </label>
                <label className="flex flex-col gap-0.5">
                  <span className="text-[10px] font-medium uppercase text-slate-400">Mes</span>
                  <select className="rounded border border-slate-200 px-2 py-1 text-xs" value={mes} onChange={(e) => { setMes(Number(e.target.value)); setPagina(1); }}>
                    {MESES.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
                  </select>
                </label>
                <button type="button" className="cred-btn-primary text-xs" disabled={loading} onClick={() => evaluarVi01()}>
                  {loading ? '…' : 'Actualizar'}
                </button>
                <a
                  className="cred-btn-ghost text-xs no-underline"
                  href={fedApi.exportarVi01({ ficha: fichaVi01, anio, mes, filtroMicro, filtroIpress })}
                  download
                >
                  Exportar Excel
                </a>
              </div>

              {ctx?.fichasVi01?.find((f) => f.codigo === fichaVi01) && (
                <p className="px-1 text-[11px] text-slate-500">
                  <strong>{fichaVi01}</strong> — {ctx!.fichasVi01!.find((f) => f.codigo === fichaVi01)!.titulo}
                  {' · '}{ctx!.fichasVi01!.find((f) => f.codigo === fichaVi01)!.meta}
                </p>
              )}

              {resVi01 && (
                <MetricStrip
                  items={[
                    { label: 'Denominador', value: resVi01.denominador },
                    { label: 'Numerador', value: resVi01.numerador },
                    { label: '% avance', value: `${resVi01.porcentaje}%` },
                    { label: 'Periodo', value: resVi01.periodoTexto }
                  ]}
                />
              )}

              <p className="px-1 text-[10px] text-slate-400">
                {fichaVi01 === 'VI-01.01' && 'Denominador: gestante con APN + tamizaje violencia (96150.01) en el mes · Numerador: tamizaje positivo R456 (tipo D) mismo día.'}
                {fichaVi01 === 'VI-01.02' && 'Denominador: gestante con dx violencia (T74x/Y04-Y08) tras R456+96150.01 · Numerador: ≥2 CSM (99207/99214/99215) + ≥6 psicoterapias (99207.01/90806/90834/90860).'}
              </p>

              <div className="cred-panel cred-panel-pad p-0 overflow-hidden">
                <div className="cred-scroll" style={{ maxHeight: 'min(62vh, 560px)' }}>
                  <table className="cred-table min-w-[960px] text-[11px]">
                    <thead>
                      <tr>
                        <th>Microred</th>
                        <th>IPRESS</th>
                        <th>Doc</th>
                        <th>Gestante</th>
                        <th>F. ref.</th>
                        <th>Cumple</th>
                        <th>Detalle / qué falta</th>
                      </tr>
                    </thead>
                    <tbody>
                      {!vi01Data?.items.length && (
                        <tr>
                          <td colSpan={7} className="py-10 text-center text-slate-400">
                            {loading ? 'Evaluando…' : 'Sin gestantes en denominador para este mes'}
                          </td>
                        </tr>
                      )}
                      {vi01Data?.items.map((f) => (
                        <tr key={`vi01-${fichaVi01}-${f.numDoc}-${f.nombreCompleto}`} className={f.cumple ? '' : 'bg-red-50/30'}>
                          <td className="max-w-[6rem] truncate text-[10px]" title={f.microred}>{f.microred ?? '—'}</td>
                          <td className="max-w-[8rem] truncate text-[10px]" title={f.establecimiento}>{f.establecimiento ?? '—'}</td>
                          <td className="whitespace-nowrap font-mono text-[10px]">{f.tipoDoc} {f.numDoc}</td>
                          <td className="font-medium">{f.nombreCompleto}</td>
                          <td className="tabular-nums">{f.fechaNacimiento ?? '—'}</td>
                          <td className="text-center">
                            {f.cumple ? (
                              <span className="rounded bg-emerald-100 px-1.5 py-0.5 text-[10px] font-medium text-emerald-800">Sí</span>
                            ) : (
                              <span className="rounded bg-red-100 px-1.5 py-0.5 text-[10px] font-medium text-red-700">No</span>
                            )}
                          </td>
                          <td className="max-w-md text-[10px] text-slate-600">
                            <span className="block">{f.detalleCumplimiento}</span>
                            <FedCriteriosChips criterios={f.criterios} />
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
                {vi01Data && vi01Data.total > 0 && (
                  <PaginacionBar pagina={pagina} total={vi01Data.total} tamano={vi01Data.tamano} onChange={setPagina} />
                )}
              </div>
            </>
          )}

          {modulo === 'mc01' && (
            <>
              <TabBar
                tabs={FICHAS_MC01.map((f) => ({ id: f.id, label: f.label }))}
                active={fichaMc01}
                onChange={(id) => { setFichaMc01(id as 'depto' | 'q1q2'); setPagina(1); }}
              />

              <div className="cred-panel cred-panel-pad flex flex-wrap items-end gap-2">
                {filtrosOrg}
                <label className="flex flex-col gap-0.5">
                  <span className="text-[10px] font-medium uppercase text-slate-400">Año</span>
                  <select className="rounded border border-slate-200 px-2 py-1 text-xs" value={anio} onChange={(e) => { setAnio(Number(e.target.value)); setPagina(1); }}>
                    {[anio - 1, anio, anio + 1].map((y) => <option key={y} value={y}>{y}</option>)}
                  </select>
                </label>
                <label className="flex flex-col gap-0.5">
                  <span className="text-[10px] font-medium uppercase text-slate-400">Mes</span>
                  <select className="rounded border border-slate-200 px-2 py-1 text-xs" value={mes} onChange={(e) => { setMes(Number(e.target.value)); setPagina(1); }}>
                    {MESES.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
                  </select>
                </label>
                <button type="button" className="cred-btn-primary text-xs" disabled={loading} onClick={() => evaluarMc01()}>
                  {loading ? '…' : 'Actualizar'}
                </button>
                <a
                  className="cred-btn-ghost text-xs no-underline"
                  href={fedApi.exportarMc01({ anio, mes, variante: fichaMc01, filtroMicro, filtroIpress })}
                  download
                >
                  Exportar Excel
                </a>
                {fichaMc01 === 'q1q2' && (
                  <label className="flex flex-col gap-0.5">
                    <span className="text-[10px] font-medium uppercase text-slate-400">Catálogo Q1-Q2</span>
                    <input
                      type="file"
                      accept=".xlsx,.xlsm"
                      className="max-w-[11rem] text-[10px]"
                      disabled={uploadingQuintiles}
                      onChange={async (e) => {
                        const file = e.target.files?.[0];
                        if (!file) return;
                        setUploadingQuintiles(true);
                        try {
                          const res = await fedApi.importarQuintiles(file);
                          setQuintilResumen({ totalDistritos: res.distritosGuardados, distritosQ1Q2: res.distritosQ1Q2 });
                          notify(`Quintiles cargados: ${res.distritosQ1Q2} distritos Q1/Q2 de ${res.distritosGuardados}`);
                          await evaluarMc01();
                        } catch (err) {
                          notify(err instanceof Error ? err.message : 'Error al importar quintiles', 'err');
                        } finally {
                          setUploadingQuintiles(false);
                          e.target.value = '';
                        }
                      }}
                    />
                  </label>
                )}
              </div>

              {(ctx?.fichasMc01?.[fichaMc01 === 'depto' ? 0 : 1] ?? ctx?.fichaMc01) && (
                <p className="px-1 text-[11px] text-slate-500">
                  <strong>MC-01.01</strong> — {(ctx?.fichasMc01?.[fichaMc01 === 'depto' ? 0 : 1] ?? ctx?.fichaMc01)?.titulo}
                  {' · '}{(ctx?.fichasMc01?.[fichaMc01 === 'depto' ? 0 : 1] ?? ctx?.fichaMc01)?.meta}
                </p>
              )}

              {resMc01 && (
                <MetricStrip
                  items={[
                    { label: 'Denominador', value: resMc01.denominador },
                    { label: 'Numerador', value: resMc01.numerador },
                    { label: '% avance', value: `${resMc01.porcentaje}%` },
                    { label: 'Periodo', value: resMc01.periodoTexto }
                  ]}
                />
              )}

              <p className="px-1 text-[10px] text-slate-400">
                {fichaMc01 === 'depto'
                  ? 'Denominador: parto institucional del departamento (O800) · ≥37 SG · DNI · Paquete: 4 exámenes 1er trim. (o perfil 80055.01) + 6 controles prenatales + 5 suplementos hierro.'
                  : 'Denominador: parto institucional · ≥37 SG · DNI · procedencia distrito quintil 1 o 2 (ubigeo adscripción HIS; oficial = CNV en línea). Mismo paquete integrado.'}
                {fichaMc01 === 'q1q2' && quintilResumen != null && (
                  <> Catálogo: {quintilResumen.distritosQ1Q2} distritos Q1/Q2 cargados.</>
                )}
                {fichaMc01 === 'q1q2' && quintilResumen?.distritosQ1Q2 === 0 && (
                  <> Importe Excel con columnas Ubigeo | Quintil | Distrito.</>
                )}
              </p>

              <div className="cred-panel cred-panel-pad p-0 overflow-hidden">
                <div className="cred-scroll" style={{ maxHeight: 'min(62vh, 560px)' }}>
                  <table className="cred-table min-w-[960px] text-[11px]">
                    <thead>
                      <tr>
                        <th>Microred</th>
                        <th>IPRESS</th>
                        <th>Doc</th>
                        <th>Gestante</th>
                        <th>F. parto</th>
                        <th>SG parto</th>
                        <th>Cumple</th>
                        <th>Detalle / qué falta</th>
                      </tr>
                    </thead>
                    <tbody>
                      {!mc01Data?.items.length && (
                        <tr>
                          <td colSpan={8} className="py-10 text-center text-slate-400">
                            {loading ? 'Evaluando…' : fichaMc01 === 'q1q2' && !quintilResumen?.distritosQ1Q2
                              ? 'Importe catálogo Q1/Q2 o sin gestantes Q1-Q2 en denominador'
                              : 'Sin partos institucionales en denominador para este mes'}
                          </td>
                        </tr>
                      )}
                      {mc01Data?.items.map((f) => (
                        <tr key={`mc01-${f.numDoc}-${f.nombreCompleto}`} className={f.cumple ? '' : 'bg-red-50/30'}>
                          <td className="max-w-[6rem] truncate text-[10px]" title={f.microred}>{f.microred ?? '—'}</td>
                          <td className="max-w-[8rem] truncate text-[10px]" title={f.establecimiento}>{f.establecimiento ?? '—'}</td>
                          <td className="whitespace-nowrap font-mono text-[10px]">{f.tipoDoc} {f.numDoc}</td>
                          <td className="font-medium">{f.nombreCompleto}</td>
                          <td className="tabular-nums">{f.fechaNacimiento ?? '—'}</td>
                          <td className="text-center tabular-nums">{f.edadDias || '—'}</td>
                          <td className="text-center">
                            {f.cumple ? (
                              <span className="rounded bg-emerald-100 px-1.5 py-0.5 text-[10px] font-medium text-emerald-800">Sí</span>
                            ) : (
                              <span className="rounded bg-red-100 px-1.5 py-0.5 text-[10px] font-medium text-red-700">No</span>
                            )}
                          </td>
                          <td className="max-w-md text-[10px] text-slate-600">
                            <span className="block">{f.detalleCumplimiento}</span>
                            <FedCriteriosChips criterios={f.criterios} />
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
                {mc01Data && mc01Data.total > 0 && (
                  <PaginacionBar pagina={pagina} total={mc01Data.total} tamano={mc01Data.tamano} onChange={setPagina} />
                )}
              </div>
            </>
          )}

          {modulo === 'compare' && (
            <>
              <div className="cred-panel cred-panel-pad flex flex-wrap items-end gap-2">
                <label className="flex flex-col gap-0.5">
                  <span className="text-[10px] font-medium uppercase text-slate-400">Estado</span>
                  <select
                    className="rounded border border-slate-200 px-2 py-1 text-xs"
                    value={estadoCompare}
                    onChange={(e) => { setEstadoCompare(e.target.value); setPagina(1); }}
                  >
                    {ESTADOS_COMPARE.map((e) => (
                      <option key={e.id || 'all'} value={e.id}>{e.label}</option>
                    ))}
                  </select>
                </label>
                <button type="button" className="cred-btn-primary text-xs" disabled={loading} onClick={() => comparar()}>
                  {loading ? '…' : 'Actualizar'}
                </button>
                <a
                  className="cred-btn-ghost text-xs no-underline"
                  href={fedApi.exportarCompare({ idPadron, filtroMicro, filtroIpress, estado: estadoCompare || undefined })}
                  download
                >
                  Exportar Excel
                </a>
              </div>

              <p className="px-1 text-[11px] text-slate-500">
                Compara apellidos, nombres y F.nacimiento del padrón con el maestro HIS. Si coinciden y el padrón tiene DNI pero HIS no, se marca para actualizar.
              </p>

              {compareData && (
                <MetricStrip
                  items={[
                    { label: 'Total', value: compareData.total },
                    { label: 'Coincidencias', value: compareData.coincidencias },
                    { label: 'Actualizar DNI', value: compareData.actualizarDni },
                    { label: 'Sin coincidencia', value: compareData.sinCoincidencia }
                  ]}
                />
              )}

              <div className="cred-panel cred-panel-pad p-0 overflow-hidden">
                <div className="cred-scroll" style={{ maxHeight: 'min(62vh, 560px)' }}>
                  <table className="cred-table min-w-[1100px] text-[11px]">
                    <thead>
                      <tr>
                        <th>Microred</th>
                        <th>IPRESS</th>
                        <th>Padrón doc</th>
                        <th>Padrón nombre</th>
                        <th>F.Nac</th>
                        <th>HIS doc</th>
                        <th>Estado</th>
                        <th>Recomendación</th>
                      </tr>
                    </thead>
                    <tbody>
                      {!compareData?.items.length && (
                        <tr>
                          <td colSpan={8} className="py-10 text-center text-slate-400">
                            {loading ? 'Comparando…' : 'Sin registros'}
                          </td>
                        </tr>
                      )}
                      {compareData?.items.map((f, i) => (
                        <tr key={`${f.padronNumDoc}-${i}`} className={f.estado === 'ACTUALIZAR_DNI' ? 'bg-amber-50/50' : ''}>
                          <td className="max-w-[6rem] truncate text-[10px]">{f.microred ?? '—'}</td>
                          <td className="max-w-[8rem] truncate text-[10px]">{f.establecimiento ?? '—'}</td>
                          <td className="whitespace-nowrap font-mono text-[10px]">{f.padronTipoDoc} {f.padronNumDoc}</td>
                          <td className="font-medium">{f.padronNombre}</td>
                          <td className="tabular-nums">{f.padronFechaNac ?? '—'}</td>
                          <td className="font-mono text-[10px]">{f.hisNumDoc ?? '—'}</td>
                          <td>
                            <span className={`rounded px-1.5 py-0.5 text-[10px] font-medium ${estadoBadge(f.estado)}`}>
                              {f.estado.replace(/_/g, ' ')}
                            </span>
                          </td>
                          <td className="max-w-md text-[10px] text-slate-600">{f.recomendacion}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
                {compareData && compareData.total > 0 && (
                  <PaginacionBar pagina={pagina} total={compareData.total} tamano={compareData.tamano} onChange={setPagina} />
                )}
              </div>
            </>
          )}
        </>
      )}
    </div>
  );
}
