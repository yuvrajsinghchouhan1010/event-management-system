import React, { useEffect, useState } from 'react';
import { api } from '../api';

export default function EventBookingsPage({ eventId, eventTitle, onBack }) {
  const [participants, setParticipants] = useState([]);
  const [eventInfo, setEventInfo] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');

  const loadBookings = async () => {
    setLoading(true);
    setError('');
    try {
      const [ev, list] = await Promise.all([
        api.getEvent(eventId),
        api.getEventBookings(eventId)
      ]);
      setEventInfo(ev);
      setParticipants(list);
    } catch (err) {
      setError(err.message || 'Failed to load event bookings.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    if (eventId) {
      loadBookings();
    }
  }, [eventId]);

  const handleCancelParticipant = async (bookingId) => {
    setError('');
    setMessage('');
    try {
      await api.cancelBooking(bookingId);
      setMessage('Participant booking cancelled.');
      await loadBookings();
    } catch (err) {
      setError(err.message || 'Failed to cancel booking.');
    }
  };

  return (
    <section>
      <div className="page-header">
        <div>
          <h2>Event Bookings: {eventInfo?.title || eventTitle}</h2>
          {eventInfo && (
            <p className="muted">
              {eventInfo.seatsBooked} / {eventInfo.capacity} seats booked &middot;{' '}
              {eventInfo.seatsLeft} left
            </p>
          )}
        </div>
        <button type="button" className="btn btn-secondary" onClick={onBack}>
          &larr; Back to Events
        </button>
      </div>

      {error && <div className="alert alert-error">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      {loading ? (
        <p className="muted">Loading participants...</p>
      ) : participants.length === 0 ? (
        <div className="card">
          <p className="muted">No bookings recorded for this event yet.</p>
        </div>
      ) : (
        <div className="table-wrap card">
          <table>
            <thead>
              <tr>
                <th>Participant Name</th>
                <th>Email</th>
                <th>Booking Date</th>
                <th>Status</th>
                <th>Action</th>
              </tr>
            </thead>
            <tbody>
              {participants.map((p) => (
                <tr key={p.bookingId}>
                  <td>{p.participantName}</td>
                  <td>{p.participantEmail}</td>
                  <td>{new Date(p.createdAt).toLocaleString()}</td>
                  <td>
                    <span className={`badge badge-${p.status.toLowerCase()}`}>
                      {p.status}
                    </span>
                  </td>
                  <td>
                    {p.status === 'Active' ? (
                      <button
                        type="button"
                        className="btn btn-danger btn-sm"
                        onClick={() => handleCancelParticipant(p.bookingId)}
                      >
                        Cancel Booking
                      </button>
                    ) : (
                      <span className="muted small-note">Cancelled</span>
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
