interface SessionUser {
  id?: string
  first_name?: string
  firstName?: string
  last_name?: string
  lastName?: string
  email?: string
  role?: string
}

interface JwtPayload {
  role?: string
  "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"?: string
  nameid?: string
  sub?: string
  "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"?: string
}

const TOKEN_KEYS = ["token", "auth_token", "jwt", "access_token"]
const USER_KEYS = ["user", "auth_user", "current_user"]

function readFromStorage(keys: string[]): string | null {
  if (!import.meta.client) {
    return null
  }

  for (const key of keys) {
    const value = localStorage.getItem(key)
    if (value) {
      return value
    }
  }

  return null
}

function parseJwtPayload(token: string): JwtPayload | null {
  try {
    const parts = token.split(".")
    if (parts.length < 2) return null

    const payload = parts[1]
      .replace(/-/g, "+")
      .replace(/_/g, "/")
      .padEnd(Math.ceil(parts[1].length / 4) * 4, "=")

    return JSON.parse(atob(payload)) as JwtPayload
  } catch {
    return null
  }
}

function parseUser(rawUser: string | null): SessionUser | null {
  if (!rawUser) return null

  try {
    return JSON.parse(rawUser) as SessionUser
  } catch {
    return null
  }
}

export function useAuthSession() {
  const token = useState<string | null>("session-token", () => null)
  const currentUser = useState<SessionUser | null>("session-user", () => null)
  const initialized = useState<boolean>("session-loaded", () => false)

  const refreshSession = () => {
    if (!import.meta.client) return

    token.value = readFromStorage(TOKEN_KEYS)
    currentUser.value = parseUser(readFromStorage(USER_KEYS))
    initialized.value = true
  }

  if (import.meta.client && !initialized.value) {
    refreshSession()
  }

  const payload = computed(() => (token.value ? parseJwtPayload(token.value) : null))
  const role = computed(() =>
    currentUser.value?.role
    ?? payload.value?.role
    ?? payload.value?.["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"]
    ?? null
  )

  const userId = computed(() =>
    currentUser.value?.id
    ?? payload.value?.nameid
    ?? payload.value?.sub
    ?? payload.value?.["http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"]
    ?? null
  )

  const authHeaders = computed<Record<string, string>>(() => {
    if (!token.value) return {}
    return { Authorization: `Bearer ${token.value}` }
  })

  return {
    token,
    currentUser,
    role,
    userId,
    authHeaders,
    refreshSession
  }
}
