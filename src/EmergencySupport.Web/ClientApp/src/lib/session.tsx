import { createContext, useContext, useEffect, type ReactNode } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { loadSession } from "./api";
import type { SessionInfo } from "./types";

interface Ctx { session: SessionInfo | undefined; loading: boolean; refresh: () => Promise<void> }
const SessionCtx = createContext<Ctx>({ session: undefined, loading: true, refresh: async () => {} });

export function SessionProvider({ children }: { children: ReactNode }) {
  const qc = useQueryClient();
  const q = useQuery({ queryKey: ["session"], queryFn: loadSession, staleTime: 60_000, retry: 1 });
  const refresh = async () => { await qc.invalidateQueries({ queryKey: ["session"] }); await qc.refetchQueries({ queryKey: ["session"] }); };
  useEffect(() => {
    const expired = () => { void qc.invalidateQueries({ queryKey: ["session"] }); };
    window.addEventListener("ess:unauthorized", expired);
    return () => window.removeEventListener("ess:unauthorized", expired);
  }, []);
  return <SessionCtx.Provider value={{ session: q.data, loading: q.isLoading, refresh }}>{children}</SessionCtx.Provider>;
}

export const useSession = () => useContext(SessionCtx);
export const homeFor = (role?: string) => role === "Citizen" ? "/app" : role === "Responder" ? "/responder" : role === "Operator" ? "/operator" : role === "Admin" ? "/admin" : "/";
