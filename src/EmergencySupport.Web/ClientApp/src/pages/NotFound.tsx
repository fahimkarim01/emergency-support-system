import { useTranslation } from "react-i18next";
import { LinkButton, useTitle } from "../components/ui";
import { homeFor, useSession } from "../lib/session";

export default function NotFound() {
  const { t } = useTranslation();
  const { session } = useSession();
  useTitle(t("notFound.title"));
  return (
    <div className="mx-auto flex max-w-md flex-col items-center gap-4 px-4 py-24 text-center">
      <p className="num text-7xl font-black text-primary">404</p>
      <h1 className="text-2xl font-bold">{t("notFound.title")}</h1>
      <p className="text-fg-mute">{t("notFound.sub")}</p>
      <LinkButton to={homeFor(session?.user?.role)}>{t("notFound.home")}</LinkButton>
    </div>
  );
}
