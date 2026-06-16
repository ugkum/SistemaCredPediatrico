import { useCallback, useEffect, useState } from 'react';
import { gestionApi } from '../api/gestionClient';
import { PaginacionBar } from '../components/PaginacionBar';
import { TabBar } from '../components/TabBar';
import { Toast } from '../components/Toast';
import type {
  IpressFila,
  MicroredFila,
  OrgContexto,
  PaginaIpress,
  PaginaMicroredes,
  PaginaRedes,
  RedFila
} from '../types';

const TABS = [
  { id: 'redes', label: 'Redes' },
  { id: 'microredes', label: 'Microredes' },
  { id: 'ipress', label: 'IPRESS' }
] as const;

type TabId = (typeof TABS)[number]['id'];

export function OrganizacionConsole() {
  const [ctx, setCtx] = useState<OrgContexto | null>(null);
  const [tab, setTab] = useState<TabId>('microredes');
  const [pagina, setPagina] = useState(1);
  const [q, setQ] = useState('');
  const [qDebounced, setQDebounced] = useState('');
  const [filtroRed, setFiltroRed] = useState<number | undefined>();
  const [filtroMicro, setFiltroMicro] = useState<number | undefined>();
  const [microOpciones, setMicroOpciones] = useState<{ id: number; nombre: string }[]>([]);
  const [redes, setRedes] = useState<PaginaRedes | null>(null);
  const [microredes, setMicroredes] = useState<PaginaMicroredes | null>(null);
  const [ipress, setIpress] = useState<PaginaIpress | null>(null);
  const [loading, setLoading] = useState(true);
  const [toast, setToast] = useState<{ type: 'ok' | 'err'; msg: string } | null>(null);

  useEffect(() => {
    gestionApi.organizacion.contexto().then((c) => {
      setCtx(c);
      if (c.esSuperAdmin) setTab('redes');
      else setTab('microredes');
      if (c.idRedAlcance) setFiltroRed(c.idRedAlcance);
    }).catch(() => {});
  }, []);

  useEffect(() => {
    const t = setTimeout(() => setQDebounced(q.trim()), 350);
    return () => clearTimeout(t);
  }, [q]);

  useEffect(() => {
    if (tab !== 'ipress') return;
    gestionApi.organizacion.microredesOpciones(filtroRed)
      .then((lista) => setMicroOpciones(lista.map((m) => ({ id: m.id, nombre: m.nombre }))))
      .catch(() => setMicroOpciones([]));
  }, [tab, filtroRed]);

  const cargar = useCallback(async () => {
    if (!ctx) return;
    setLoading(true);
    try {
      if (tab === 'redes') {
        setRedes(await gestionApi.organizacion.redes({ pagina, tamano: 12, q: qDebounced || undefined }));
      } else if (tab === 'microredes') {
        setMicroredes(await gestionApi.organizacion.microredes({
          pagina,
          tamano: 15,
          idRed: filtroRed,
          q: qDebounced || undefined
        }));
      } else {
        setIpress(await gestionApi.organizacion.ipress({
          pagina,
          tamano: 15,
          idMicrored: filtroMicro,
          q: qDebounced || undefined
        }));
      }
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'Error al cargar' });
    } finally {
      setLoading(false);
    }
  }, [ctx, tab, pagina, qDebounced, filtroRed, filtroMicro]);

  useEffect(() => {
    cargar();
  }, [cargar]);

  useEffect(() => {
    setPagina(1);
  }, [tab, qDebounced, filtroRed, filtroMicro]);

  const eliminar = async (tipo: TabId, id: number, nombre: string) => {
    if (!confirm(`¿Ocultar "${nombre}" del listado?`)) return;
    try {
      if (tipo === 'redes') await gestionApi.organizacion.eliminarRed(id);
      else if (tipo === 'microredes') await gestionApi.organizacion.eliminarMicrored(id);
      else await gestionApi.organizacion.eliminarIpress(id);
      setToast({ type: 'ok', msg: 'Eliminado del listado.' });
      cargar();
    } catch (e) {
      setToast({ type: 'err', msg: e instanceof Error ? e.message : 'No se pudo eliminar' });
    }
  };

  const totalActual =
    tab === 'redes' ? redes?.total ?? 0 :
    tab === 'microredes' ? microredes?.total ?? 0 :
    ipress?.total ?? 0;

  return (
    <div className="cred-shell">
      {toast && <Toast type={toast.type} message={toast.msg} />}

      <div className="cred-panel cred-panel-pad">
        <div className="flex flex-wrap items-end justify-between gap-2">
          <div>
            <p className="text-xs font-semibold text-slate-800">Organización</p>
            <p className="text-[11px] text-slate-500">Redes, microredes e IPRESS — carga paginada</p>
          </div>
          <div className="flex flex-wrap gap-1">
            {ctx?.esSuperAdmin && tab === 'redes' && (
              <a href={ctx.urls.crearRed} className="cred-btn-primary">+ Nueva red</a>
            )}
            {tab === 'microredes' && filtroRed && (
              <a href={`${ctx?.urls.crearMicrored}?idRed=${filtroRed}`} className="cred-btn-primary">
                + Microred
              </a>
            )}
            {tab === 'ipress' && filtroMicro && (
              <a href={`${ctx?.urls.crearIpress}?idMicrored=${filtroMicro}`} className="cred-btn-primary">
                + IPRESS
              </a>
            )}
          </div>
        </div>
      </div>

      <div className="cred-panel cred-panel-pad space-y-2">
        <TabBar
          tabs={TABS.filter((t) => t.id !== 'redes' || ctx?.esSuperAdmin).map((t) => ({
            id: t.id,
            label: t.label
          }))}
          active={tab}
          onChange={(id) => setTab(id as TabId)}
        />

        <div className="flex flex-wrap items-end gap-2">
          <div className="min-w-[140px] flex-1">
            <label className="mb-0.5 block text-[10px] uppercase tracking-wide text-slate-400">Buscar</label>
            <input
              type="search"
              className="w-full rounded border border-slate-200 px-2 py-1 text-[11px]"
              placeholder="Nombre, región, RENIPRESS…"
              value={q}
              onChange={(e) => setQ(e.target.value)}
            />
          </div>
          {tab !== 'redes' && ctx && ctx.redes.length > 1 && (
            <div>
              <label className="mb-0.5 block text-[10px] uppercase tracking-wide text-slate-400">Red</label>
              <select
                className="rounded border border-slate-200 px-2 py-1 text-[11px]"
                value={filtroRed ?? ''}
                onChange={(e) => {
                  const v = e.target.value ? Number(e.target.value) : undefined;
                  setFiltroRed(v);
                  setFiltroMicro(undefined);
                }}
              >
                <option value="">Todas</option>
                {ctx.redes.map((r) => (
                  <option key={r.id} value={r.id}>{r.nombre}</option>
                ))}
              </select>
            </div>
          )}
          {tab === 'ipress' && microOpciones.length > 0 && (
            <div>
              <label className="mb-0.5 block text-[10px] uppercase tracking-wide text-slate-400">Microred</label>
              <select
                className="rounded border border-slate-200 px-2 py-1 text-[11px]"
                value={filtroMicro ?? ''}
                onChange={(e) => setFiltroMicro(e.target.value ? Number(e.target.value) : undefined)}
              >
                <option value="">Todas</option>
                {microOpciones.map((m) => (
                  <option key={m.id} value={m.id}>{m.nombre}</option>
                ))}
              </select>
            </div>
          )}
          <button type="button" className="cred-btn-ghost" disabled={loading} onClick={cargar}>
            {loading ? '…' : 'Actualizar'}
          </button>
        </div>

        <div className={loading ? 'opacity-60' : ''}>
          {tab === 'redes' && redes && <TablaRedes items={redes.items} esSuperAdmin={!!ctx?.esSuperAdmin} onEliminar={(id, n) => eliminar('redes', id, n)} />}
          {tab === 'microredes' && microredes && <TablaMicroredes items={microredes.items} onEliminar={(id, n) => eliminar('microredes', id, n)} />}
          {tab === 'ipress' && ipress && <TablaIpress items={ipress.items} onEliminar={(id, n) => eliminar('ipress', id, n)} />}
        </div>

        <PaginacionBar
          pagina={pagina}
          total={totalActual}
          tamano={tab === 'redes' ? 12 : 15}
          onChange={setPagina}
        />
      </div>
    </div>
  );
}

