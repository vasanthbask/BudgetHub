import type { PagedResult } from './budgets'
import { request } from './http'

export interface AdminUser {
  id: string
  email: string
  displayName: string
  createdDate: string
  emailConfirmed: boolean
  isDisabled: boolean
  isAdmin: boolean
}

export function listUsers(page: number, search: string, signal: AbortSignal) {
  const values = new URLSearchParams({ page: String(page) })

  if (search) {
    values.set('search', search)
  }

  return request<PagedResult<AdminUser>>(`/users?${values}`, { signal })
}

export const setUserDisabled = (id: string, isDisabled: boolean) =>
  request<void>(`/users/${id}/disabled`, { method: 'PUT', body: { isDisabled } })

export const setUserAdmin = (id: string, isAdmin: boolean) =>
  request<void>(`/users/${id}/admin`, { method: 'PUT', body: { isAdmin } })