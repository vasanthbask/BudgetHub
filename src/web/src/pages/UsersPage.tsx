import { useCallback, useState } from 'react'
import { ApiError } from '../api/http'
import * as api from '../api/users'
import { useAuth } from '../auth/AuthContext'
import { formatDate } from '../components/format'
import { Pager } from '../components/Pager'
import { SearchForm } from '../components/SearchForm'
import { useLoad } from '../components/useLoad'

export function UsersPage() {
  const { user: me } = useAuth()
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [actionError, setActionError] = useState<string | null>(null)
  const load = useCallback((signal: AbortSignal) => api.listUsers(page, search, signal), [page, search])
  const { data, error, reload } = useLoad(load)

  async function run(question: string, action: () => Promise<void>) {
    if (!window.confirm(question)) {
      return
    }

    setActionError(null)
    try {
      await action()
    } catch (err) {
      setActionError(err instanceof ApiError ? err.message : 'Cannot reach the server. Check your connection.')
    }
    reload()
  }

  return (
    <>
      <h1>Users</h1>
      <div className="toolbar">
        <SearchForm
          label="Search users"
          value={search}
          onSearch={(value) => {
            setSearch(value)
            setPage(1)
          }}
        />
      </div>

      {(actionError ?? error) && <p role="alert" className="alert">{actionError ?? error}</p>}
      {!data && !error && <p>Loading...</p>}

      {data && (
        <>
          <div className="table-scroll" tabIndex={0} role="region" aria-label="User list">
            <table>
              <thead>
                <tr>
                  <th>Name</th>
                  <th>Email</th>
                  <th>Role</th>
                  <th>Status</th>
                  <th>Joined</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((user) => (
                  <tr key={user.id}>
                    <td>{user.displayName}</td>
                    <td>{user.email}</td>
                    <td>{user.isAdmin ? 'Admin' : 'User'}</td>
                    <td>{user.isDisabled ? 'Disabled' : user.emailConfirmed ? 'Active' : 'Email not confirmed'}</td>
                    <td>{formatDate(user.createdDate)}</td>
                    <td className="row-actions">
                      {user.id === me?.id ? (
                        'You'
                      ) : (
                        <>
                          {(user.isAdmin || user.emailConfirmed) && (
                            <button
                              type="button"
                              className="link"
                              onClick={() =>
                                void run(
                                  user.isAdmin
                                    ? `Remove the Admin role from ${user.email}?`
                                    : `Make ${user.email} an Admin? They will be able to manage all users.`,
                                  () => api.setUserAdmin(user.id, !user.isAdmin),
                                )
                              }
                            >
                              {user.isAdmin ? 'Remove admin' : 'Make admin'}
                              <span className="sr-only"> {user.email}</span>
                            </button>
                          )}
                          <button
                            type="button"
                            className={user.isDisabled ? 'link' : 'link danger'}
                            onClick={() =>
                              void run(
                                user.isDisabled
                                  ? `Enable ${user.email}?`
                                  : `Disable ${user.email}? They will be signed out and unable to sign in.`,
                                () => api.setUserDisabled(user.id, !user.isDisabled),
                              )
                            }
                          >
                            {user.isDisabled ? 'Enable' : 'Disable'}
                            <span className="sr-only"> {user.email}</span>
                          </button>
                        </>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager page={data.page} pageSize={data.pageSize} totalCount={data.totalCount} onPage={setPage} />
        </>
      )}
    </>
  )
}