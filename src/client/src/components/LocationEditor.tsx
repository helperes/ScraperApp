import { useState } from 'react'
import { formatLocation } from '../format'

interface LocationEditorProps {
  locations: string[]
  onChange: (locations: string[]) => void
  onSearch: () => void
  onReset: () => void
  isSearching: boolean
}

/**
 * Editable list of search locations. Users can add new locations and remove
 * existing ones; the parent owns the list and triggers the search.
 */
export function LocationEditor({
  locations,
  onChange,
  onSearch,
  onReset,
  isSearching,
}: LocationEditorProps) {
  const [draft, setDraft] = useState('')

  const add = () => {
    const value = formatLocation(draft)
    if (!value) {
      return
    }
    const exists = locations.some((l) => l.toLowerCase() === value.toLowerCase())
    if (!exists) {
      onChange([...locations, value])
    }
    setDraft('')
  }

  const remove = (location: string) => {
    onChange(locations.filter((l) => l !== location))
  }

  const handleKeyDown = (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Enter') {
      e.preventDefault()
      add()
    }
  }

  return (
    <section className="panel">
      <h2>Search locations</h2>

      <div className="chips">
        {locations.length === 0 && (
          <span className="muted">No locations — add at least one below.</span>
        )}
        {locations.map((location) => (
          <span className="chip" key={location}>
            {location}
            <button
              type="button"
              aria-label={`Remove ${location}`}
              onClick={() => remove(location)}
            >
              ×
            </button>
          </span>
        ))}
      </div>

      <div className="editor-row">
        <input
          type="text"
          placeholder="Add a location, e.g. Nottingham"
          value={draft}
          onChange={(e) => setDraft(e.target.value)}
          onKeyDown={handleKeyDown}
        />
        <button type="button" className="btn btn-secondary" onClick={add}>
          Add
        </button>
      </div>

      <div className="toolbar">
        <button
          type="button"
          className="btn btn-primary"
          onClick={onSearch}
          disabled={isSearching || locations.length === 0}
        >
          {isSearching ? 'Searching…' : 'Search'}
        </button>
        <button type="button" className="btn btn-secondary" onClick={onReset}>
          Reset to defaults
        </button>
      </div>
    </section>
  )
}
