import { useEffect, useState } from 'react'
import { getSystemInfo, type SystemInfo } from './api/system'

export default function App() {
  const [info, setInfo] = useState<SystemInfo | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()

    getSystemInfo(controller.signal)
      .then(setInfo)
      .catch((err: unknown) => {
        if (controller.signal.aborted) return
        setError(err instanceof Error ? err.message : 'Unknown error')
      })

    return () => controller.abort()
  }, [])

  return (
    <main>
      <h1>BudgetHub</h1>
      {error && <p role="alert">Cannot reach the API: {error}</p>}
      {!error && !info && <p>Connecting to the API...</p>}
      {info && (
        <p>
          {info.name}: {info.status}
        </p>
      )}
    </main>
  )
}