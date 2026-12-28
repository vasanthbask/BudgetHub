import { useCallback } from 'react'
import * as api from '../api/budgets'
import { Dialog } from './Dialog'
import { formatDateTime, formatMoney } from './format'
import { useLoad } from './useLoad'

const labels: Record<string, string> = {
  budgetName: 'Budget name',
  opportunityId: 'Opportunity ID',
  account: 'Account',
  orderParent: 'Order parent',
  description: 'Description',
  totalNRR: 'Total NRR',
  totalMRR: 'Total MRR',
  totalCapex: 'Total Capex',
}

const show = (value: string | number | null) =>
  value === null ? 'empty' : typeof value === 'number' ? formatMoney(value) : value

export function BudgetHistoryDialog({ budget, onClose }: { budget: api.Budget; onClose: () => void }) {
  const load = useCallback(() => api.getBudgetHistory(budget.budgetId), [budget.budgetId])
  const { data, error } = useLoad(load)

  return (
    <Dialog title={`History of ${budget.budgetName}`} onClose={onClose}>
      {error && <p role="alert" className="alert">{error}</p>}
      {!data && !error && <p>Loading...</p>}
      <ol className="history">
        {data?.map((item) => (
          <li key={item.changedDate + item.action}>
            <strong>{item.action}</strong> by {item.changedBy ?? 'unknown'} on {formatDateTime(item.changedDate)}
            <ul>
              {Object.entries(item.changes).map(([field, change]) => (
                <li key={field}>
                  {labels[field] ?? field}:{' '}
                  {item.action === 'Created' ? show(change.new) : `${show(change.old)} → ${show(change.new)}`}
                </li>
              ))}
            </ul>
          </li>
        ))}
      </ol>
      <button type="button" className="secondary" onClick={onClose}>
        Close
      </button>
    </Dialog>
  )
}