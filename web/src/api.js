const API_BASE = (import.meta.env.VITE_API_BASE_URL || '').replace(/\/$/, '');

const TOKEN_KEY = 'meridian_events_token';
const USER_KEY = 'meridian_events_user';

export function getStoredToken() {
  return localStorage.getItem(TOKEN_KEY);
}

export function getStoredUser() {
  const raw = localStorage.getItem(USER_KEY);
  if (!raw) return null;
  try {
    return JSON.parse(raw);
  } catch {
    return null;
  }
}

export function saveAuthSession(authResponse) {
  localStorage.setItem(TOKEN_KEY, authResponse.token);
  localStorage.setItem(USER_KEY, JSON.stringify(authResponse.user));
}

export function clearAuthSession() {
  localStorage.removeItem(TOKEN_KEY);
  localStorage.removeItem(USER_KEY);
}

async function request(path, options = {}) {
  const token = getStoredToken();
  const headers = {
    ...(options.body ? { 'Content-Type': 'application/json' } : {}),
    ...(token ? { Authorization: `Bearer ${token}` } : {}),
    ...(options.headers || {})
  };

  const response = await fetch(`${API_BASE}${path}`, {
    ...options,
    headers
  });

  if (response.status === 204) {
    return null;
  }

  const text = await response.text();
  let data = null;
  if (text) {
    try {
      data = JSON.parse(text);
    } catch {
      data = { error: text };
    }
  }

  if (!response.ok) {
    const message =
      data?.error ||
      data?.title ||
      (data?.errors ? Object.values(data.errors).flat().join(' ') : null) ||
      `Request failed (${response.status})`;
    const err = new Error(message);
    err.status = response.status;
    throw err;
  }

  return data;
}

export const api = {
  register: (payload) =>
    request('/api/auth/register', { method: 'POST', body: JSON.stringify(payload) }),
  login: (payload) =>
    request('/api/auth/login', { method: 'POST', body: JSON.stringify(payload) }),

  getPublishedEvents: (category) => {
    const qs = category ? `?category=${encodeURIComponent(category)}` : '';
    return request(`/api/events${qs}`);
  },
  getManagedEvents: () => request('/api/events/manage'),
  getEvent: (id) => request(`/api/events/${id}`),
  createEvent: (payload) =>
    request('/api/events', { method: 'POST', body: JSON.stringify(payload) }),
  updateEvent: (id, payload) =>
    request(`/api/events/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
  publishEvent: (id) => request(`/api/events/${id}/publish`, { method: 'POST' }),
  cancelEvent: (id) => request(`/api/events/${id}/cancel`, { method: 'POST' }),
  deleteEvent: (id) => request(`/api/events/${id}`, { method: 'DELETE' }),

  bookSeat: (eventId) =>
    request(`/api/events/${eventId}/bookings`, { method: 'POST' }),
  cancelBooking: (bookingId) =>
    request(`/api/bookings/${bookingId}`, { method: 'DELETE' }),
  getMyBookings: () => request('/api/me/bookings'),
  getEventBookings: (eventId) => request(`/api/events/${eventId}/bookings`),

  getUsers: () => request('/api/users'),
  updateUserRole: (userId, role) =>
    request(`/api/users/${userId}/role`, {
      method: 'PUT',
      body: JSON.stringify({ role })
    }),

  getReportSummary: () => request('/api/reports/summary')
};
