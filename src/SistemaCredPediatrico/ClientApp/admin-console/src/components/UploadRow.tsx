import { useRef, useState, type DragEvent } from 'react';
import { JobProgress } from './JobProgress';

interface Props {
  label: string;
  hint: string;
  busy: boolean;
  fase?: string;
  pct: number;
  error?: string;
  color?: 'green' | 'blue' | 'teal' | 'amber';
  onUpload: (file: File) => Promise<void>;
}

function formatBytes(n: number) {
  if (n < 1024) return `${n} B`;
  if (n < 1024 * 1024) return `${(n / 1024).toFixed(1)} KB`;
  return `${(n / (1024 * 1024)).toFixed(1)} MB`;
}

export function UploadRow({ label, hint, busy, fase, pct, error, color = 'green', onUpload }: Props) {
  const inputRef = useRef<HTMLInputElement>(null);
  const [file, setFile] = useState<File | null>(null);
  const [uploading, setUploading] = useState(false);
  const [localError, setLocalError] = useState<string>();
  const [dragOver, setDragOver] = useState(false);
  const locked = busy || uploading;
  const displayError = error ?? localError;

  const pickFile = (f: File | undefined) => {
    if (!f) return;
    if (!f.name.toLowerCase().endsWith('.csv')) {
      setLocalError('Solo archivos .csv');
      return;
    }
    setLocalError(undefined);
    setFile(f);
  };

  const submit = async (selected?: File) => {
    const target = selected ?? file ?? inputRef.current?.files?.[0];
    if (!target) {
      setLocalError('Seleccione CSV');
      return;
    }
    setLocalError(undefined);
    setUploading(true);
    try {
      await onUpload(target);
      if (inputRef.current) inputRef.current.value = '';
      setFile(null);
    } catch (e) {
      setLocalError(e instanceof Error ? e.message : 'Error al subir');
    } finally {
      setUploading(false);
    }
  };

  const onDrop = (e: DragEvent) => {
    e.preventDefault();
    setDragOver(false);
    if (locked) return;
    pickFile(e.dataTransfer.files?.[0]);
  };

  return (
    <div className={`border-b border-slate-100 last:border-0 ${locked ? 'bg-amber-50/40' : ''}`}>
      <div className="flex flex-wrap items-center gap-2 px-3 py-2.5">
        <div className="w-28 shrink-0">
          <p className="text-xs font-medium text-slate-700">{label}</p>
          <p className="text-[10px] text-slate-400">{hint}</p>
        </div>

        <div
          role="button"
          tabIndex={0}
          className={`cred-upload-zone flex min-w-0 flex-1 ${dragOver ? 'cred-upload-zone-active' : ''} ${locked ? 'pointer-events-none opacity-60' : ''}`}
          onDragOver={(e) => {
            e.preventDefault();
            if (!locked) setDragOver(true);
          }}
          onDragLeave={() => setDragOver(false)}
          onDrop={onDrop}
          onClick={() => !locked && inputRef.current?.click()}
          onKeyDown={(e) => e.key === 'Enter' && !locked && inputRef.current?.click()}
        >
          <input
            ref={inputRef}
            type="file"
            accept=".csv,text/csv"
            className="hidden"
            disabled={locked}
            onChange={(e) => pickFile(e.target.files?.[0] ?? undefined)}
          />
          <i className="fas fa-file-csv shrink-0 text-slate-400" aria-hidden />
          <span className="min-w-0 flex-1 truncate text-[11px] text-slate-600">
            {file ? (
              <>
                <span className="font-medium text-slate-800">{file.name}</span>
                <span className="ml-1 text-slate-400">({formatBytes(file.size)})</span>
              </>
            ) : (
              'Arrastre CSV aquí o clic para elegir'
            )}
          </span>
        </div>

        <span className={`shrink-0 text-[10px] tabular-nums ${locked ? 'text-amber-700' : 'text-slate-400'}`}>
          {locked ? `${pct}%` : 'Listo'}
        </span>

        <button
          type="button"
          className="cred-btn-primary shrink-0"
          disabled={locked || !file}
          onClick={() => submit()}
        >
          {uploading ? 'Subiendo…' : 'Subir'}
        </button>
      </div>

      {(locked || displayError) && (
        <div className="px-3 pb-2">
          <JobProgress
            fase={fase}
            pct={pct}
            error={displayError}
            active={locked && !displayError}
            color={color}
            compact
          />
        </div>
      )}
    </div>
  );
}
