import { useState } from 'react'
import type { RankedSolicitor, SearchResponse } from '../types'
import { Stars } from './Stars'
import { formatDateTime, formatUkPhone, phoneDigits } from '../format'

interface ReportViewProps {
  data: SearchResponse
}

/**
 * Renders a firm name as a link, preferring the firm's own website and falling
 * back to its profile page. When neither is available the plain name is shown.
 */
function FirmLink({
  name,
  website,
  profileUrl,
}: {
  name: string
  website?: string | null
  profileUrl?: string | null
}) {
  const href = website ?? profileUrl
  return href ? (
    <a href={href} target="_blank" rel="noreferrer">
      {name}
    </a>
  ) : (
    <>{name}</>
  )
}

/**
 * Renders the source listing (the firm's profile page on the scraped site) as
 * a compact link. Shows a muted dash when no profile URL is available.
 */
function SourceLink({ profileUrl }: { profileUrl?: string | null }) {
  return profileUrl ? (
    <a href={profileUrl} target="_blank" rel="noreferrer">
      Profile ↗
    </a>
  ) : (
    <span className="muted">—</span>
  )
}

/**
 * Renders the standard report layout: headline KPIs, a new-solicitor alert,
 * a per-location market breakdown, and the national leaderboard.
 */
export function ReportView({ data }: ReportViewProps) {
  const { report, newSolicitors, lastSearchAt } = data

  // The leaderboard is capped by default to keep the page scannable; the user
  // can expand it to reveal every ranked firm.
  const LEADERBOARD_CAP = 25
  const [showAllRanked, setShowAllRanked] = useState(false)
  // The leaderboard location filter is multi-select: an empty set means
  // "all locations", otherwise only the chosen locations are shown.
  const [selectedLocations, setSelectedLocations] = useState<Set<string>>(
    new Set(),
  )

  // Distinct locations present in the ranking, for the filter chips.
  const rankingLocations = [
    ...new Set(report.nationalRanking.map((f) => f.location)),
  ].sort((a, b) => a.localeCompare(b))

  // The "Market by location" table lists each location's top firm by name only.
  // Pair it with that firm's full record from the national ranking — which is
  // rank-ordered, so the first firm seen per location is that location's top
  // firm — so the name can link out to its website.
  const topFirmByLocation = new Map<string, RankedSolicitor>()
  for (const firm of report.nationalRanking) {
    if (!topFirmByLocation.has(firm.location)) {
      topFirmByLocation.set(firm.location, firm)
    }
  }

  // Toggle a location in/out of the multi-select filter. Clearing every chip
  // falls back to showing all locations.
  const toggleLocation = (loc: string) => {
    setSelectedLocations((prev) => {
      const next = new Set(prev)
      if (next.has(loc)) {
        next.delete(loc)
      } else {
        next.add(loc)
      }
      return next
    })
    setShowAllRanked(false)
  }

  // Apply the location filter before the cap so "top N" reflects the selection.
  // An empty selection means no filter (all locations).
  const filteredRanking =
    selectedLocations.size === 0
      ? report.nationalRanking
      : report.nationalRanking.filter((f) => selectedLocations.has(f.location))

  const totalRanked = filteredRanking.length
  const isCapped = totalRanked > LEADERBOARD_CAP
  const visibleRanking = showAllRanked
    ? filteredRanking
    : filteredRanking.slice(0, LEADERBOARD_CAP)

  // The new-solicitor alert is likewise capped so a large first run does not
  // flood the page; the user can expand it to see every new firm.
  const NEW_SOLICITORS_CAP = 10
  const [showAllNew, setShowAllNew] = useState(false)
  const totalNew = newSolicitors.length
  const isNewCapped = totalNew > NEW_SOLICITORS_CAP
  const visibleNew = showAllNew
    ? newSolicitors
    : newSolicitors.slice(0, NEW_SOLICITORS_CAP)

  // The backend lists each failure as "{location}: {technical error}". We keep
  // only the location name so the UI can show friendly guidance instead of raw
  // HTTP status codes that mean nothing to a non-technical user.
  const failedLocationNames = report.failedLocations.map(
    (entry) => entry.split(':')[0].trim(),
  )

  return (
    <>
      {newSolicitors.length > 0 && (
        <section className="alert">
          <h2>
            🆕 {totalNew} new solicitor(s){' '}
            {lastSearchAt
              ? `since the last search on ${formatDateTime(lastSearchAt)}`
              : 'since the last run'}
          </h2>
          <table>
            <thead>
              <tr>
                <th>Firm</th>
                <th>Location</th>
                <th>Rating</th>
                <th>Reviews</th>
                <th>Contact</th>
                <th>Source</th>
              </tr>
            </thead>
            <tbody>
              {visibleNew.map((n) => (
                <tr key={`${n.location}-${n.name}`}>
                  <td>
                    <FirmLink
                      name={n.name}
                      website={n.website}
                      profileUrl={n.profileUrl}
                    />
                  </td>
                  <td>{n.location}</td>
                  <td>
                    <Stars rating={n.rating} />
                  </td>
                  <td>{n.reviewCount ?? '—'}</td>
                  <td>
                    {n.phone ? (
                      <a href={`tel:${phoneDigits(n.phone)}`}>
                        {formatUkPhone(n.phone)}
                      </a>
                    ) : (
                      <span className="muted">—</span>
                    )}
                  </td>
                  <td>
                    <SourceLink profileUrl={n.profileUrl} />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          {isNewCapped && (
            <div className="toolbar">
              <button
                type="button"
                className="btn btn-secondary"
                onClick={() => setShowAllNew((v) => !v)}
                aria-expanded={showAllNew}
              >
                {showAllNew ? 'Show less' : `Show all ${totalNew}`}
              </button>
              <span className="muted">
                Showing {visibleNew.length} of {totalNew}
              </span>
            </div>
          )}
        </section>
      )}

      <section className="panel">
        <h2>Overview</h2>
        <div className="stats">
          <div className="stat">
            <div className="value">{report.totalSolicitors}</div>
            <div className="label">Solicitors found</div>
          </div>
          <div className="stat">
            <div className="value">{report.totalLocations}</div>
            <div className="label">Locations searched</div>
          </div>
          <div className="stat">
            <div className="value">{report.overallAverageRating ?? '—'}</div>
            <div className="label">Avg rating</div>
          </div>
          <div className="stat">
            <div className="value">
              {report.nationalRanking[0]?.name ?? '—'}
            </div>
            <div className="label">Top firm nationally</div>
          </div>
        </div>
        <p className="muted" style={{ marginBottom: 0, marginTop: 14 }}>
          Generated {new Date(report.generatedAt).toLocaleString()}
        </p>
      </section>

      {report.failedLocations.length > 0 && (
        <div className="banner-error">
          We couldn&rsquo;t find results for location(s):{' '}
          {failedLocationNames.join(', ')}. Please check the spelling, or try a
          nearby town or city.
        </div>
      )}

      <section className="panel">
        <h2>Market by location</h2>
        <table>
          <thead>
            <tr>
              <th>Location</th>
              <th>Firms</th>
              <th>Avg rating</th>
              <th>Accredited</th>
              <th>Top firm</th>
            </tr>
          </thead>
          <tbody>
            {report.locationInsights.map((loc) => {
              const top = topFirmByLocation.get(loc.location)
              return (
                <tr key={loc.location}>
                  <td>{loc.location}</td>
                  <td>{loc.solicitorCount}</td>
                  <td>
                    <Stars rating={loc.averageRating} />{' '}
                    <span className="muted">{loc.averageRating ?? ''}</span>
                  </td>
                  <td>
                    <span className="badge">{loc.accreditedPercentage}%</span>{' '}
                    <span className="muted">
                      ({loc.accreditedCount}/{loc.solicitorCount})
                    </span>
                  </td>
                  <td>
                    {loc.topFirm ? (
                      <FirmLink
                        name={loc.topFirm}
                        website={top?.website}
                        profileUrl={top?.profileUrl}
                      />
                    ) : (
                      '—'
                    )}
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
      </section>

      <section className="panel">
        <h2>National leaderboard</h2>
        <p className="muted" style={{ marginTop: 0 }}>
          Ranked by a confidence-weighted score that blends rating with review
          volume, so well-reviewed firms rise above those with only a handful of
          ratings.
        </p>
        {rankingLocations.length > 1 && (
          <div className="filter-bar">
            <span className="filter-label" id="leaderboard-location-label">
              Filter by location
            </span>
            <div
              className="filter-chips"
              role="group"
              aria-labelledby="leaderboard-location-label"
            >
              <button
                type="button"
                className={`filter-chip${
                  selectedLocations.size === 0 ? ' is-active' : ''
                }`}
                aria-pressed={selectedLocations.size === 0}
                onClick={() => {
                  setSelectedLocations(new Set())
                  setShowAllRanked(false)
                }}
              >
                All locations
              </button>
              {rankingLocations.map((loc) => (
                <button
                  key={loc}
                  type="button"
                  className={`filter-chip${
                    selectedLocations.has(loc) ? ' is-active' : ''
                  }`}
                  aria-pressed={selectedLocations.has(loc)}
                  onClick={() => toggleLocation(loc)}
                >
                  {loc}
                </button>
              ))}
            </div>
            <p className="filter-count muted">
              {totalRanked} firm{totalRanked === 1 ? '' : 's'}
              {selectedLocations.size > 0
                ? ` in ${[...selectedLocations]
                    .sort((a, b) => a.localeCompare(b))
                    .join(', ')}`
                : ''}
            </p>
          </div>
        )}
        <table>
          <thead>
            <tr>
              <th>#</th>
              <th>Firm</th>
              <th>Location</th>
              <th>Score</th>
              <th>Rating</th>
              <th>Reviews</th>
              <th>Contact</th>
              <th>Source</th>
            </tr>
          </thead>
          <tbody>
            {visibleRanking.map((firm) => (
              <tr key={`${firm.rank}-${firm.name}-${firm.location}`}>
                <td className="rank">{firm.rank}</td>
                <td>
                  <FirmLink
                    name={firm.name}
                    website={firm.website}
                    profileUrl={firm.profileUrl}
                  />
                </td>
                <td>{firm.location}</td>
                <td>{firm.score.toFixed(2)}</td>
                <td>
                  <Stars rating={firm.rating} />
                </td>
                <td>{firm.reviewCount ?? '—'}</td>
                <td>
                  {firm.phone ? (
                    <a href={`tel:${phoneDigits(firm.phone)}`}>
                      {formatUkPhone(firm.phone)}
                    </a>
                  ) : (
                    <span className="muted">—</span>
                  )}
                </td>
                <td>
                  <SourceLink profileUrl={firm.profileUrl} />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        {isCapped && (
          <div className="toolbar">
            <button
              type="button"
              className="btn btn-secondary"
              onClick={() => setShowAllRanked((v) => !v)}
              aria-expanded={showAllRanked}
            >
              {showAllRanked
                ? 'Show top 25'
                : `Show all ${totalRanked} firms`}
            </button>
            <span className="muted">
              Showing {visibleRanking.length} of {totalRanked}
            </span>
          </div>
        )}
      </section>
    </>
  )
}
