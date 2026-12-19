import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react'
import type { AnswerProgress, QuestionView, RevealView, ScoreboardView } from '../api/game'
import type { LobbyState } from '../api/rooms'
import { createGameConnection, hubErrorMessage, type GameConnection } from './gameHub'
import type { RoomSession } from './roomSession'

type RoomStatus = 'connecting' | 'ready' | 'error'

export interface TimedQuestion extends QuestionView {
  /** Sunucu saati − bu cihazın saati (ms). Geri sayım bu farkla düzeltilir. */
  clockOffset: number
}

/** Oyunun ekranda gösterilen aşaması; lobide ya da ilk olay gelmeden önce null. */
export type GameView =
  | { phase: 'question'; question: TimedQuestion; answeredIds: string[] }
  | { phase: 'reveal'; question: TimedQuestion; reveal: RevealView }
  | { phase: 'scoreboard'; scoreboard: ScoreboardView }

interface RoomHandlers {
  /** Host bu oyuncuyu lobiden çıkardı. */
  onKicked?: () => void
  /** Sunucudan yeni bir oyun aşaması geldi (ör. ses çalmak için). */
  onGameEvent?: (view: GameView) => void
  /** Oyun bitti, host "Tekrar oyna" dedi: oda yeniden lobide. */
  onBackToLobby?: () => void
}

/**
 * Odanın canlı kanalına bağlanır, kimliğimizi (token) gönderir; lobiyi ve oyunun aşamasını güncel tutar.
 * Effect burada doğru araç: React dışındaki bir sistemle (sunucudaki bağlantı) senkronizasyon.
 */
export function useRoom(session: RoomSession | null, handlers: RoomHandlers = {}) {
  const [lobby, setLobby] = useState<LobbyState | null>(null)
  const [game, setGame] = useState<GameView | null>(null)
  const [status, setStatus] = useState<RoomStatus>('connecting')
  const [error, setError] = useState<string | null>(null)
  const connectionRef = useRef<GameConnection | null>(null)

  // Effect'i yeniden kurmadan her zaman en güncel handler'ı çağırır.
  const handleKicked = useEffectEvent(() => handlers.onKicked?.())
  const handleGameEvent = useEffectEvent((view: GameView) => handlers.onGameEvent?.(view))
  const handleBackToLobby = useEffectEvent(() => handlers.onBackToLobby?.())

  const code = session?.code
  const token = session?.token

  useEffect(() => {
    if (!code || !token) return

    const connection = createGameConnection()
    connectionRef.current = connection
    let active = true

    // Bu bağlantının gördüğü son aşama: olaylar sıra dışı gelirse (eski sorunun geç cevabı) yok sayılır.
    let view: GameView | null = null
    const show = (next: GameView, notify = true) => {
      view = next
      setGame(next)
      if (notify) handleGameEvent(next)
    }

    const join = () =>
      connection.invoke<LobbyState>('JoinRoom', code, token).then((state) => {
        if (!active) return
        setLobby(state)
        setStatus('ready')
      })

    connection.on('LobbyUpdated', (state: LobbyState) => {
      if (!active) return
      setLobby(state)
      // Yeni tur: önceki oyunun ekranı kapanır.
      if (state.phase === 'lobby' && view !== null) {
        view = null
        setGame(null)
        handleBackToLobby()
      }
    })
    connection.on('Kicked', () => active && handleKicked())
    connection.on('QuestionStarted', (question: QuestionView) => {
      if (!active) return
      const clockOffset = Date.parse(question.serverTime) - Date.now()
      show({
        phase: 'question',
        question: { ...question, clockOffset },
        answeredIds: [],
      })
    })
    connection.on('AnswerProgress', (progress: AnswerProgress) => {
      if (!active || view?.phase !== 'question' || view.question.index !== progress.questionIndex) return
      const answeredIds = [...new Set([...view.answeredIds, progress.playerId])]
      show({ ...view, answeredIds }, false)
    })
    connection.on('QuestionRevealed', (reveal: RevealView) => {
      if (!active || view?.phase !== 'question' || view.question.index !== reveal.index) return
      show({ phase: 'reveal', question: view.question, reveal })
    })
    connection.on(
      'ScoreboardShown',
      (scoreboard: ScoreboardView) => active && show({ phase: 'scoreboard', scoreboard }),
    )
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
  const next = useCallback(() => invoke('NextStep'), [invoke])
  const playAgain = useCallback((packId: string | null) => invoke('PlayAgain', packId), [invoke])
  const answer = useCallback(
    (questionIndex: number, choiceIndex: number) => invoke('SubmitAnswer', questionIndex, choiceIndex),
    [invoke],
  )

  return { lobby, game, status, error, kick, start, next, answer, playAgain }
}
