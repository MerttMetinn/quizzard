import { useCallback, useSyncExternalStore } from 'react'
import { playSound, type SoundName } from './sounds'

const storageKey = 'quizzard.ses'
const listeners = new Set<() => void>()

function readEnabled() {
  try {
    return localStorage.getItem(storageKey) !== 'kapali'
  } catch {
    return true
  }
}

function subscribe(listener: () => void) {
  listeners.add(listener)
  // Başka sekmede değişirse bu sekme de güncellensin.
  const onStorage = (event: StorageEvent) => event.key === storageKey && listener()
  window.addEventListener('storage', onStorage)
  return () => {
    listeners.delete(listener)
    window.removeEventListener('storage', onStorage)
  }
}

export function setSoundEnabled(enabled: boolean) {
  try {
    localStorage.setItem(storageKey, enabled ? 'acik' : 'kapali')
  } catch {
    // Gizli sekme vb.: tercih saklanamaz, bu oturumda yine de uygulanır.
  }
  listeners.forEach((listener) => listener())
}

/**
 * Ses tercihi (açık/kapalı) ve çalma fonksiyonu. Tercih localStorage'da tutulur;
 * useSyncExternalStore, React dışındaki bu kaynağı bileşenlerle senkron tutar.
 */
export function useSound() {
  const enabled = useSyncExternalStore(subscribe, readEnabled, () => true)
  const play = useCallback(
    (name: SoundName) => {
      if (enabled) playSound(name)
    },
    [enabled],
  )
  return { enabled, setEnabled: setSoundEnabled, play }
}
