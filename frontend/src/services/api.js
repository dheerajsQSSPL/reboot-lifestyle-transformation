const apiBaseUrl = import.meta.env.DEV
  ? import.meta.env.VITE_API_BASE_URL?.replace(/\/$/, '') ?? ''
  : ''

async function request(path, options = {}, { notFoundAsNull = false } = {}) {
  if (import.meta.env.DEV && !apiBaseUrl) throw new Error('Set VITE_API_BASE_URL in the frontend environment.')

  const response = await fetch(`${apiBaseUrl}${path}`, {
    ...options,
    credentials: 'include',
    headers: { 'Content-Type': 'application/json', ...options.headers },
  })

  if (response.status === 404 && notFoundAsNull) return null
  if (!response.ok) {
    if (response.status === 401) throw new Error('Your session has expired. Please sign in again.')
    const problem = await response.json().catch(() => null)
    const validationMessage = problem?.errors && Object.values(problem.errors).flat()[0]
    throw new Error(validationMessage || problem?.error || 'Something went wrong. Please try again.')
  }

  if (response.status === 204) return null
  return response.json()
}

export const authApi = {
  currentUser: () => request('/api/auth/me'),
  register: (details) => request('/api/auth/register', { method: 'POST', body: JSON.stringify(details) }),
  login: (details) => request('/api/auth/login', { method: 'POST', body: JSON.stringify(details) }),
  logout: () => request('/api/auth/logout', { method: 'POST' }),
}

export const assessmentApi = {
  getMine: () => request('/api/assessments/me', {}, { notFoundAsNull: true }),
  create: (answers) => request('/api/assessments', { method: 'POST', body: JSON.stringify(answers) }),
  update: (answers) => request('/api/assessments/me', { method: 'PUT', body: JSON.stringify(answers) }),
}

export const challengeApi = {
  getCurrent: () => request('/api/challenges/current', {}, { notFoundAsNull: true }),
  getToday: () => request('/api/challenges/current/today', {}, { notFoundAsNull: true }),
  getHistory: () => request('/api/challenges/history'),
  start: () => request('/api/challenges/start', { method: 'POST' }),
  setTaskCompletion: (taskId, isCompleted) => request(`/api/challenges/tasks/${taskId}/completion`, { method: 'PATCH', body: JSON.stringify({ isCompleted }) }),
}

export const trackingApi = {
  getToday: () => request('/api/tracking/today'),
  getDate: (date) => request(`/api/tracking/${encodeURIComponent(date)}`, {}, { notFoundAsNull: true }),
  getHistory: (page = 1, pageSize = 20) => request(`/api/tracking/history?page=${page}&pageSize=${pageSize}`),
  getHabits: () => request('/api/tracking/habits'),
  patchToday: (changes) => request('/api/tracking/today', { method: 'PATCH', body: JSON.stringify(changes) }),
  addActivity: (date, entry) => request(`/api/tracking/${encodeURIComponent(date)}/activities`, { method: 'POST', body: JSON.stringify(entry) }),
  removeActivity: (date, activityId) => request(`/api/tracking/${encodeURIComponent(date)}/activities/${activityId}`, { method: 'DELETE' }),
  setHabit: (date, code, isCompleted) => request(`/api/tracking/${encodeURIComponent(date)}/habits/${encodeURIComponent(code)}`, { method: 'PUT', body: JSON.stringify({ isCompleted }) }),
}

export const analyticsApi = {
  getDashboard: () => request('/api/dashboard/summary'),
  getOverview: (period = '7d') => request(`/api/analytics/overview?period=${encodeURIComponent(period)}`),
}

export const coachApi = {
  getStatus: () => request('/api/coach/status'),
  getConsent: () => request('/api/coach/consent'),
  setConsent: (isGranted) => request('/api/coach/consent', { method: 'PUT', body: JSON.stringify({ isGranted }) }),
  chat: (message) => request('/api/coach/chat', { method: 'POST', body: JSON.stringify({ message }) }),
  getDailySuggestions: () => request('/api/coach/daily-suggestions'),
  getProgressSummary: (period) => request('/api/coach/progress-summary', { method: 'POST', body: JSON.stringify({ period }) }),
}
