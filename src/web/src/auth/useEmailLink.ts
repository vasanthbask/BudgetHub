import { useEffect, useState } from 'react'

/** Reads userId and token from the link's # part, then removes them from the address bar. */
export function useEmailLink() {
  const [link] = useState(() => {
    const values = new URLSearchParams(window.location.hash.slice(1))
    const userId = values.get('userId')
    const token = values.get('token')
    return userId && token ? { userId, token } : null
  })

  useEffect(() => {
    if (window.location.hash) {
      window.history.replaceState(window.history.state, '', window.location.pathname)
    }
  }, [])

  return link
}