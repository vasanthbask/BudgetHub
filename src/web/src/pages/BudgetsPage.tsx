import { useCallback, useEffect, useState } from 'react'
import { useSearchParams } from 'react-router'
import * as api from '../api/budgets'
import { ApiError } from '../api/http'
import { useAuth } from '../auth/AuthContext'
import { BudgetFormDialog } from '../components/BudgetFormDialog'
import { BudgetHistoryDialog } from '../components/BudgetHistoryDialog'
import { formatDate, formatMoney } from '../components/format'
import { Pager } from '../components/Pager'
import { SearchForm } from '../components/SearchForm'
import { useLoad } from '../components/useLoad'

interface Column {
  sort: api.BudgetSort
  label: string
  numeric?: boolean
}

const columns: Column[] = [
  { sort: 'BudgetName', label: 'Budget name' },
  { sort: 'OpportunityId', label: 'Opportunity ID' },
  { sort: 'Account', label: 'Account' },
  { sort: 'OrderParent', label: 'Order parent' },
  { sort: 'TotalNRR', label: 'Total NRR', numeric: true },
  { sort: 'TotalMRR', label: 'Total MRR', numeric: true },
  { sort: 'TotalCapex', label: 'Total Capex', numeric: true },
  { sort: 'CreatedDate', label: 'Created' },
  { sort: 'UpdatedDate', label: 'Updated' },
]

const pageSizes = [25, 50, 100]

type OpenDialog =
  | { type: 'create' }
  | { type: 'edit'; budget: api.Budget }
  | { type: 'history'; budget: api.Budget }

