import { publicRequest, request, setAccessToken } from './http'

export interface UserProfile {
  id: string
  email: string
  displayName: string
  roles: string[]
}

export interface UserSession {
  id: string
  lastUsedDate: string
  expiresDate: string
  ipAddress: string | null
  isCurrent: boolean
}

const post = (body: unknown) => ({ method: 'POST', body }) as const

export async function login(email: string, password: string): Promise<void> {
  const result = await publicRequest<{ accessToken: string }>('/auth/login', post({ email, password }))
  setAccessToken(result.accessToken)
}

export async function logout(): Promise<void> {
  await publicRequest<void>('/auth/logout', { method: 'POST' })
  setAccessToken(null)
}

export const register = (email: string, password: string, displayName: string) =>
  publicRequest<{ message: string }>('/auth/register', post({ email, password, displayName }))

export const confirmEmail = (userId: string, token: string) =>
  publicRequest<void>('/auth/confirm-email', post({ userId, token }))

export const forgotPassword = (email: string) =>
  publicRequest<{ message: string }>('/auth/forgot-password', post({ email }))

export const resetPassword = (userId: string, token: string, newPassword: string) =>
  publicRequest<void>('/auth/reset-password', post({ userId, token, newPassword }))

export const getProfile = () => request<UserProfile>('/profile')

export const updateProfile = (displayName: string) =>
  request<void>('/profile', { method: 'PUT', body: { displayName } })

export const changePassword = (currentPassword: string, newPassword: string) =>
  request<void>('/profile/change-password', post({ currentPassword, newPassword }))

export const getSessions = () => request<UserSession[]>('/profile/sessions')

export const endSession = (id: string) => request<void>(`/profile/sessions/${id}`, { method: 'DELETE' })

export const deleteAccount = (password: string) =>
  request<void>('/profile/delete-account', post({ password }))