import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import * as api from '../api/auth'
import { onSessionEnded, refreshSession, setAccessToken } from '../api/http'
import { AuthContext, type AuthState } from './AuthContext'

type TabMessage = 'signed-in' | 'signed-out'

// All tabs share one refresh cookie, so they must agree on who is signed in.
// Sending and listening on the same channel keeps a tab from hearing its own messages.
const channel = new BroadcastChannel('budgethub-auth')

function tellOtherTabs(message: TabMessage) {
  channel.postMessage(message)
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<AuthState['status']>('loading')
  const [user, setUser] = useState<api.UserProfile | null>(null)

  const forgetUser = useCallback(() => {
    setAccessToken(null)
    setUser(null)
    setStatus('signedOut')
  }, [])

  const clearSession = useCallback(() => {
    forgetUser()
    tellOtherTabs('signed-out')
  }, [forgetUser])

  const reloadUser = useCallback(async () => {
    setUser(await api.getProfile())
    setStatus('signedIn')
  }, [])

  useEffect(() => {
    // The refresh cookie restores the session after a page load.
    const restore = () =>
      refreshSession()
        .then((signedIn) => (signedIn ? reloadUser() : forgetUser()))
        .catch(forgetUser)

    onSessionEnded(forgetUser)

    channel.onmessage = (event: MessageEvent<TabMessage>) => {
      if (event.data === 'signed-in') {
        void restore()
      } else {
        forgetUser()
      }
    }

    void restore()
    return () => {
      channel.onmessage = null
    }
  }, [forgetUser, reloadUser])

  const value = useMemo<AuthState>(
    () => ({
      status,
      user,
      signIn: async (email, password) => {
        await api.login(email, password)
        await reloadUser()
        tellOtherTabs('signed-in')
      },
      signOut: async () => {
        await api.logout()
        clearSession()
      },
      clearSession,
      reloadUser,
    }),
    [status, user, clearSession, reloadUser],
  )

  return <AuthContext value={value}>{children}</AuthContext>
}