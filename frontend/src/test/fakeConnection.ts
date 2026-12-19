import { act } from '@testing-library/react'
import { vi, type Mock } from 'vitest'
import type { GameSnapshot, RoomSnapshot } from '../api/game'
import type { LobbyState } from '../api/rooms'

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
  reconnected = () => {}
  reconnecting = () => {}
  closed = () => {}
  onreconnected(callback: () => void) {
    this.reconnected = callback
  }
  onreconnecting(callback: () => void) {
    this.reconnecting = callback
  }
  onclose(callback: () => void) {
    this.closed = callback
  }
  emit(event: string, ...args: unknown[]) {
    act(() => (this.handlers.get(event) as (...a: unknown[]) => void)(...args))
  }
}

/** Sunucunun JoinRoom cevabı: lobi ve (varsa) oyunun anlık görüntüsü. */
export function joined(lobby: LobbyState, game: GameSnapshot | null = null): RoomSnapshot {
  return { lobby, game }
}
