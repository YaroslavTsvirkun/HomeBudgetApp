import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from "react";

type Tone = "success" | "warning" | "error" | "info";

interface Toast {
  id: number;
  tone: Tone;
  title: string;
  text?: string;
}

interface ToastApi {
  show: (tone: Tone, title: string, text?: string) => void;
  /** Обробник помилки мутації: показує заголовок разом із (уже перекладеною) причиною. */
  failed: (title: string) => (error: Error) => void;
}

const ToastContext = createContext<ToastApi | null>(null);
let nextId = 1;

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<Toast[]>([]);
  // Таймери автоматичного закриття; скасовуються, коли сповіщення закривають раніше або провайдер зникає.
  const timers = useRef(new Map<number, ReturnType<typeof setTimeout>>());

  const dismiss = useCallback((id: number) => {
    clearTimeout(timers.current.get(id));
    timers.current.delete(id);
    setToasts((list) => list.filter((t) => t.id !== id));
  }, []);

  const show = useCallback(
    (tone: Tone, title: string, text?: string) => {
      const id = nextId++;
      setToasts((list) => [...list, { id, tone, title, text }]);
      timers.current.set(id, setTimeout(() => dismiss(id), tone === "warning" || tone === "error" ? 9000 : 4000));
    },
    [dismiss],
  );

  useEffect(() => {
    const pending = timers.current;
    return () => {
      pending.forEach((timer) => clearTimeout(timer));
      pending.clear();
    };
  }, []);

  const api = useMemo<ToastApi>(() => ({ show, failed: (title) => (error) => show("error", title, error.message) }), [show]);

  return (
    <ToastContext.Provider value={api}>
      {children}
      <div className="toasts" aria-live="polite">
        {toasts.map((t) => (
          <div key={t.id} className={`toast toast-${t.tone}`} role={t.tone === "error" ? "alert" : undefined}>
            <div className="toast-text">
              <strong>{t.title}</strong>
              {t.text ? <span>{t.text}</span> : null}
            </div>
            <button type="button" className="icon-button" onClick={() => dismiss(t.id)} aria-label="Закрити сповіщення">×</button>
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
