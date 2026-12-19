import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react'
import type { LobbyState } from '../api/rooms'
import { createGameConnection, hubErrorMessage, type GameConnection } from './gameHub'
import type { RoomSession } from './roomSession'

type LobbyStatus = 'connecting' | 'ready' | 'error'

interface LobbyHandlers {
  /** Host bu oyuncuyu lobiden çıkardı. */
  onKicked?: () => void
}

/**
 * Odanın canlı kanalına bağlanır, kimliğimizi (token) gönderir ve lobi durumunu güncel tutar.
 * Effect burada doğru araç: React dışındaki bir sistemle (sunucudaki bağlantı) senkronizasyon.
 */
export function useLobby(session: RoomSession | null, handlers: LobbyHandlers = {}) {
  const [lobby, setLobby] = useState<LobbyState | null>(null)
  const [status, setStatus] = useState<LobbyStatus>('connecting')
  const [error, setError] = useState<string | null>(null)
  const connectionRef = useRef<GameConnection | null>(null)

  // Effect'i yeniden kurmadan her zaman en güncel handler'ı çağırır.
  const handleKicked = useEffectEvent(() => handlers.onKicked?.())

  const code = session?.code
  const token = session?.token

  useEffect(() => {
    if (!code || !token) return

    const connection = createGameConnection()
    connectionRef.current = connection
    let active = true

    const join = () =>
      connection.invoke<LobbyState>('JoinRoom', code, token).then((state) => {
        if (!active) return
        setLobby(state)
        setStatus('ready')
      })

    connection.on('LobbyUpdated', (state: LobbyState) => active && setLobby(state))
    connection.on('Kicked', () => active && handleKicked())
    // Yeniden kurulan bağlantı yeni bir bağlantıdır: odaya tekrar tanıtmak gerekir.
    connection.onreconnected(() => void join().catch(() => undefined))

    connection
      .start()
      .then(join)
      .catch((reason: unknown) => {
        if (!active) return
        setError(hubErrorMessage(reason))
        setStatus('error')
      })

    return () => {
      active = false
      connectionRef.current = null
      void connection.stop()
    }
  }, [code, token])

  const invoke = useCallback(async (method: string, ...args: unknown[]) => {
    const connection = connectionRef.current
    if (!connection) throw new Error('Bağlantı yok.')
    try {
      await connection.invoke(method, ...args)
    } catch (reason) {
      throw new Error(hubErrorMessage(reason), { cause: reason })
    }
  }, [])

  const kick = useCallback((playerId: string) => invoke('KickPlayer', playerId), [invoke])
  const start = useCallback(() => invoke('StartGame'), [invoke])

  return { lobby, status, error, kick, start }
}
