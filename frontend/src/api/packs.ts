// Backend sözleşmesi (Quizzard.Api/Packs/PackContracts.cs ile senkron tutulmalı).
import { request, sendJson } from './http'
import type { Question } from './questions'

export interface PackSummary {
  id: string
  title: string
  description: string | null
  questionCount: number
  createdAt: string
}

export interface PackQuestion {
  id: string
  category: string
  text: string
  choices: string[]
  correctIndex: number
}

export interface PackDetail {
  id: string
  title: string
  description: string | null
  createdAt: string
  questions: PackQuestion[]
}

export interface SaveQuestionRequest {
  category: string | null
  text: string
  choices: string[]
  correctIndex: number
}

export interface SavePackRequest {
  title: string
  description: string | null
  questions: SaveQuestionRequest[]
}

/** TanStack Query önbellek anahtarları: aynı veriyi kullanan her ekran aynı anahtarı kullanır. */
export const packKeys = {
  all: ['packs'] as const,
  detail: (id: string) => ['packs', id] as const,
  play: (id: string) => ['packs', id, 'play'] as const,
}

export function fetchPacks(): Promise<PackSummary[]> {
  return request<PackSummary[]>('/api/packs')
}

export function fetchPack(id: string): Promise<PackDetail> {
  return request<PackDetail>(`/api/packs/${id}`)
}

export function createPack(pack: SavePackRequest): Promise<PackDetail> {
  return sendJson<PackDetail>('/api/packs', 'POST', pack)
}

export function updatePack(id: string, pack: SavePackRequest): Promise<PackDetail> {
  return sendJson<PackDetail>(`/api/packs/${id}`, 'PUT', pack)
}

export function deletePack(id: string): Promise<void> {
  return request<void>(`/api/packs/${id}`, { method: 'DELETE' })
}

/** Tek kişilik tur: sorular karışık sırada, doğru cevaplar yok (cevap /api/questions/{id}/answer ile kontrol edilir). */
export interface PackPlay {
  id: string
  title: string
  questions: Question[]
}

export function fetchPackPlay(id: string): Promise<PackPlay> {
  return request<PackPlay>(`/api/packs/${id}/play`)
}
