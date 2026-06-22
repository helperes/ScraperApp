interface StarsProps {
  rating?: number | null
}

/**
 * Renders a 0-5 star rating using filled/half/empty glyphs. Returns a muted
 * dash when the firm has no rating (a common case in the source data).
 */
export function Stars({ rating }: StarsProps) {
  if (rating == null) {
    return <span className="muted">—</span>
  }

  const full = Math.floor(rating)
  const half = rating - full >= 0.5
  const empty = 5 - full - (half ? 1 : 0)

  return (
    <span className="stars" title={`${rating} / 5`}>
      {'★'.repeat(full)}
      {half ? '⯨' : ''}
      {'☆'.repeat(empty)}
    </span>
  )
}
