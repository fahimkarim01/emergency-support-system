import { lazy, Suspense } from "react";
import { Route, Routes, useLocation } from "react-router-dom";
import { AppShell, AuthLayout, PublicLayout } from "./components/Layouts";
import { Tour } from "./components/Tour";
import { Spinner } from "./components/ui";
import Landing from "./pages/Landing";
import { Login, Register, DemoEnded } from "./pages/Auth";
import NotFound from "./pages/NotFound";
import { Numbers } from "./components/Numbers";
import Profile from "./pages/Profile";

const CitizenHome = lazy(() => import("./pages/citizen/Home"));
const Report = lazy(() => import("./pages/citizen/Report"));
const Track = lazy(() => import("./pages/citizen/Track"));
const Requests = lazy(() => import("./pages/citizen/Requests"));
const ResponderHome = lazy(() => import("./pages/responder/Home"));
const ResponderHistory = lazy(() => import("./pages/responder/History"));
const Console = lazy(() => import("./pages/operator/Console"));
const MapPage = lazy(() => import("./pages/operator/MapPage"));
const Responders = lazy(() => import("./pages/operator/Responders"));
const Overview = lazy(() => import("./pages/admin/Overview"));
const Users = lazy(() => import("./pages/admin/Users"));
const Audit = lazy(() => import("./pages/admin/Audit"));

export function App() {
  const loc = useLocation();
  return (
    <>
      <Tour autoOpen={loc.pathname === "/"} />
      <Suspense fallback={<Spinner />}>
        <Routes>
          <Route element={<PublicLayout />}>
            <Route path="/" element={<Landing />} />
            <Route path="/demo-ended" element={<DemoEnded />} />
            <Route path="*" element={<NotFound />} />
          </Route>
          <Route element={<AuthLayout />}>
            <Route path="/login" element={<Login />} />
            <Route path="/register" element={<Register />} />
          </Route>
          <Route path="/app" element={<AppShell roles={["Citizen"]} />}>
            <Route index element={<CitizenHome />} />
            <Route path="report" element={<Report />} />
            <Route path="requests" element={<Requests />} />
            <Route path="requests/:id" element={<Track />} />
            <Route path="numbers" element={<div className="space-y-4"><Numbers /></div>} />
            <Route path="profile" element={<Profile />} />
            <Route path="*" element={<NotFound />} />
          </Route>
          <Route path="/responder" element={<AppShell roles={["Responder"]} />}>
            <Route index element={<ResponderHome />} />
            <Route path="history" element={<ResponderHistory />} />
            <Route path="profile" element={<Profile />} />
            <Route path="*" element={<NotFound />} />
          </Route>
          <Route path="/operator" element={<AppShell roles={["Operator"]} />}>
            <Route index element={<Console />} />
            <Route path="map" element={<MapPage />} />
            <Route path="responders" element={<div className="mx-auto max-w-5xl px-4 py-6"><Responders /></div>} />
            <Route path="profile" element={<div className="mx-auto max-w-3xl px-4 py-6"><Profile /></div>} />
            <Route path="*" element={<NotFound />} />
          </Route>
          <Route path="/admin" element={<AppShell roles={["Admin"]} />}>
            <Route index element={<Overview />} />
            <Route path="console" element={<Console />} />
            <Route path="users" element={<Users />} />
            <Route path="audit" element={<Audit />} />
            <Route path="profile" element={<Profile />} />
            <Route path="*" element={<NotFound />} />
          </Route>
        </Routes>
      </Suspense>
    </>
  );
}
