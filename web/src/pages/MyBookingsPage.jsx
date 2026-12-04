import React, { useEffect, useState } from 'react';
import { api } from '../api';

export default function MyBookingsPage() {
  const [bookings, setBookings] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');
  const [cancellingId, setCancellingId] = useState(null);

  const loadBookings = async () => {
    setLoading(true);
    setError('');
    try {
      const list = await api.getMyBookings();
      setBookings(list);
    } catch (err) {
      setError(err.message || 'Failed to load bookings.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadBookings();
  }, []);

  const handleCancel = async (bookingId) => {
    setError('');
    setMessage('');
    setCancellingId(bookingId);
    try {
      await api.cancelBooking(bookingId);
      setMessage('Booking cancelled. Seat freed immediately.');
      await loadBookings();
    } catch (err) {
      setError(err.message || 'Could not cancel booking.');
    } finally {
      setCancellingId(null);
    }
  };

  return (
    <section>
      <div className="page-header">
        <div>
          <h2>My Bookings</h2>
          <p className="muted">Your active and cancelled event registrations.</p>
        </div>
      </div>

      {error && <div className="alert alert-error">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      {loading ? (
        <p className="muted">Loading your bookings...</p>
      ) : bookings.length === 0 ? (
        <div className="card">
          <p className="muted">You have not booked any events yet.</p>
        </div>
      ) : (
        <div className="table-wrap card">
          <table>
            <thead>
              <tr>
                <th>Event</th>
                <th>Event Date</th>
                <th>Venue</th>
                <th>Event Status</th>
                <th>Booking Status</th>
                <th>Booked At</th>
                <th>Action</th>
              </tr>
            </thead>
            <tbody>
              {bookings.map((b) => (
                <tr key={b.id}>
                  <td>{b.eventTitle}</td>
                  <td>{new Date(b.eventDate).toLocaleString()}</td>
                  <td>{b.eventVenue}</td>
                  <td>
                    <span className={`badge badge-${b.eventStatus.toLowerCase()}`}>
                      {b.eventStatus}
                    </span>
                  </td>
                  <td>
                    <span className={`badge badge-${b.status.toLowerCase()}`}>
                      {b.status}
                    </span>
                  </td>
                  <td>{new Date(b.createdAt).toLocaleString()}</td>
                  <td>
                    {b.status === 'Active' ? (
                      <button
                        type="button"
                        className="btn btn-danger btn-sm"
                        disabled={cancellingId === b.id}
                        onClick={() => handleCancel(b.id)}
                      >
                        {cancellingId === b.id ? 'Cancelling...' : 'Cancel'}
                      </button>
                    ) : (
                      <span className="muted small-note">
                        Cancelled {b.cancelledAt ? new Date(b.cancelledAt).toLocaleDateString() : ''}
                      </span>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
