import { act } from '@testing-library/react'
import { vi, type Mock } from 'vitest'

/**
 * Sunucu yerine geçen sahte hub bağlantısı: testler olay tetikler (`emit`), çağrılan metotları okur.
 * Kullanan test dosyası `../realtime/gameHub` modülünü `vi.mock` ile bunu döndürecek şekilde değiştirir.
 */
export class FakeConnection {
  handlers = new Map<string, (...args: never[]) => void>()
  invoke: Mock<(method: string, ...args: unknown[]) => Promise<unknown>> = vi.fn()
  on(event: string, handler: (...args: never[]) => void) {
    this.handlers.set(event, handler)
  }
  off(event: string) {
    this.handlers.delete(event)
  }
  start = vi.fn(() => Promise.resolve())
  stop = vi.fn(() => Promise.resolve())
  onreconnected() {}
  emit(event: string, ...args: unknown[]) {
    act(() => (this.handlers.get(event) as (...a: unknown[]) => void)(...args))
  }
}
