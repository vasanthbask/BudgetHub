export class ApiError extends Error {
  readonly status: number
  readonly code?: string
  readonly fields: Record<string, string>

  constructor(status: number, message: string, code?: string, fields: Record<string, string> = {}) {
    super(message)
    this.status = status
    this.code = code
    this.fields = fields
  }
}

interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE'
  body?: unknown
  signal?: AbortSignal
}

interface TokenResponse {
  accessToken: string
}

interface Problem {
  title?: string
  code?: string
  errors?: Record<string, string[]>
}

// Kept in memory only. It is never written to localStorage or sessionStorage.
let accessToken: string | null = null
let pendingRefresh: Promise<boolean> | null = null
let sessionEnded: () => void = () => {}

export function setAccessToken(token: string | null) {
  accessToken = token
}

export function onSessionEnded(handler: () => void) {
  sessionEnded = handler
}

/** For public endpoints, such as login and register. */
export function publicRequest<T>(path: string, options: RequestOptions = {}): Promise<T> {
  return send(path, options, null).then((response) => read<T>(response))
}

/** For signed-in endpoints. Renews an expired access token once, then retries. */
export async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  let response = await send(path, options, accessToken)

  if (response.status === 401) {
    if (!(await refreshSession())) {
      sessionEnded()
      throw new ApiError(401, 'Your session has ended. Sign in again.')
    }

    response = await send(path, options, accessToken)
  }

  return read<T>(response)
}

/** Returns true if the user is still signed in. */
export function refreshSession(): Promise<boolean> {
  // Several requests can fail at once, but only one refresh runs.
  pendingRefresh ??= withLock(refresh).finally(() => {
    pendingRefresh = null
  })
  return pendingRefresh
}

async function refresh(): Promise<boolean> {
  for (let attempt = 0; attempt < 3; attempt++) {
    // keepalive lets the new cookie arrive even if the user reloads the page.
    const response = await fetch('/api/v1/auth/refresh', { method: 'POST', keepalive: true })

    if (response.status === 409) {
      await new Promise((resolve) => setTimeout(resolve, 300))
      continue
    }

    if (response.status === 401) {
      break
    }

    accessToken = (await read<TokenResponse>(response)).accessToken
    return true
  }

  accessToken = null
  return false
}

// The lock is shared by all tabs, so two tabs never refresh at the same time.
function withLock(action: () => Promise<boolean>): Promise<boolean> {
  return navigator.locks ? navigator.locks.request('budgethub-refresh', action) : action()
}

function send(path: string, options: RequestOptions, token: string | null): Promise<Response> {
  const headers = new Headers()

  if (options.body !== undefined) {
    headers.set('Content-Type', 'application/json')
  }

  if (token) {
    headers.set('Authorization', `Bearer ${token}`)
  }

  return fetch(`/api/v1${path}`, {
    method: options.method ?? 'GET',
    headers,
    body: options.body === undefined ? undefined : JSON.stringify(options.body),
    signal: options.signal,
  })
}

async function read<T>(response: Response): Promise<T> {
  const text = await response.text()

  if (response.ok) {
    return (text ? JSON.parse(text) : undefined) as T
  }

  throw toError(response.status, text)
}

function toError(status: number, text: string): ApiError {
  if (status === 429) {
    return new ApiError(status, 'Too many attempts. Wait a minute and try again.')
  }

  let problem: Problem = {}
  try {
    problem = JSON.parse(text) as Problem
  } catch {
    // The response was not JSON, for example when the API is not running.
  }

  const fields: Record<string, string> = {}
  for (const [name, messages] of Object.entries(problem.errors ?? {})) {
    fields[name.charAt(0).toLowerCase() + name.slice(1)] = messages.join(' ')
  }

  const message =
    Object.keys(fields).length > 0
      ? 'Check the highlighted fields.'
      : status >= 500
        ? 'Something went wrong. Try again in a moment.'
        : (problem.title ?? 'The request failed.')

  return new ApiError(status, message, problem.code, fields)
}