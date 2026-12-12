import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from "react";

type Tone = "success" | "warning" | "error" | "info";

interface Toast {
  id: number;
  tone: Tone;
  title: string;
  text?: string;
}

interface ToastApi {
  show: (tone: Tone, title: string, text?: string) => void;
  /** Error handler for a mutation: shows the title with the (already translated) reason. */
  failed: (title: string) => (error: Error) => void;
}

const ToastContext = createContext<ToastApi | null>(null);
let nextId = 1;

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<Toast[]>([]);

  const dismiss = useCallback((id: number) => setToasts((list) => list.filter((t) => t.id !== id)), []);

  const show = useCallback(
    (tone: Tone, title: string, text?: string) => {
      const id = nextId++;
      setToasts((list) => [...list, { id, tone, title, text }]);
      setTimeout(() => dismiss(id), tone === "warning" || tone === "error" ? 9000 : 4000);
    },
    [dismiss],
  );

  const api = useMemo<ToastApi>(() => ({ show, failed: (title) => (error) => show("error", title, error.message) }), [show]);

  return (
    <ToastContext.Provider value={api}>
      {children}
      <div className="toasts" aria-live="polite">
        {toasts.map((t) => (
          <div key={t.id} className={`toast toast-${t.tone}`} onClick={() => dismiss(t.id)}>
            <strong>{t.title}</strong>
            {t.text ? <span>{t.text}</span> : null}
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  );
}

export function useToasts(): ToastApi {
  const api = useContext(ToastContext);
  if (!api) {
    throw new Error("useToasts must be used inside ToastProvider.");
  }
  return api;
}
