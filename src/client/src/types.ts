// These interfaces mirror the backend response DTOs (ScraperApi.WebApi, built
// from ScraperApi.Domain types). Optional (?) fields correspond to nullable C#
// properties — the source listings frequently omit ratings, phones, etc.

export interface RankedSolicitor {
  rank: number
  name: string
  location: string
  rating?: number | null
  reviewCount?: number | null
  score: number
  phone?: string | null
  website?: string | null
  profileUrl?: string | null
}

export interface LocationInsight {
  location: string
  solicitorCount: number
  averageRating?: number | null
  accreditedCount: number
  accreditedPercentage: number
  topFirm?: string | null
}

export interface SolicitorReport {
  generatedAt: string
  locations: string[]
  totalSolicitors: number
  totalLocations: number
  overallAverageRating?: number | null
  locationInsights: LocationInsight[]
  nationalRanking: RankedSolicitor[]
  failedLocations: string[]
}

export interface NewSolicitorAlert {
  location: string
  name: string
  rating?: number | null
  reviewCount?: number | null
  phone?: string | null
  website?: string | null
  profileUrl?: string | null
}

export interface SearchResponse {
  report: SolicitorReport
  newSolicitors: NewSolicitorAlert[]
  lastSearchAt?: string | null
}
