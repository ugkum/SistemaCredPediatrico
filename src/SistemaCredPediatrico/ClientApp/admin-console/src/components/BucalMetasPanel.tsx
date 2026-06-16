import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { indicadoresBucalMetaApi, type BucalMetaItem } from '../api/indicadoresBucalClient';

interface Props {
  anio: number;
  open: boolean;
  onClose: () => void;
  onSaved: () => void;
}

export function BucalMetasPanel({ anio, open, onClose, onSaved }: Props) {
  const [items, setItems] = useState<BucalMetaItem[]>([]);
  const [draft, setDraft] = useState<Record<string, number>>({});
  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [importando, setImportando] = useState(false);
  const [msg, setMsg] = useState<string | null>(null);
  const fileRef = useRef<HTMLInputElement>(null);

  const cargar = useCallback(async () => {
    setLoading(true);
    setMsg(null);
    try {
      const r = await indicadoresBucalMetaApi.listar(anio);
      setItems(r.items);
      setDraft(Object.fromEntries(r.items.map((i) => [i.idMeta, i.valorMeta])));
    } catch (e) {
      setMsg(e instanceof Error ? e.message : 'Error al cargar metas');
    } finally {
      setLoading(false);
    }
  }, [anio]);

  useEffect(() => {
    if (open) cargar();
  }, [open, cargar]);

  const grupos = useMemo(() => {
    const map = new Map<string, BucalMetaItem[]>();
    for (const item of items) {
      const key = item.idIndicador;
      if (!map.has(key)) map.set(key, []);
      map.get(key)!.push(item);
    }
    return [...map.entries()];
  }, [items]);

  const guardar = async () => {
    setSaving(true);
    setMsg(null);
    try {
      await indicadoresBucalMetaApi.guardar(
        anio,
        items.map((i) => ({ idMeta: i.idMeta, valorMeta: draft[i.idMeta] ?? 0 }))
      );
      setMsg('Metas guardadas correctamente.');
      onSaved();
      await cargar();
    } catch (e) {
      setMsg(e instanceof Error ? e.message : 'Error al guardar');
    } finally {
      setSaving(false);
    }
  };

  const onImport = async (file: File) => {
    setImportando(true);
    setMsg(null);
    try {
      const r = await indicadoresBucalMetaApi.importar(file, anio);
      setItems(r.items);
      setDraft(Object.fromEntries(r.items.map((i) => [i.idMeta, i.valorMeta])));
      setMsg(
        `Importación OK: ${r.insertadas} nuevas, ${r.actualizadas} actualizadas` +
          (r.omitidas ? `, ${r.omitidas} omitidas` : '') +
          '.'
      );
      onSaved();
    } catch (e) {
      setMsg(e instanceof Error ? e.message : 'Error al importar Excel');
    } finally {
      setImportando(false);
      if (fileRef.current) fileRef.current.value = '';
    }
  };

  if (!open) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-start justify-center overflow-y-auto bg-black/40 p-4 pt-8">
      <div className="w-full max-w-3xl rounded-lg bg-white shadow-xl">
        <div className="flex items-center justify-between border-b px-4 py-3">
          <div>
            <p className="text-sm font-semibold text-slate-800">Metas odontología — {anio}</p>
            <p className="text-[11px] text-slate-500">
              Importe desde Excel (pestaña «Metas») o edite valores manualmente.
            </p>
          </div>
          <button type="button" className="cred-btn-ghost text-xs" onClick={onClose}>Cerrar</button>
        </div>

        <div className="flex flex-wrap gap-2 border-b px-4 py-2">
          <a
            href={indicadoresBucalMetaApi.plantillaUrl(anio)}
            className="cred-btn-ghost text-[11px]"
            download
          >
            Descargar plantilla
          </a>
          <label className="cred-btn-ghost cursor-pointer text-[11px]">
            {importando ? 'Importando…' : 'Importar Excel'}
            <input
              ref={fileRef}
              type="file"
              accept=".xlsx,.xls"
              className="hidden"
              disabled={importando}
              onChange={(e) => {
                const f = e.target.files?.[0];
                if (f) onImport(f);
              }}
            />
          </label>
          <button type="button" className="cred-btn-primary text-[11px]" disabled={saving || loading} onClick={guardar}>
            {saving ? 'Guardando…' : 'Guardar cambios'}
          </button>
        </div>

        {msg && (
          <p className="mx-4 mt-2 rounded bg-sky-50 px-2 py-1 text-[11px] text-sky-900">{msg}</p>
        )}

        <div className="max-h-[60vh] overflow-auto p-4">
          {loading ? (
            <p className="text-center text-sm text-slate-500">Cargando metas…</p>
          ) : (
            grupos.map(([idInd, filas]) => (
              <div key={idInd} className="mb-4">
                <p className="mb-1 text-[11px] font-semibold text-violet-900">
                  {filas[0]?.indicadorTitulo ?? idInd}
                  <span className="ml-1 font-normal text-slate-400">({idInd})</span>
                </p>
                <table className="w-full text-left text-[11px]">
                  <thead>
                    <tr className="border-b text-slate-500">
                      <th className="py-1 pr-2">ID</th>
                      <th className="py-1 pr-2">Descripción</th>
                      <th className="py-1 w-24 text-right">Meta</th>
                    </tr>
                  </thead>
                  <tbody>
                    {filas.map((f) => (
                      <tr key={f.idMeta} className="border-b border-slate-100">
                        <td className="py-1 pr-2 font-mono text-[10px] text-slate-500">{f.idMeta}</td>
                        <td className="py-1 pr-2">{f.descripcion}</td>
                        <td className="py-1 text-right">
                          <input
                            type="number"
                            min={0}
                            className="cred-input w-20 text-right text-[11px]"
                            value={draft[f.idMeta] ?? 0}
                            onChange={(e) =>
                              setDraft((d) => ({ ...d, [f.idMeta]: Math.max(0, Number(e.target.value) || 0) }))
                            }
                          />
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            ))
          )}
        </div>
      </div>
    </div>
  );
}
