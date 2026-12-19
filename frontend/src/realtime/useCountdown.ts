import { useEffect, useState } from 'react'
import type { TimedQuestion } from './useRoom'

/**
 * Sorunun kalan süresi (tam saniye). Bitiş anı sunucunun saatidir; bu cihazın saati kaç dakika
 * ileri ya da geri olursa olsun `clockOffset` ile düzeltilip sunucu zamanına göre sayılır.
 */
export function useCountdown(question: TimedQuestion, running = true): number {
  const [now, setNow] = useState(() => Date.now())

  // Saat de React dışındaki bir sistem: her çeyrek saniyede okunur.
  useEffect(() => {
    if (!running) return
    const id = setInterval(() => setNow(Date.now()), 250)
    return () => clearInterval(id)
  }, [running])

  const endsAt = Date.parse(question.endsAt)
  const duration = Math.ceil((endsAt - Date.parse(question.startedAt)) / 1000)
  const remaining = Math.ceil((endsAt - (now + question.clockOffset)) / 1000)
  // Yeni soru geldiğinde "now" bir tık eski olabilir; süre hiçbir zaman toplamdan büyük görünmesin.
  return Math.max(0, Math.min(duration, remaining))
}
