/**
 * Oyun sesleri: dosya indirmeden, Web Audio API ile o an sentezlenir.
 * Karagöz perdesinin sesleri gibi: zil (doğru), tahta "tok" (yanlış), deri dokunuşu (seçim).
 */

export type SoundName = 'secim' | 'dogru' | 'yanlis' | 'tur-sonu'

interface Tone {
  /** Başlangıç frekansı (Hz). */
  freq: number
  /** Bitiş frekansı; verilirse ses bu frekansa kayar. */
  to?: number
  /** Başlangıç, saniye (çalma anına göre). */
  at: number
  /** Süre, saniye. */
  dur: number
  type: OscillatorType
  gain: number
}

// Notalar: zil seslerinde Hicaz'ı andıran aralıklar (re, mi bemol, fa diyez, la).
const recipes: Record<SoundName, Tone[]> = {
  secim: [{ freq: 220, to: 160, at: 0, dur: 0.07, type: 'triangle', gain: 0.25 }],
  dogru: [
    { freq: 587.3, at: 0, dur: 0.35, type: 'sine', gain: 0.22 },
    { freq: 739.99, at: 0.09, dur: 0.45, type: 'sine', gain: 0.2 },
    { freq: 1174.7, at: 0.09, dur: 0.3, type: 'triangle', gain: 0.06 },
  ],
  yanlis: [
    { freq: 196, to: 98, at: 0, dur: 0.32, type: 'square', gain: 0.08 },
    { freq: 140, to: 70, at: 0.02, dur: 0.3, type: 'triangle', gain: 0.25 },
  ],
  'tur-sonu': [
    { freq: 293.66, at: 0, dur: 0.25, type: 'triangle', gain: 0.18 },
    { freq: 311.13, at: 0.14, dur: 0.25, type: 'triangle', gain: 0.18 },
    { freq: 369.99, at: 0.28, dur: 0.25, type: 'triangle', gain: 0.18 },
    { freq: 440, at: 0.42, dur: 0.7, type: 'sine', gain: 0.22 },
  ],
}

let context: AudioContext | null = null

function getContext(): AudioContext | null {
  if (context) return context
  // jsdom ve eski tarayıcılarda Web Audio yok: ses sessizce atlanır.
  if (typeof window === 'undefined' || typeof window.AudioContext === 'undefined') return null
  context = new window.AudioContext()
  return context
}

/** Sesi çalar. Tarayıcı sesi engellerse ya da Web Audio yoksa hiçbir şey yapmaz. */
export function playSound(name: SoundName) {
  const ctx = getContext()
  if (!ctx) return
  // Tarayıcılar, kullanıcı etkileşiminden önce oluşan ses bağlamını askıya alır.
  if (ctx.state === 'suspended') void ctx.resume()

  const now = ctx.currentTime
  for (const tone of recipes[name]) {
    const osc = ctx.createOscillator()
    const gain = ctx.createGain()
    const start = now + tone.at
    const end = start + tone.dur

    osc.type = tone.type
    osc.frequency.setValueAtTime(tone.freq, start)
    if (tone.to) osc.frequency.exponentialRampToValueAtTime(tone.to, end)

    // Vuruşlu zarf: çok kısa atak, üstel sönüm (tık sesi olmasın diye sıfırdan başlar).
    gain.gain.setValueAtTime(0.0001, start)
    gain.gain.exponentialRampToValueAtTime(tone.gain, start + 0.01)
    gain.gain.exponentialRampToValueAtTime(0.0001, end)

    osc.connect(gain).connect(ctx.destination)
    osc.start(start)
    osc.stop(end + 0.02)
  }
}
