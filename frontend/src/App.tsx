import { Navigate, Route, Routes } from "react-router-dom";
import { AppShell } from "./components/AppShell";
import { ProtectedRoute } from "./components/ProtectedRoute";
import { LoginPage } from "./pages/auth/LoginPage";
import { RegisterPage } from "./pages/auth/RegisterPage";
import { BookingPage } from "./pages/customer/BookingPage";
import { MyAppointmentsPage } from "./pages/customer/MyAppointmentsPage";
import { ProfilePage } from "./pages/customer/ProfilePage";
import { BarberDashboardPage } from "./pages/barber/BarberDashboardPage";
import { AdminCatalogPage } from "./pages/admin/AdminCatalogPage";
import { AdminTeamPage } from "./pages/admin/AdminTeamPage";
import { AdminSettingsPage } from "./pages/admin/AdminSettingsPage";
import { AdminReportsPage } from "./pages/admin/AdminReportsPage";
import { useAuth } from "./lib/auth";

function RootRedirect() {
  const { session } = useAuth();

  if (!session) {
    return <Navigate to="/login" replace />;
  }

  switch (session.user.role) {
    case "Admin":
      return <Navigate to="/admin/reports" replace />;
    case "Barber":
      return <Navigate to="/barber/dashboard" replace />;
    default:
      return <Navigate to="/customer/book" replace />;
  }
}

export default function App() {
  return (
    <AppShell>
      <Routes>
        <Route path="/" element={<RootRedirect />} />
        <Route path="/login" element={<LoginPage />} />
        <Route path="/register" element={<RegisterPage />} />

        <Route element={<ProtectedRoute roles={["Customer"]} />}>
          <Route path="/customer/book" element={<BookingPage />} />
          <Route path="/customer/appointments" element={<MyAppointmentsPage />} />
          <Route path="/customer/profile" element={<ProfilePage />} />
        </Route>

        <Route element={<ProtectedRoute roles={["Barber"]} />}>
          <Route path="/barber/dashboard" element={<BarberDashboardPage />} />
        </Route>

        <Route element={<ProtectedRoute roles={["Admin"]} />}>
          <Route path="/admin/catalog" element={<AdminCatalogPage />} />
          <Route path="/admin/team" element={<AdminTeamPage />} />
          <Route path="/admin/settings" element={<AdminSettingsPage />} />
          <Route path="/admin/reports" element={<AdminReportsPage />} />
        </Route>
      </Routes>
    </AppShell>
  );
}
