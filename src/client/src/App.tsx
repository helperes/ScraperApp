import { useEffect, useState } from 'react'
import { getDefaultLocations, search } from './api'
import { LocationEditor } from './components/LocationEditor'
import { ReportView } from './components/ReportView'
import type { SearchResponse } from './types'

export default function App() {
  const [defaults, setDefaults] = useState<string[]>([])
  const [locations, setLocations] = useState<string[]>([])
  const [data, setData] = useState<SearchResponse | null>(null)
  const [isSearching, setIsSearching] = useState(false)
  const [error, setError] = useState<string | null>(null)

  // Load the CEO's default locations from the API on first render.
  useEffect(() => {
    getDefaultLocations()
      .then((locs) => {
        setDefaults(locs)
        setLocations(locs)
      })
      .catch((e: unknown) =>
        setError(e instanceof Error ? e.message : 'Failed to load defaults'),
      )
  }, [])

  const runSearch = async () => {
    setIsSearching(true)
    setError(null)
    try {
      const response = await search(locations)
      setData(response)
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Search failed')
    } finally {
      setIsSearching(false)
    }
  }

  const reset = () => setLocations(defaults)

  return (
    <div className="app">
      <header className="app-header">
        <h1>InfoTrack — Solicitor Finder</h1>
        <p>
          Find conveyancing solicitors by location and turn the listings into a
          sales-ready insight report.
        </p>
      </header>

      {error && <div className="banner-error">{error}</div>}

      <LocationEditor
        locations={locations}
        onChange={setLocations}
        onSearch={runSearch}
        onReset={reset}
        isSearching={isSearching}
      />

      {isSearching && (
        <div className="panel loading">
          <span className="spinner" aria-hidden="true" />
          <span>
            Scraping {locations.length} location(s)… this can take a few
            seconds.
          </span>
        </div>
      )}

      {data && !isSearching && <ReportView data={data} />}

      {!data && !isSearching && (
        <div className="panel muted">
          Adjust the locations above and run a search to generate the report.
        </div>
      )}
    </div>
  )
}