export function BudgetsPage() {
  const { user } = useAuth()
  const isAdmin = user?.roles.includes('Admin') ?? false
  const [params, setParams] = useSearchParams()
  const [dialog, setDialog] = useState<OpenDialog | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)

  // The address bar holds the view, so reload, back and shared links all work.
  const page = Math.max(1, Math.trunc(Number(params.get('page'))) || 1)
  const pageSize = pageSizes.find((size) => String(size) === params.get('size')) ?? 25
  const sort = columns.find((column) => column.sort === params.get('sort'))?.sort ?? 'CreatedDate'
  const descending = params.get('dir') !== 'asc'
  const search = (params.get('search') ?? '').slice(0, 100)
  const deleted = isAdmin && params.get('view') === 'deleted'

  const load = useCallback(
    (signal: AbortSignal) => api.listBudgets({ page, pageSize, sort, descending, search, deleted }, signal),
    [page, pageSize, sort, descending, search, deleted],
  )
  const { data, error, reload } = useLoad(load)

  const setView = useCallback(
    (changes: Record<string, string | null>, replace = false) => {
      setParams(
        (previous) => {
          const next = new URLSearchParams(previous)
          for (const [name, value] of Object.entries({ page: null, ...changes })) {
            if (value) {
              next.set(name, value)
            } else {
              next.delete(name)
            }
          }
          return next
        },
        { replace },
      )
    },
    [setParams],
  )

  // Deleting the last row of the last page would otherwise leave an empty page.
  useEffect(() => {
    if (data && data.page === page && data.items.length === 0 && data.totalCount > 0) {
      setView({ page: String(Math.ceil(data.totalCount / data.pageSize)) }, true)
    }
  }, [data, page, setView])

  function changeSort(column: Column) {
    const isCurrent = column.sort === sort
    const nextDescending = isCurrent ? !descending : Boolean(column.numeric) || column.sort.endsWith('Date')
    setView({ sort: column.sort, dir: nextDescending ? 'desc' : 'asc' })
  }

  async function run(action: () => Promise<unknown>) {
    setActionError(null)
    try {
      await action()
    } catch (err) {
      setActionError(err instanceof ApiError ? err.message : 'Cannot reach the server. Check your connection.')
    }
    reload()
  }

  function handleDelete(budget: api.Budget) {
    if (window.confirm(`Delete "${budget.budgetName}"? An admin can restore it later.`)) {
      void run(() => api.deleteBudget(budget))
    }
  }

  return (
    <>
      <div className="page-title">
        <h1>{deleted ? 'Deleted budgets' : 'Budgets'}</h1>
        {!deleted && (
          <button type="button" onClick={() => setDialog({ type: 'create' })}>
            New budget
          </button>
        )}
      </div>

      <div className="toolbar">
        <SearchForm label="Search budgets" value={search} onSearch={(value) => setView({ search: value })} />
        <label>
          Rows{' '}
          <select value={pageSize} onChange={(event) => setView({ size: event.target.value })}>
            {pageSizes.map((size) => (
              <option key={size}>{size}</option>
            ))}
          </select>
        </label>
        {isAdmin && (
          <label>
            <input
              type="checkbox"
              checked={deleted}
              onChange={(event) => setView({ view: event.target.checked ? 'deleted' : null })}
            />{' '}
            Show deleted
          </label>
        )}
      </div>

      {(actionError ?? error) && (
        <p role="alert" className="alert">
          {actionError ?? error}{' '}
          <button type="button" className="secondary" onClick={() => void run(async () => {})}>
            Reload
          </button>
        </p>
      )}

      {!data && !error && <p>Loading...</p>}

      {data && (
        <>
          <div className="table-scroll" tabIndex={0} role="region" aria-label="Budget list">
            <table>
              <thead>
                <tr>
                  {columns.map((column) => (
                    <th
                      key={column.sort}
                      className={column.numeric ? 'number' : undefined}
                      aria-sort={column.sort === sort ? (descending ? 'descending' : 'ascending') : undefined}
                    >
                      <button type="button" className="sort" onClick={() => changeSort(column)}>
                        {column.label}
                        <span aria-hidden="true">{column.sort === sort ? (descending ? ' ▼' : ' ▲') : ''}</span>
                      </button>
                    </th>
                  ))}
                  {deleted && <th>Deleted</th>}
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((budget) => (
                  <tr key={budget.budgetId}>
                    <td className="name">
                      {budget.budgetName}
                      {budget.description && <small title={budget.description}>{budget.description}</small>}
                    </td>
                    <td>{budget.opportunityId}</td>
                    <td>{budget.account}</td>
                    <td>{budget.orderParent}</td>
                    <td className="number">{formatMoney(budget.totalNRR)}</td>
                    <td className="number">{formatMoney(budget.totalMRR)}</td>
                    <td className="number">{formatMoney(budget.totalCapex)}</td>
                    <td>
                      {formatDate(budget.createdDate)}
                      <small>{budget.createdBy}</small>
                    </td>
                    <td>
                      {budget.updatedDate && formatDate(budget.updatedDate)}
                      <small>{budget.updatedBy}</small>
                    </td>
                    {deleted && (
                      <td>
                        {budget.deletedDate && formatDate(budget.deletedDate)}
                        <small>{budget.deletedBy}</small>
                      </td>
                    )}
                    <td className="row-actions">
                      {!deleted && (
                        <button type="button" className="link" onClick={() => setDialog({ type: 'edit', budget })}>
                          Edit<span className="sr-only"> {budget.budgetName}</span>
                        </button>
                      )}
                      <button type="button" className="link" onClick={() => setDialog({ type: 'history', budget })}>
                        History<span className="sr-only"> of {budget.budgetName}</span>
                      </button>
                      {deleted ? (
                        <button type="button" className="link" onClick={() => void run(() => api.restoreBudget(budget.budgetId))}>
                          Restore<span className="sr-only"> {budget.budgetName}</span>
                        </button>
                      ) : (
                        <button type="button" className="link danger" onClick={() => handleDelete(budget)}>
                          Delete<span className="sr-only"> {budget.budgetName}</span>
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          {data.totalCount === 0 && (
            <p className="page-message">
              {search
                ? `Nothing matches "${search}".`
                : deleted
                  ? 'There are no deleted budgets.'
                  : 'There are no budgets yet. Select "New budget" to add the first one.'}
            </p>
          )}

          <Pager
            page={data.page}
            pageSize={data.pageSize}
            totalCount={data.totalCount}
            onPage={(next) => setView({ page: String(next) })}
          />
        </>
      )}

      {dialog?.type === 'history' && <BudgetHistoryDialog budget={dialog.budget} onClose={() => setDialog(null)} />}
      {(dialog?.type === 'create' || dialog?.type === 'edit') && (
        <BudgetFormDialog
          budget={dialog.type === 'edit' ? dialog.budget : null}
          onClose={() => setDialog(null)}
          onSaved={() => {
            setDialog(null)
            setActionError(null)
            reload()
          }}
        />
      )}
    </>
  )
}