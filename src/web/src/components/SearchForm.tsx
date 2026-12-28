import type { FormEvent } from 'react'

interface SearchFormProps {
  label: string
  value: string
  onSearch: (value: string) => void
}

export function SearchForm({ label, value, onSearch }: SearchFormProps) {
  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    onSearch(String(new FormData(event.currentTarget).get('search') ?? '').trim())
  }

  // The key resets the box when the search is cleared or changed elsewhere.
  return (
    <form role="search" className="search" key={value} onSubmit={handleSubmit}>
      <input type="search" name="search" aria-label={label} placeholder={label} defaultValue={value} maxLength={100} />
      <button className="secondary">Search</button>
      {value && (
        <button type="button" className="secondary" onClick={() => onSearch('')}>
          Clear
        </button>
      )}
    </form>
  )
}