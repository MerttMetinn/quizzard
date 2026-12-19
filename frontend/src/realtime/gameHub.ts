import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'

/** Bağlantının bu uygulamanın kullandığı kısmı. Testler bunun sahte bir sürümünü verir. */
export interface GameConnection {
  on(event: string, handler: (...args: never[]) => void): void
  off(event: string): void
  start(): Promise<void>
  stop(): Promise<void>
  invoke<T = unknown>(method: string, ...args: unknown[]): Promise<T>
  /** Kopan bağlantı kendiliğinden yeniden kurulunca çağrılır (yeni bağlantı, group üyeliği sıfırdır). */
  onreconnected(callback: () => void): void
  /** Bağlantı koptu, kendiliğinden yeniden deneniyor. */
  onreconnecting(callback: () => void): void
  /** Bağlantı kapandı ve artık denenmiyor. */
  onclose(callback: () => void): void
}

/**
 * Parti ortamında telefon kilitlenir, Wi-Fi gider gelir: varsayılan politika birkaç denemeden sonra
 * vazgeçer. Burada hiç vazgeçmiyoruz; 0, 1, 2, 4, 8 saniye, sonra en çok 10 saniyede bir yeniden denenir.
 */
const retryDelay = (previousRetryCount: number) => Math.min(1000 * 2 ** (previousRetryCount - 1), 10_000)

/** Odanın canlı kanalı (backend: Rooms/GameHub.cs, /hubs/game). */
export function createGameConnection(): GameConnection {
  return new HubConnectionBuilder()
    .withUrl('/hubs/game')
    .withAutomaticReconnect({
      nextRetryDelayInMilliseconds: ({ previousRetryCount }) =>
        previousRetryCount === 0 ? 0 : retryDelay(previousRetryCount),
    })
    .configureLogging(LogLevel.Warning)
    .build()
}

/**
 * Sunucunun HubException mesajı istemciye "An unexpected error occurred invoking 'X' on the server.
 * HubException: <mesaj>" biçiminde gelir; kullanıcıya yalnızca Türkçe mesajı gösteriyoruz.
 */
export function hubErrorMessage(error: unknown): string {
  const message = error instanceof Error ? error.message : String(error)
  const marker = 'HubException: '
  const index = message.indexOf(marker)
  return index >= 0 ? message.slice(index + marker.length) : 'Bağlantı kurulamadı. Biraz sonra tekrar dene.'
}
