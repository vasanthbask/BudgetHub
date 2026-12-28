import { request } from './http'

export type BudgetSort =
  | 'CreatedDate'
  | 'UpdatedDate'
  | 'Account'
  | 'OpportunityId'
  | 'OrderParent'
  | 'TotalNRR'
  | 'TotalMRR'
  | 'TotalCapex'
  | 'BudgetName'

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}

export interface BudgetInput {
  budgetName: string
  opportunityId: string
  account: string
  orderParent: string | null
  description: string | null
  totalNRR: number | null
  totalMRR: number | null
  totalCapex: number | null
}

export interface Budget extends BudgetInput {
  budgetId: number
  totalNRR: number
  totalMRR: number
  totalCapex: number
  createdDate: string
  createdBy: string | null
  updatedDate: string | null
  updatedBy: string | null
  isDeleted: boolean
  deletedDate: string | null
  deletedBy: string | null
  version: string
}

export interface BudgetHistoryItem {
  action: 'Created' | 'Updated' | 'Deleted' | 'Restored'
  changedDate: string
  changedBy: string | null
  changes: Record<string, { old: string | number | null; new: string | number | null }>
}

export interface BudgetListQuery {
  page: number
  pageSize: number
  sort: BudgetSort
  descending: boolean
  search: string
  deleted: boolean
}

export function listBudgets(query: BudgetListQuery, signal: AbortSignal) {
  const values = new URLSearchParams({
    page: String(query.page),
    pageSize: String(query.pageSize),
    sort: query.sort,
    descending: String(query.descending),
    deleted: String(query.deleted),
  })

  if (query.search) {
    values.set('search', query.search)
  }

  return request<PagedResult<Budget>>(`/budgets?${values}`, { signal })
}

export const getBudget = (id: number) => request<Budget>(`/budgets/${id}`)

export const getBudgetHistory = (id: number) => request<BudgetHistoryItem[]>(`/budgets/${id}/history`)

export const suggestAccounts = (term: string, signal: AbortSignal) =>
  request<string[]>(`/budgets/accounts?${new URLSearchParams({ term })}`, { signal })

export const createBudget = (input: BudgetInput) => request<Budget>('/budgets', { method: 'POST', body: input })

export const updateBudget = (id: number, version: string, input: BudgetInput) =>
  request<Budget>(`/budgets/${id}`, { method: 'PUT', body: { ...input, version } })

export const deleteBudget = (budget: Budget) =>
  request<void>(`/budgets/${budget.budgetId}?version=${budget.version}`, { method: 'DELETE' })

export const restoreBudget = (id: number) => request<Budget>(`/budgets/${id}/restore`, { method: 'POST' })