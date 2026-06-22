import type { SearchResponse } from './types'

// Relative base — the Vite dev proxy (vite.config.ts) forwards /api to the
// .NET backend, so no absolute URL or CORS juggling is needed in development.
const API_BASE = '/api/solicitors'

// Friendly, non-technical messages shown when the API cannot be reached or
// returns an error. We deliberately keep HTTP status codes and other technical
// detail out of the UI so the message stays approachable for any user.
const LOCATIONS_ERROR =
  'We could not load the locations right now. The service may be temporarily unavailable — please try again in a moment.'
const SEARCH_ERROR =
  'We could not complete your search right now. The service may be temporarily unavailable — please try again in a moment.'

export async function getDefaultLocations(): Promise<string[]> {
  let res: Response
  try {
    res = await fetch(`${API_BASE}/locations`)
  } catch {
    // fetch throws when the server is unreachable (e.g. API not running).
    throw new Error(LOCATIONS_ERROR)
  }
  if (!res.ok) {
    throw new Error(LOCATIONS_ERROR)
  }
  return res.json()
}

export async function search(locations: string[]): Promise<SearchResponse> {
  let res: Response
  try {
    res = await fetch(`${API_BASE}/search`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ locations }),
    })
  } catch {
    // fetch throws when the server is unreachable (e.g. API not running).
    throw new Error(SEARCH_ERROR)
  }
  if (!res.ok) {
    throw new Error(SEARCH_ERROR)
  }
  return res.json()
}
