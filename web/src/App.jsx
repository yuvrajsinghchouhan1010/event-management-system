import React, { useState } from 'react';
import { useAuth } from './auth';
import AuthPage from './pages/AuthPage';
import BrowseEventsPage from './pages/BrowseEventsPage';
import MyBookingsPage from './pages/MyBookingsPage';
import OrganiserPage from './pages/OrganiserPage';
import EventBookingsPage from './pages/EventBookingsPage';
import AdminUsersPage from './pages/AdminUsersPage';
import DashboardPage from './pages/DashboardPage';

export default function App() {
  const { user, logout } = useAuth();
  const [page, setPage] = useState('browse');
  const [selectedEvent, setSelectedEvent] = useState(null);

  const isParticipant = user?.role === 'Participant';
  const isOrganiserOrAdmin = user?.role === 'Organiser' || user?.role === 'SuperAdmin';
  const isSuperAdmin = user?.role === 'SuperAdmin';

  const handleAuthSuccess = (loggedInUser) => {
    if (loggedInUser.role === 'Participant') {
      setPage('browse');
    } else {
      setPage('dashboard');
    }
  };

  const handleLogout = () => {
    logout();
    setSelectedEvent(null);
    setPage('browse');
  };

  const renderPage = () => {
    if (page === 'auth') {
      return <AuthPage onSuccess={handleAuthSuccess} />;
    }

    if (page === 'my-bookings' && isParticipant) {
      return <MyBookingsPage />;
    }

    if (page === 'organiser' && isOrganiserOrAdmin) {
      return (
        <OrganiserPage
          onViewEventBookings={(eventId, eventTitle) => {
            setSelectedEvent({ eventId, eventTitle });
            setPage('event-bookings');
          }}
        />
      );
    }

    if (page === 'event-bookings' && isOrganiserOrAdmin && selectedEvent) {
      return (
        <EventBookingsPage
          eventId={selectedEvent.eventId}
          eventTitle={selectedEvent.eventTitle}
          onBack={() => setPage('organiser')}
        />
      );
    }

    if (page === 'dashboard' && isOrganiserOrAdmin) {
      return <DashboardPage />;
    }

    if (page === 'admin-users' && isSuperAdmin) {
      return <AdminUsersPage />;
    }

    return <BrowseEventsPage onRequireLogin={() => setPage('auth')} />;
  };

  return (
    <div className="app-shell">
      <header className="topbar">
        <div className="container topbar-inner">
          <div className="brand" onClick={() => setPage('browse')} role="button" tabIndex={0}>
            <strong>Meridian Events</strong>
          </div>

          <nav className="nav-links">
            <button
              type="button"
              className={`nav-btn ${page === 'browse' ? 'active' : ''}`}
              onClick={() => setPage('browse')}
            >
              Events
            </button>

            {isParticipant && (
              <button
                type="button"
                className={`nav-btn ${page === 'my-bookings' ? 'active' : ''}`}
                onClick={() => setPage('my-bookings')}
              >
                My Bookings
              </button>
            )}

            {isOrganiserOrAdmin && (
              <>
                <button
                  type="button"
                  className={`nav-btn ${page === 'organiser' || page === 'event-bookings' ? 'active' : ''}`}
                  onClick={() => setPage('organiser')}
                >
                  Manage
                </button>
                <button
                  type="button"
                  className={`nav-btn ${page === 'dashboard' ? 'active' : ''}`}
                  onClick={() => setPage('dashboard')}
                >
                  Dashboard
                </button>
              </>
            )}

            {isSuperAdmin && (
              <button
                type="button"
                className={`nav-btn ${page === 'admin-users' ? 'active' : ''}`}
                onClick={() => setPage('admin-users')}
              >
                Users
              </button>
            )}
          </nav>

          <div className="auth-controls">
            {user ? (
              <>
                <span className="user-pill">
                  {user.name} &middot; {user.role}
                </span>
                <button type="button" className="btn btn-secondary btn-sm" onClick={handleLogout}>
                  Sign out
                </button>
              </>
            ) : (
              <button
                type="button"
                className="btn btn-primary btn-sm"
                onClick={() => setPage('auth')}
              >
                Sign in
              </button>
            )}
          </div>
        </div>
      </header>

      <main className="container main-content">{renderPage()}</main>
    </div>
  );
}
