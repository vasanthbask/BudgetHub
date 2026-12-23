import { createContext, useContext } from 'react'
import type { UserProfile } from '../api/auth'

export interface AuthState {
  status: 'loading' | 'signedOut' | 'signedIn'
  user: UserProfile | null
  signIn: (email: string, password: string) => Promise<void>
  signOut: () => Promise<void>
  /** Clears the local session after the server has already ended it. */
  clearSession: () => void
  reloadUser: () => Promise<void>
}

export const AuthContext = createContext<AuthState | null>(null)

export function useAuth(): AuthState {
  const auth = useContext(AuthContext)
  if (!auth) {
    throw new Error('useAuth must be used inside AuthProvider.')
  }
  return auth
}