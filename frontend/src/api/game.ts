// Oyun olaylarının tipleri — backend: Game/GameContracts.cs ile elle senkron.
// Tarihler SignalR JSON'unda ISO metni olarak gelir.

/** Yeni soru (doğru cevap olmadan). */
export interface QuestionView {
  index: number
  total: number
  category: string
  text: string
  choices: string[]
  startedAt: string
  endsAt: string
  /** Olay gönderilirken sunucunun saati; geri sayım istemcinin saatine değil buna göre yapılır. */
  serverTime: string
}

/** Biri cevapladı: kim ve toplam kaç kişi (ne dediği değil). */
export interface AnswerProgress {
  questionIndex: number
  playerId: string
  answered: number
  players: number
}

export interface PlayerResult {
  playerId: string
  /** Cevap vermediyse null. */
  choice: number | null
  correct: boolean
  points: number
  score: number
}

/** Soru kapandı: doğru şık, şık başına kaç kişi, herkesin sonucu. */
export interface RevealView {
  index: number
  correctIndex: number
  distribution: number[]
  results: PlayerResult[]
}

export interface Standing {
  playerId: string
  nickname: string
  score: number
  rank: number
  /** Bu sorudan önceki derece; büyükse oyuncu yükselmiştir. */
  previousRank: number
}

/** Yükselen oyuncunun bu soruda kaç sıra çıktığı; yükselmediyse 0. */
export function climb(standing: Standing): number {
  return Math.max(0, standing.previousRank - standing.rank)
}

/** Ara skor; son sorudan sonra isFinal ile podyum. */
export interface ScoreboardView {
  afterQuestion: number
  total: number
  isFinal: boolean
  standings: Standing[]
}
