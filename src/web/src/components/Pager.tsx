interface PagerProps {
  page: number
  pageSize: number
  totalCount: number
  onPage: (page: number) => void
}

export function Pager({ page, pageSize, totalCount, onPage }: PagerProps) {
  const lastPage = Math.max(1, Math.ceil(totalCount / pageSize))
  const first = totalCount === 0 ? 0 : (page - 1) * pageSize + 1
  const last = Math.min(page * pageSize, totalCount)

  return (
    <div className="pager">
      <span role="status">
        {first}-{last} of {totalCount}
      </span>
      <button type="button" className="secondary" disabled={page <= 1} onClick={() => onPage(page - 1)}>
        Previous
      </button>
      <button type="button" className="secondary" disabled={page >= lastPage} onClick={() => onPage(page + 1)}>
        Next
      </button>
    </div>
  )
}