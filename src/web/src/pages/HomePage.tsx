import { useAuth } from '../auth/AuthContext'

// The budget grid replaces this page in Module 6.
export function HomePage() {
  const { user } = useAuth()

  return (
    <>
      <h1>Budgets</h1>
      <p>Welcome, {user?.displayName}. The budget grid goes here.</p>
    </>
  )
}