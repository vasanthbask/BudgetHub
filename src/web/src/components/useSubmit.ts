import { useState, type FormEvent } from 'react'
import { ApiError } from '../api/http'

/** Runs a form action and tracks its busy state and errors. */
export function useSubmit(action: (value: (name: string) => string, form: HTMLFormElement) => Promise<void>) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [fields, setFields] = useState<Record<string, string>>({})

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = event.currentTarget
    const data = new FormData(form)

    setBusy(true)
    setError(null)
    setFields({})

    try {
      await action((name) => String(data.get(name) ?? ''), form)
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Cannot reach the server. Check your connection.')
      setFields(err instanceof ApiError ? err.fields : {})
    } finally {
      setBusy(false)
    }
  }

  return { onSubmit, busy, error, fields }
}