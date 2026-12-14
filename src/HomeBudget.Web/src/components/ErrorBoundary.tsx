import { Component, type ErrorInfo, type ReactNode } from "react";
import { isChunkLoadError, reloadOnce, reloadPage } from "../lib/chunkReload";
import { Card, Loading } from "./ui";

interface Props {
  children: ReactNode;
  /** Перезавантаження сторінки; тести підставляють свою функцію, бо jsdom не дає підмінити location.reload. */
  reload?: () => void;
}

interface State {
  error: unknown;
  hasError: boolean;
  reloading: boolean;
}

/**
 * Межа помилок рендеру: виняток у сторінці показує повідомлення замість білого екрана, а каркас довкола
 * (навігація, перемикач домогосподарств) лишається робочим. Скидається ключем — каркас передає адресу сторінки,
 * тож перехід в інший розділ знову показує вміст.
 */
export class ErrorBoundary extends Component<Props, State> {
  override state: State = { error: null, hasError: false, reloading: false };

  static getDerivedStateFromError(error: unknown): Partial<State> {
    return { error, hasError: true };
  }

  override componentDidCatch(error: unknown, info: ErrorInfo): void {
    if (isChunkLoadError(error) && reloadOnce(this.props.reload ?? reloadPage)) {
      this.setState({ reloading: true });
      return;
    }
    console.error("Помилка рендеру сторінки", error, info.componentStack);
  }

  override render(): ReactNode {
    const { error, hasError, reloading } = this.state;
    if (!hasError) {
      return this.props.children;
    }
    if (reloading) {
      return <Loading text="Завантажуємо нову версію застосунку…" />;
    }
    const reload = this.props.reload ?? reloadPage;
    return (
      <Card title={isChunkLoadError(error) ? "Не вдалося завантажити сторінку" : "Сторінку не вдалося показати"}>
        <div className="alert alert-error" role="alert">
          {isChunkLoadError(error)
            ? "Можливо, вийшла нова версія застосунку або зникло з'єднання з мережею."
            : "Під час відображення сторінки сталася помилка. Інші розділи доступні в меню."}
        </div>
        <div className="card-actions">
          <button type="button" className="btn btn-primary" onClick={reload}>Оновити сторінку</button>
        </div>
      </Card>
    );
  }
}
