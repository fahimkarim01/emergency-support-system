import type { SessionInfo } from "./types";

export class ApiError extends Error {
  constructor(public status: number, public code: string, message: string) { super(message); }
}

let csrf = "";
export const setCsrf = (t: string) => { csrf = t; };

async function request<T>(method: string, url: string, body?: unknown): Promise<T> {
  let res: Response;
  try {
    res = await fetch(url, {
      method,
      credentials: "same-origin",
      headers: { Accept: "application/json", ...(body !== undefined ? { "Content-Type": "application/json" } : {}), ...(method !== "GET" ? { RequestVerificationToken: csrf } : {}) },
      body: body === undefined ? undefined : JSON.stringify(body)
    });
  } catch {
    throw new ApiError(0, "network", "network");
  }
  if (res.ok) {
    if (res.status === 204) return undefined as T;
    const text = await res.text();
    return (text ? JSON.parse(text) : undefined) as T;
  }
  let code = res.status === 401 ? "unauthorized" : res.status === 429 ? "rate" : res.status >= 500 ? "server" : "invalid";
  let message = "";
  try {
    const p = await res.json();
    if (p?.code) code = p.code;
    message = p?.detail ?? p?.title ?? "";
  } catch { }
  if (res.status === 401 && !url.includes("/auth/login") && !url.includes("/api/v1/session")) window.dispatchEvent(new Event("ess:unauthorized"));
  throw new ApiError(res.status, code, message);
}

export const api = {
  get: <T>(url: string) => request<T>("GET", url),
  post: <T = void>(url: string, body: unknown = {}) => request<T>("POST", url, body),
  put: <T = void>(url: string, body: unknown) => request<T>("PUT", url, body)
};

export async function loadSession(): Promise<SessionInfo> {
  const s = await api.get<SessionInfo>("/api/v1/session");
  setCsrf(s.csrf);
  return s;
}
