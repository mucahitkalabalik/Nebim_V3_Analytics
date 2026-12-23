// Güvenli ASP.NET Core MVC API istemcisi (HttpOnly Cookie + CSRF Token)

let csrfToken = ''

export function setCsrfToken(token) {
  if (token) csrfToken = token
}

export async function ensureCsrfToken() {
  if (csrfToken) return csrfToken
  const res = await fetch('/api/auth/csrf', { credentials: 'include' })
  if (res.ok) {
    const data = await res.json()
    csrfToken = data.token || ''
  }
  return csrfToken
}

async function request(url, options = {}) {
  const method = (options.method || 'GET').toUpperCase()
  const headers = new Headers(options.headers || {})

  if (['POST', 'PUT', 'PATCH', 'DELETE'].includes(method)) {
    const token = await ensureCsrfToken()
    if (token) headers.set('X-CSRF-TOKEN', token)
  }

  let body = options.body
  if (body && !(body instanceof FormData) && typeof body === 'object') {
    headers.set('Content-Type', 'application/json')
    body = JSON.stringify(body)
  }

  const res = await fetch(url, {
    ...options,
    method,
    headers,
    body,
    credentials: 'include',
  })

  if (res.status === 401) {
    let msg = 'Oturumunuz sona erdi veya yetkiniz yok.'
    try {
      const err = await res.json()
      if (err?.message) msg = err.message
    } catch {
      // ignore parse errors
    }
    const error = new Error(msg)
    error.status = 401
    throw error
  }

  if (!res.ok) {
    let msg = `İstek başarısız oldu (${res.status})`
    try {
      const data = await res.json()
      if (data?.message) msg = data.message
    } catch {
      // ignore parse errors
    }
    const error = new Error(msg)
    error.status = res.status
    throw error
  }

  if (res.status === 204) return null
  return res.json()
}

export const api = {
  // Auth
  async getMe() {
    await ensureCsrfToken()
    return request('/api/auth/me')
  },
  async login(email, password, rememberMe = false) {
    await ensureCsrfToken()
    const res = await request('/api/auth/login', {
      method: 'POST',
      body: { email, password, rememberMe },
    })
    if (res?.csrfToken) setCsrfToken(res.csrfToken)
    return res.user
  },
  async logout() {
    const res = await request('/api/auth/logout', { method: 'POST' })
    csrfToken = ''
    await ensureCsrfToken()
    return res
  },
  async changePassword(currentPassword, newPassword) {
    return request('/api/auth/change-password', {
      method: 'POST',
      body: { currentPassword, newPassword },
    })
  },

  // Weekly Reports
  listReports() {
    return request('/api/reports')
  },
  getReportData(id) {
    return request(`/api/reports/${id}/data`)
  },
  compareReports(currentId, previousId) {
    return request(`/api/reports/compare?currentId=${currentId}&previousId=${previousId}`)
  },
  uploadReport(formData) {
    return request('/api/reports/upload', {
      method: 'POST',
      body: formData,
    })
  },
  deleteReport(id) {
    return request(`/api/reports/${id}`, { method: 'DELETE' })
  },

  // Admin: Users & Audit
  listUsers() {
    return request('/api/users')
  },
  createUser(payload) {
    return request('/api/users', { method: 'POST', body: payload })
  },
  updateUser(id, payload) {
    return request(`/api/users/${id}`, { method: 'PUT', body: payload })
  },
  resetUserPassword(id, newPassword) {
    return request(`/api/users/${id}/reset-password`, {
      method: 'POST',
      body: { newPassword },
    })
  },
  deleteUser(id) {
    return request(`/api/users/${id}`, { method: 'DELETE' })
  },
  getAuditLogs(take = 150) {
    return request(`/api/audit?take=${take}`)
  },
}
