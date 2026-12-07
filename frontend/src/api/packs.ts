// Backend sözleşmesi (Quizzard.Api/Packs/PackContracts.cs ile senkron tutulmalı).
import { request } from './http'

export interface PackSummary {
  id: string
  title: string
  description: string | null
  questionCount: number
  createdAt: string
}

/** TanStack Query önbellek anahtarları: aynı veriyi kullanan her ekran aynı anahtarı kullanır. */
export const packKeys = {
  all: ['packs'] as const,
}

export function fetchPacks(): Promise<PackSummary[]> {
  return request<PackSummary[]>('/api/packs')
}
