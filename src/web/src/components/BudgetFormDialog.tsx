import { useEffect, useId, useState } from 'react'
import * as api from '../api/budgets'
import { ApiError } from '../api/http'
import { Dialog } from './Dialog'
import { Field } from './Field'
import { useSubmit } from './useSubmit'

interface BudgetFormDialogProps {
  /** Null creates a new budget. */
  budget: api.Budget | null
  onClose: () => void
  onSaved: () => void
}

export function BudgetFormDialog({ budget, onClose, onSaved }: BudgetFormDialogProps) {
  const [current, setCurrent] = useState(budget)

  // The version in the key refills the form when the latest copy is loaded.
  return (
    <Dialog title={current ? `Edit budget ${current.budgetId}` : 'New budget'} onClose={onClose}>
      <BudgetForm
        key={current?.version ?? 'new'}
        budget={current}
        onCancel={onClose}
        onSaved={onSaved}
        onReloaded={setCurrent}
      />
    </Dialog>
  )
}

interface BudgetFormProps {
  budget: api.Budget | null
  onCancel: () => void
  onSaved: () => void
  onReloaded: (budget: api.Budget) => void
}

const money = { type: 'number', min: 0, max: 999999999999.99, step: 0.01, inputMode: 'decimal' } as const

function BudgetForm({ budget, onCancel, onSaved, onReloaded }: BudgetFormProps) {
  const descriptionId = useId()
  const [conflict, setConflict] = useState(false)
  const [account, setAccount] = useState(budget?.account ?? '')

  const form = useSubmit(async (value) => {
    const text = (name: string) => value(name).trim() || null
    const amount = (name: string) => (value(name) === '' ? null : Number(value(name)))
    const input: api.BudgetInput = {
      budgetName: value('budgetName'),
      opportunityId: value('opportunityId'),
      account: value('account'),
      orderParent: text('orderParent'),
      description: text('description'),
      totalNRR: amount('totalNRR'),
      totalMRR: amount('totalMRR'),
      totalCapex: amount('totalCapex'),
    }

    try {
      await (budget ? api.updateBudget(budget.budgetId, budget.version, input) : api.createBudget(input))
    } catch (err) {
      setConflict(err instanceof ApiError && err.code === 'BudgetConflict')
      throw err
    }

    onSaved()
  })

  const reload = useSubmit(async () => {
    if (budget) {
      onReloaded(await api.getBudget(budget.budgetId))
    }
  })

  const errors = form.fields

  return (
    <>
      {form.error && <p role="alert" className="alert">{form.error}</p>}
      {conflict && (
        <form onSubmit={reload.onSubmit}>
          {reload.error && <p role="alert" className="alert">{reload.error}</p>}
          <button className="secondary" disabled={reload.busy}>
            Load the latest version and discard my changes
          </button>
        </form>
      )}

      <form onSubmit={form.onSubmit}>
        <Field label="Budget name" name="budgetName" maxLength={200} defaultValue={budget?.budgetName} error={errors.budgetName} />
        <div className="form-row">
          <Field label="Opportunity ID" name="opportunityId" maxLength={50} defaultValue={budget?.opportunityId} error={errors.opportunityId} />
          <Field label="Order parent (optional)" name="orderParent" required={false} maxLength={100} defaultValue={budget?.orderParent ?? ''} error={errors.orderParent} />
        </div>
        <Field
          label="Account"
          name="account"
          maxLength={200}
          list="account-suggestions"
          autoComplete="off"
          value={account}
          onChange={(event) => setAccount(event.target.value)}
          error={errors.account}
        />
        <AccountSuggestions term={account.trim()} />
        <div className="form-row">
          <Field label="Total NRR" name="totalNRR" {...money} defaultValue={budget?.totalNRR} error={errors.totalNRR} />
          <Field label="Total MRR" name="totalMRR" {...money} defaultValue={budget?.totalMRR} error={errors.totalMRR} />
          <Field label="Total Capex" name="totalCapex" {...money} defaultValue={budget?.totalCapex} error={errors.totalCapex} />
        </div>
        <div className="field">
          <label htmlFor={descriptionId}>Description (optional)</label>
          <textarea id={descriptionId} name="description" rows={3} maxLength={1000} defaultValue={budget?.description ?? ''} />
          {errors.description && <p className="field-error">{errors.description}</p>}
        </div>
        <div className="actions">
          <button disabled={form.busy}>{form.busy ? 'Saving...' : 'Save'}</button>
          <button type="button" className="secondary" onClick={onCancel}>
            Cancel
          </button>
        </div>
      </form>
    </>
  )
}

function AccountSuggestions({ term }: { term: string }) {
  const [accounts, setAccounts] = useState<string[]>([])

  useEffect(() => {
    if (term.length < 2) {
      return
    }

    // Waits for a pause in typing. A failed lookup only means no suggestions.
    const controller = new AbortController()
    const timer = setTimeout(() => {
      api.suggestAccounts(term, controller.signal).then(setAccounts, () => {})
    }, 300)

    return () => {
      clearTimeout(timer)
      controller.abort()
    }
  }, [term])

  return (
    <datalist id="account-suggestions">
      {accounts.map((name) => (
        <option key={name} value={name} />
      ))}
    </datalist>
  )
}