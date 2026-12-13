import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router";
import { Card, ErrorBox, Loading } from "../components/ui";
import { useSession } from "../session/SessionContext";

/** Сюди Keycloak повертає після входу: обмінюємо код на токени й повертаємося туди, звідки почали. */
export function AuthCallbackPage() {
  const { completeSignIn } = useSession();
  const navigate = useNavigate();
  const [error, setError] = useState<unknown>(null);

  useEffect(() => {
    completeSignIn()
      .then((returnTo) => navigate(returnTo, { replace: true }))
      .catch((e: unknown) => setError(e));
  }, [completeSignIn, navigate]);

  if (!error) {
    return <Loading />;
  }
  return (
    <div className="login-page">
      <Card title="Не вдалося увійти">
        <ErrorBox error={error} />
        <Link to="/login" className="link">Спробувати ще раз</Link>
      </Card>
    </div>
  );
}
