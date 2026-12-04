import React, { useEffect, useState } from 'react';
import { api } from '../api';
import { useAuth } from '../auth';

export default function DashboardPage() {
  const { user } = useAuth();
  const [summary, setSummary] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    const load = async () => {
      setLoading(true);
      setError('');
      try {
        const data = await api.getReportSummary();
        setSummary(data);
      } catch (err) {
        setError(err.message || 'Failed to load dashboard summary.');
      } finally {
        setLoading(false);
      }
    };
    load();
  }, []);

  return (
    <section>
      <div className="page-header">
        <div>
          <h2>Reports & Dashboard</h2>
          <p className="muted">
            {user?.role === 'SuperAdmin'
              ? 'System-wide summary across all events and users.'
              : 'Summary across your organised events.'}
          </p>
        </div>
      </div>

      {error && <div className="alert alert-error">{error}</div>}

      {loading ? (
        <p className="muted">Loading dashboard...</p>
      ) : summary ? (
        <>
          <div className="stats-grid">
            <div className="card stat-card">
              <span className="stat-label">
                {user?.role === 'SuperAdmin' ? 'Total Users' : 'Unique Participants'}
              </span>
              <strong className="stat-value">{summary.totalUsers}</strong>
            </div>
            <div className="card stat-card">
              <span className="stat-label">Total Events</span>
              <strong className="stat-value">{summary.totalEvents}</strong>
            </div>
            <div className="card stat-card">
              <span className="stat-label">Total Active Bookings</span>
              <strong className="stat-value">{summary.totalActiveBookings}</strong>
            </div>
          </div>

          <div className="table-wrap card">
            <h3>Per-Event Seat Breakdown</h3>
            {summary.events.length === 0 ? (
              <p className="muted">No events to report yet.</p>
            ) : (
              <table>
                <thead>
                  <tr>
                    <th>Event</th>
                    <th>Status</th>
                    <th>Date</th>
                    <th>Venue</th>
                    <th>Seats Booked</th>
                    <th>Capacity</th>
                    <th>Seats Left</th>
                  </tr>
                </thead>
                <tbody>
                  {summary.events.map((row) => (
                    <tr key={row.eventId}>
                      <td>{row.title}</td>
                      <td>
                        <span className={`badge badge-${row.status.toLowerCase()}`}>
                          {row.status}
                        </span>
                      </td>
                      <td>{new Date(row.date).toLocaleDateString()}</td>
                      <td>{row.venue}</td>
                      <td>{row.seatsBooked}</td>
                      <td>{row.capacity}</td>
                      <td><strong>{row.seatsLeft}</strong></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </div>
        </>
      ) : null}
    </section>
  );
}
