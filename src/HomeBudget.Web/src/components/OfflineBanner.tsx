import { useOnline } from "../lib/offline";

export function OfflineBanner() {
  const online = useOnline();
  if (online) {
    return null;
  }
  return (
    <div className="offline-banner" role="status">
      Немає з'єднання з мережею: показано останні завантажені дані, внести зміни можна буде після відновлення зв'язку.
    </div>
  );
}
