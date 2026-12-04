import React, { useEffect, useState } from 'react';
import { api } from '../api';
import { useAuth } from '../auth';

export default function BrowseEventsPage({ onRequireLogin }) {
  const { user } = useAuth();
  const [events, setEvents] = useState([]);
  const [activeEventIds, setActiveEventIds] = useState(new Set());
  const [categoryFilter, setCategoryFilter] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');
  const [bookingIdInFlight, setBookingIdInFlight] = useState(null);

  const loadData = async (cat = categoryFilter) => {
    setLoading(true);
    setError('');
    try {
      const list = await api.getPublishedEvents(cat);
      setEvents(list);

      if (user?.role === 'Participant') {
        const myBookings = await api.getMyBookings();
        const activeIds = new Set(
          myBookings.filter((b) => b.status === 'Active').map((b) => b.eventId)
        );
        setActiveEventIds(activeIds);
      } else {
        setActiveEventIds(new Set());
      }
    } catch (err) {
      setError(err.message || 'Failed to load events.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadData('');
  }, [user?.id, user?.role]);

  const handleBook = async (eventId) => {
    if (!user) {
      onRequireLogin();
      return;
    }

    setError('');
    setMessage('');
    setBookingIdInFlight(eventId);
    try {
      await api.bookSeat(eventId);
      setMessage('Seat booked successfully.');
      await loadData(categoryFilter);
    } catch (err) {
      setError(err.message || 'Unable to book seat.');
    } finally {
      setBookingIdInFlight(null);
    }
  };

  const handleFilterSubmit = (e) => {
    e.preventDefault();
    loadData(categoryFilter);
  };

  return (
    <section>
      <div className="page-header">
        <div>
          <h2>Published Events</h2>
          <p className="muted">Browse upcoming published events and reserve your seat.</p>
        </div>

        <form onSubmit={handleFilterSubmit} className="inline-form">
          <input
            type="text"
            placeholder="Filter by category..."
            value={categoryFilter}
            onChange={(e) => setCategoryFilter(e.target.value)}
          />
          <button type="submit" className="btn btn-secondary">Filter</button>
          {categoryFilter && (
            <button
              type="button"
              className="btn btn-secondary"
              onClick={() => {
                setCategoryFilter('');
                loadData('');
              }}
            >
              Clear
            </button>
          )}
        </form>
      </div>

      {error && <div className="alert alert-error">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      {loading ? (
        <p className="muted">Loading events...</p>
      ) : events.length === 0 ? (
        <div className="card">
          <p className="muted">No published events found.</p>
        </div>
      ) : (
        <div className="event-grid">
          {events.map((ev) => {
            const isFull = ev.seatsLeft <= 0;
            const isBooked = activeEventIds.has(ev.id);
            const isParticipant = user?.role === 'Participant';

            return (
              <article key={ev.id} className="card event-card">
                <div className="event-card-top">
                  <h3>{ev.title}</h3>
                  {ev.category && <span className="badge badge-neutral">{ev.category}</span>}
                </div>

                {ev.description && <p className="event-desc">{ev.description}</p>}

                <dl className="meta-list">
                  <div>
                    <dt>Date</dt>
                    <dd>{new Date(ev.date).toLocaleString()}</dd>
                  </div>
                  <div>
                    <dt>Venue</dt>
                    <dd>{ev.venue}</dd>
                  </div>
                  <div>
                    <dt>Organiser</dt>
                    <dd>{ev.organiserName || 'Meridian Events'}</dd>
                  </div>
                  <div>
                    <dt>Availability</dt>
                    <dd>
                      <strong>{ev.seatsLeft}</strong> seats left ({ev.seatsBooked}/{ev.capacity} booked)
                    </dd>
                  </div>
                </dl>

                <div className="card-actions">
                  {!user ? (
                    <button
                      type="button"
                      className="btn btn-primary"
                      onClick={onRequireLogin}
                    >
                      Login to Book
                    </button>
                  ) : !isParticipant ? (
                    <span className="muted small-note">
                      Logged in as {user.role} (Participant role books seats)
                    </span>
                  ) : isBooked ? (
                    <button type="button" className="btn btn-secondary" disabled>
                      Already Booked
                    </button>
                  ) : (
                    <button
                      type="button"
                      className="btn btn-primary"
                      disabled={isFull || bookingIdInFlight === ev.id}
                      onClick={() => handleBook(ev.id)}
                    >
                      {bookingIdInFlight === ev.id
                        ? 'Booking...'
                        : isFull
                          ? 'Event Full'
                          : 'Book Seat'}
                    </button>
                  )}
                </div>
              </article>
            );
          })}
        </div>
      )}
    </section>
  );
}
