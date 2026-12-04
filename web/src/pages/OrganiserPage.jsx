import React, { useEffect, useState } from 'react';
import { api } from '../api';
import { useAuth } from '../auth';

const EMPTY_FORM = {
  title: '',
  description: '',
  category: '',
  date: '',
  venue: '',
  capacity: 50
};

function toDateTimeLocalValue(isoString) {
  if (!isoString) return '';
  const d = new Date(isoString);
  const pad = (n) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

export default function OrganiserPage({ onViewEventBookings }) {
  const { user } = useAuth();
  const [events, setEvents] = useState([]);
  const [form, setForm] = useState(EMPTY_FORM);
  const [editingId, setEditingId] = useState(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');

  const loadEvents = async () => {
    setLoading(true);
    setError('');
    try {
      const list = await api.getManagedEvents();
      setEvents(list);
    } catch (err) {
      setError(err.message || 'Failed to load events.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadEvents();
  }, []);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError('');
    setMessage('');
    setSaving(true);

    const payload = {
      title: form.title,
      description: form.description || null,
      category: form.category || null,
      date: new Date(form.date).toISOString(),
      venue: form.venue,
      capacity: Number(form.capacity)
    };

    try {
      if (editingId) {
        await api.updateEvent(editingId, payload);
        setMessage('Event updated.');
      } else {
        await api.createEvent(payload);
        setMessage('Draft event created.');
      }
      setForm(EMPTY_FORM);
      setEditingId(null);
      await loadEvents();
    } catch (err) {
      setError(err.message || 'Failed to save event.');
    } finally {
      setSaving(false);
    }
  };

  const startEdit = (ev) => {
    setEditingId(ev.id);
    setForm({
      title: ev.title,
      description: ev.description || '',
      category: ev.category || '',
      date: toDateTimeLocalValue(ev.date),
      venue: ev.venue,
      capacity: ev.capacity
    });
    setError('');
    setMessage('');
  };

  const runAction = async (fn, successMsg) => {
    setError('');
    setMessage('');
    try {
      await fn();
      setMessage(successMsg);
      await loadEvents();
    } catch (err) {
      setError(err.message || 'Action failed.');
    }
  };

  return (
    <section>
      <div className="page-header">
        <div>
          <h2>{user?.role === 'SuperAdmin' ? 'All Events (Admin)' : 'My Managed Events'}</h2>
          <p className="muted">Create draft events, edit details, publish to participants, or cancel.</p>
        </div>
      </div>

      {error && <div className="alert alert-error">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      <div className="card form-card">
        <h3>{editingId ? 'Edit Event' : 'Create New Draft Event'}</h3>
        <form onSubmit={handleSubmit} className="form-grid">
          <label className="field">
            <span>Title *</span>
            <input
              type="text"
              required
              maxLength={150}
              value={form.title}
              onChange={(e) => setForm({ ...form, title: e.target.value })}
              placeholder="Annual Tech Conference"
            />
          </label>

          <label className="field">
            <span>Category</span>
            <input
              type="text"
              maxLength={100}
              value={form.category}
              onChange={(e) => setForm({ ...form, category: e.target.value })}
              placeholder="Workshop, Summit, Meetup..."
            />
          </label>

          <label className="field">
            <span>Date & Time *</span>
            <input
              type="datetime-local"
              required
              value={form.date}
              onChange={(e) => setForm({ ...form, date: e.target.value })}
            />
          </label>

          <label className="field">
            <span>Venue *</span>
            <input
              type="text"
              required
              maxLength={250}
              value={form.venue}
              onChange={(e) => setForm({ ...form, venue: e.target.value })}
              placeholder="Main Auditorium, Bengaluru"
            />
          </label>

          <label className="field">
            <span>Capacity *</span>
            <input
              type="number"
              required
              min={1}
              value={form.capacity}
              onChange={(e) => setForm({ ...form, capacity: e.target.value })}
            />
          </label>

          <label className="field field-full">
            <span>Description</span>
            <textarea
              rows={3}
              maxLength={2000}
              value={form.description}
              onChange={(e) => setForm({ ...form, description: e.target.value })}
              placeholder="Brief overview of the event..."
            />
          </label>

          <div className="field-full form-actions">
            <button type="submit" className="btn btn-primary" disabled={saving}>
              {saving ? 'Saving...' : editingId ? 'Update Event' : 'Create Draft'}
            </button>
            {editingId && (
              <button
                type="button"
                className="btn btn-secondary"
                onClick={() => {
                  setEditingId(null);
                  setForm(EMPTY_FORM);
                }}
              >
                Cancel Edit
              </button>
            )}
          </div>
        </form>
      </div>

      {loading ? (
        <p className="muted">Loading events...</p>
      ) : events.length === 0 ? (
        <div className="card">
          <p className="muted">No events created yet.</p>
        </div>
      ) : (
        <div className="table-wrap card">
          <table>
            <thead>
              <tr>
                <th>Title</th>
                <th>Date</th>
                <th>Venue</th>
                <th>Status</th>
                <th>Seats Booked</th>
                <th>Capacity</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {events.map((ev) => (
                <tr key={ev.id}>
                  <td>
                    <strong>{ev.title}</strong>
                    {ev.category && <div className="muted small-note">{ev.category}</div>}
                  </td>
                  <td>{new Date(ev.date).toLocaleString()}</td>
                  <td>{ev.venue}</td>
                  <td>
                    <span className={`badge badge-${ev.status.toLowerCase()}`}>
                      {ev.status}
                    </span>
                  </td>
                  <td>{ev.seatsBooked}</td>
                  <td>{ev.capacity}</td>
                  <td>
                    <div className="action-row">
                      <button
                        type="button"
                        className="btn btn-secondary btn-sm"
                        onClick={() => startEdit(ev)}
                      >
                        Edit
                      </button>

                      {ev.status === 'Draft' && (
                        <button
                          type="button"
                          className="btn btn-primary btn-sm"
                          onClick={() =>
                            runAction(() => api.publishEvent(ev.id), 'Event published.')
                          }
                        >
                          Publish
                        </button>
                      )}

                      {ev.status !== 'Cancelled' && (
                        <button
                          type="button"
                          className="btn btn-danger btn-sm"
                          onClick={() =>
                            runAction(() => api.cancelEvent(ev.id), 'Event cancelled.')
                          }
                        >
                          Cancel
                        </button>
                      )}

                      <button
                        type="button"
                        className="btn btn-secondary btn-sm"
                        onClick={() => onViewEventBookings(ev.id, ev.title)}
                      >
                        Bookings ({ev.seatsBooked})
                      </button>

                      {ev.seatsBooked === 0 && (
                        <button
                          type="button"
                          className="btn btn-danger btn-sm"
                          onClick={() =>
                            runAction(() => api.deleteEvent(ev.id), 'Event deleted.')
                          }
                        >
                          Delete
                        </button>
                      )}
                    </div>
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
