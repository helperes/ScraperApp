/**
 * Phone-number formatting helpers.
 *
 * The source listings format phone numbers inconsistently (e.g. "0203 582
 * 7855" vs "020 8940 8115" vs "01255 818900"). These helpers normalise a raw
 * string into a consistent UK display format, and into a clean `tel:` value.
 */

/** Reduce a raw phone string to dialling digits, normalised to the UK
 *  national trunk form. Handles "+44 (0)161…", "+ 44 (0)20…", "+44 161…",
 *  "0044 161…" and the bare "(0)161…" trunk notation, collapsing each to a
 *  single leading "0". */
export function phoneDigits(raw: string): string {
  // Collapse an international prefix (+44 / 0044), optionally followed by the
  // "(0)" trunk marker, down to a single national "0". This must run BEFORE we
  // strip punctuation, otherwise "(0)" would leave a stray zero and produce a
  // doubled "00". The \s* after "+" tolerates a spaced "+ 44".
  const national = raw
    .trim()
    .replace(/^(\+\s*44|0044)\s*\(?\s*0?\s*\)?\s*/, '0')
  return national.replace(/\D/g, '')
}

/**
 * Format a UK phone number into a consistent, conventional grouping chosen by
 * its prefix. Falls back to the original (trimmed) string for anything that is
 * not a recognisable 10/11-digit UK number.
 */
export function formatUkPhone(raw: string): string {
  if (!raw) {
    return raw
  }
  const digits = phoneDigits(raw)

  // 2-digit area codes (020, 023, 024, 028, 029) → 0XX XXXX XXXX
  if (/^02\d/.test(digits) && digits.length === 11) {
    return `${digits.slice(0, 3)} ${digits.slice(3, 7)} ${digits.slice(7)}`
  }

  // Mobiles → 07XXX XXXXXX
  if (/^07/.test(digits) && digits.length === 11) {
    return `${digits.slice(0, 5)} ${digits.slice(5)}`
  }

  // 4-digit area codes (011X, 01X1) & non-geographic (03, 08, 09)
  //   → 0XXX XXX XXXX
  if (/^(011\d|01\d1|03|08|09)/.test(digits) && digits.length === 11) {
    return `${digits.slice(0, 4)} ${digits.slice(4, 7)} ${digits.slice(7)}`
  }

  // 10-digit 0800 freephone → 0800 XXXXXX
  if (/^0800/.test(digits) && digits.length === 10) {
    return `${digits.slice(0, 4)} ${digits.slice(4)}`
  }

  // Remaining 01 landlines (5-digit area code is the common case)
  //   → 01XXX XXXXXX
  if (/^01/.test(digits) && digits.length === 11) {
    return `${digits.slice(0, 5)} ${digits.slice(5)}`
  }

  // Unrecognised shape — return the original, just trimmed.
  return raw.trim()
}

/**
 * Format an ISO timestamp (e.g. the previous search time) into a friendly,
 * locale-aware date and time such as "12 Jun 2025, 14:32". Returns an empty
 * string for missing/invalid input so callers can omit the clause entirely.
 */
export function formatDateTime(iso?: string | null): string {
  if (!iso) {
    return ''
  }
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) {
    return ''
  }
  return date.toLocaleString(undefined, {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  })
}

/**
 * Normalise a user-entered location to a consistent display form: the first
 * letter of each word upper-cased and the rest lower-cased (e.g. "lOndON" ->
 * "London", "milton  keynes" -> "Milton Keynes"). Surrounding and repeated
 * whitespace is collapsed so stray spaces do not survive.
 */
export function formatLocation(raw: string): string {
  return raw
    .trim()
    .replace(/\s+/g, ' ')
    .split(' ')
    .filter(Boolean)
    .map((word) => word.charAt(0).toUpperCase() + word.slice(1).toLowerCase())
    .join(' ')
}