function TablaRedes({ items, esSuperAdmin, onEliminar }: {
  items: RedFila[];
  esSuperAdmin: boolean;
  onEliminar: (id: number, nombre: string) => void;
}) {
  if (items.length === 0) return <Empty />;
  return (
    <div className="cred-scroll rounded border border-slate-100" style={{ maxHeight: 'min(52vh, 480px)' }}>
      <table className="cred-table cred-table-wrap min-w-[560px]">
        <thead>
          <tr>
            <th>Red</th>
            <th className="hidden sm:table-cell">Ubicación</th>
            <th className="text-right">Microredes</th>
            <th className="text-right">Acciones</th>
          </tr>
        </thead>
        <tbody>
          {items.map((r) => (
            <tr key={r.idRed}>
              <td>
                <span className="block text-[11px] font-medium text-slate-800">{r.nombre}</span>
                <span className="sm:hidden text-[10px] text-slate-400">{r.region} · {r.diresa}</span>
              </td>
              <td className="hidden sm:table-cell text-[10px] text-slate-500">
                {r.region} · {r.provincia} · {r.distrito} · {r.diresa}
              </td>
              <td className="text-right tabular-nums">{r.microredes}</td>
              <td className="text-right">
                <div className="flex justify-end gap-1">
                  {esSuperAdmin && (
                    <>
                      <a href={`/Organizacion/EditarRed?id=${r.idRed}`} className="cred-btn-ghost px-1.5 py-0.5">Editar</a>
                      <button type="button" className="cred-btn-ghost px-1.5 py-0.5 text-red-600" onClick={() => onEliminar(r.idRed, r.nombre)}>Eliminar</button>
                    </>
                  )}
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function TablaMicroredes({ items, onEliminar }: {
  items: MicroredFila[];
  onEliminar: (id: number, nombre: string) => void;
}) {
  if (items.length === 0) return <Empty />;
  return (
    <div className="cred-scroll rounded border border-slate-100" style={{ maxHeight: 'min(52vh, 480px)' }}>
      <table className="cred-table min-w-[480px]">
        <thead>
          <tr>
            <th>Microred</th>
            <th className="hidden sm:table-cell">Red</th>
            <th className="text-right">IPRESS</th>
            <th className="text-right">Acciones</th>
          </tr>
        </thead>
        <tbody>
          {items.map((m) => (
            <tr key={m.idMicrored}>
              <td className="font-medium text-slate-800">{m.nombre}</td>
              <td className="hidden sm:table-cell text-[10px] text-slate-500">{m.nombreRed}</td>
              <td className="text-right tabular-nums">{m.ipress}</td>
              <td className="text-right">
                <div className="flex justify-end gap-1">
                  <a href={`/Organizacion/EditarMicrored?id=${m.idMicrored}`} className="cred-btn-ghost px-1.5 py-0.5">Editar</a>
                  <button type="button" className="cred-btn-ghost px-1.5 py-0.5 text-red-600" onClick={() => onEliminar(m.idMicrored, m.nombre)}>Eliminar</button>
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function TablaIpress({ items, onEliminar }: {
  items: IpressFila[];
  onEliminar: (id: number, nombre: string) => void;
}) {
  if (items.length === 0) return <Empty />;
  return (
    <div className="cred-scroll rounded border border-slate-100" style={{ maxHeight: 'min(52vh, 480px)' }}>
      <table className="cred-table cred-table-wrap min-w-[520px]">
        <thead>
          <tr>
            <th>IPRESS</th>
            <th className="hidden sm:table-cell">Microred</th>
            <th className="hidden md:table-cell">RENIPRESS</th>
            <th className="text-right">Acciones</th>
          </tr>
        </thead>
        <tbody>
          {items.map((i) => (
            <tr key={i.idIpress}>
              <td>
                <span className="block text-[11px] font-medium text-slate-800">{i.nombre}</span>
                {i.direccion && <span className="block text-[10px] text-slate-400">{i.direccion}</span>}
              </td>
              <td className="hidden sm:table-cell text-[10px] text-slate-500">{i.nombreMicrored}</td>
              <td className="hidden md:table-cell"><code className="text-[10px]">{i.codigoRenipress ?? '—'}</code></td>
              <td className="text-right">
                <div className="flex justify-end gap-1">
                  <a href={`/Organizacion/EditarIpress?id=${i.idIpress}`} className="cred-btn-ghost px-1.5 py-0.5">Editar</a>
                  <button type="button" className="cred-btn-ghost px-1.5 py-0.5 text-red-600" onClick={() => onEliminar(i.idIpress, i.nombre)}>Eliminar</button>
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function Empty() {
  return <p className="py-10 text-center text-[11px] text-slate-400">Sin registros en este filtro</p>;
}
