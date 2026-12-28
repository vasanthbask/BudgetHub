import { useCallback, useEffect, useState } from 'react'
import { ApiError } from '../api/http'

/** Loads data and reloads it when `load` changes. Wrap `load` in useCallback. */
export function useLoad<T>(load: (signal: AbortSignal) => Promise<T>) {
  const [data, setData] = useState<T | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    const controller = new AbortController()

    load(controller.signal).then(
      (result) => {
        if (!controller.signal.aborted) {
          setData(result)
          setError(null)
        }
      },
      (err: unknown) => {
        if (!controller.signal.aborted) {
          setError(err instanceof ApiError ? err.message : 'Cannot reach the server. Check your connection.')
        }
      },
    )

    return () => controller.abort()
  }, [load, attempt])

  const reload = useCallback(() => setAttempt((value) => value + 1), [])

  return { data, error, reload }
}