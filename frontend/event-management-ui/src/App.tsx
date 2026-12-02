import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { ProtectedRoute } from './components/ProtectedRoute';
import { AuthProvider } from './context/AuthContext';
import { AdminDashboardPage } from './pages/AdminDashboardPage';
import { CheckoutPage } from './pages/CheckoutPage';
import { EventDetailsPage } from './pages/EventDetailsPage';
import { EventFormPage } from './pages/EventFormPage';
import { EventsPage } from './pages/EventsPage';
import { ForgotPasswordPage } from './pages/ForgotPasswordPage';
import { LandingPage } from './pages/LandingPage';
import { LoginPage } from './pages/LoginPage';
import { ManageBookingsPage } from './pages/ManageBookingsPage';
import { ManageEventsPage } from './pages/ManageEventsPage';
import { MyBookingsPage } from './pages/MyBookingsPage';
import { NotificationsPage } from './pages/NotificationsPage';
import { OrganiserDashboardPage } from './pages/OrganiserDashboardPage';
import { ParticipantDashboardPage } from './pages/ParticipantDashboardPage';
import { ProfilePage } from './pages/ProfilePage';
import { RegisterPage } from './pages/RegisterPage';
import { ReportsPage } from './pages/ReportsPage';
import { UserManagementPage } from './pages/UserManagementPage';

export function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <Routes>
          {/* Public Routes */}
          <Route path="/" element={<LandingPage />} />
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />
          <Route path="/forgot-password" element={<ForgotPasswordPage />} />
          <Route path="/events" element={<EventsPage />} />
          <Route path="/events/:id" element={<EventDetailsPage />} />

          {/* Authenticated Routes (All Roles) */}
          <Route element={<ProtectedRoute />}>
            <Route path="/dashboard" element={<ParticipantDashboardPage />} />
            <Route path="/events/:id/checkout" element={<CheckoutPage />} />
            <Route path="/my-bookings" element={<MyBookingsPage />} />
            <Route path="/notifications" element={<NotificationsPage />} />
            <Route path="/profile" element={<ProfilePage />} />
          </Route>

          {/* Event Organiser & Super Admin Routes */}
          <Route element={<ProtectedRoute allowedRoles={['EventOrganiser', 'SuperAdmin']} />}>
            <Route path="/organiser/dashboard" element={<OrganiserDashboardPage />} />
            <Route path="/events/new" element={<EventFormPage />} />
            <Route path="/events/:id/edit" element={<EventFormPage />} />
            <Route path="/manage/events" element={<ManageEventsPage />} />
            <Route path="/manage/bookings" element={<ManageBookingsPage />} />
            <Route path="/reports" element={<ReportsPage />} />
          </Route>

          {/* Super Admin Only Routes */}
          <Route element={<ProtectedRoute allowedRoles={['SuperAdmin']} />}>
            <Route path="/admin/dashboard" element={<AdminDashboardPage />} />
            <Route path="/admin/users" element={<UserManagementPage />} />
          </Route>

          {/* Fallback */}
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </BrowserRouter>
    </AuthProvider>
  );
}

export default App;
