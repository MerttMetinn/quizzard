import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react'
import type { AnswerProgress, GameSnapshot, QuestionView, RevealView, RoomSnapshot, ScoreboardView } from '../api/game'
import type { LobbyState } from '../api/rooms'
import { createGameConnection, hubErrorMessage, type GameConnection } from './gameHub'
import type { RoomSession } from './roomSession'

/**
 * connecting: ilk bağlantı · ready: bağlı · reconnecting: koptu, kendiliğinden deneniyor ·
 * closed: koptu ve denenmiyor (kullanıcı "Yeniden bağlan" der) · error: odaya girilemedi (ör. token geçersiz).
 */
export type RoomStatus = 'connecting' | 'ready' | 'reconnecting' | 'closed' | 'error'

export interface TimedQuestion extends QuestionView {
  /** Sunucu saati − bu cihazın saati (ms). Geri sayım bu farkla düzeltilir. */
  clockOffset: number
}

/** Oyunun ekranda gösterilen aşaması; lobide ya da ilk olay gelmeden önce null. */
export type GameView =
  | { phase: 'question'; question: TimedQuestion; answeredIds: string[]; myChoice: number | null }
  | { phase: 'reveal'; question: TimedQuestion; reveal: RevealView }
  | { phase: 'scoreboard'; scoreboard: ScoreboardView }

interface RoomHandlers {
  /** Host bu oyuncuyu lobiden çıkardı. */
  onKicked?: () => void
  /** Sunucudan yeni bir oyun aşaması geldi (ör. ses çalmak için). Yeniden bağlanınca geri yüklenen aşama için çağrılmaz. */
  onGameEvent?: (view: GameView) => void
}

const timed = (question: QuestionView): TimedQuestion => ({
  ...question,
  clockOffset: Date.parse(question.serverTime) - Date.now(),
})

/** Sunucunun anlık görüntüsünden ekranın aşaması (sayfa yenilenince ya da bağlantı geri gelince). */
function viewFrom(game: GameSnapshot | null): GameView | null {
  if (!game) return null
  if (game.scoreboard) return { phase: 'scoreboard', scoreboard: game.scoreboard }
  if (!game.question) return null
  const question = timed(game.question)
  return game.reveal
    ? { phase: 'reveal', question, reveal: game.reveal }
    : { phase: 'question', question, answeredIds: game.answeredIds, myChoice: game.myChoice }
}

/**
 * Odanın canlı kanalına bağlanır, kimliğimizi (token) gönderir; lobiyi, oyunun aşamasını ve (oyuncuysak)
 * puanımızı güncel tutar. Bağlantı koparsa kendiliğinden yeniden bağlanır ve kaldığı yerden devam eder.
 * Effect burada doğru araç: React dışındaki bir sistemle (sunucudaki bağlantı) senkronizasyon.
 */
export function useRoom(session: RoomSession | null, handlers: RoomHandlers = {}) {
  const [lobby, setLobby] = useState<LobbyState | null>(null)
  const [game, setGame] = useState<GameView | null>(null)
  const [score, setScore] = useState(0)
  const [status, setStatus] = useState<RoomStatus>('connecting')
  const [error, setError] = useState<string | null>(null)
  // Artınca effect baştan kurulur: "Yeniden bağlan" düğmesi.
  const [attempt, setAttempt] = useState(0)
  const connectionRef = useRef<GameConnection | null>(null)

  // Effect'i yeniden kurmadan her zaman en güncel handler'ı çağırır.
  const handleKicked = useEffectEvent(() => handlers.onKicked?.())
  const handleGameEvent = useEffectEvent((view: GameView) => handlers.onGameEvent?.(view))

  const code = session?.code
  const token = session?.token
  const playerId = session?.role === 'player' ? session.playerId : undefined

  useEffect(() => {
    if (!code || !token) return

    const connection = createGameConnection()
    connectionRef.current = connection
    let active = true

    // Bu bağlantının gördüğü son aşama: olaylar sıra dışı gelirse (eski sorunun geç cevabı) yok sayılır.
    let view: GameView | null = null
    const show = (next: GameView | null, notify = true) => {
      view = next
      setGame(next)
      if (next && notify) handleGameEvent(next)
    }

    const join = () =>
      connection.invoke<RoomSnapshot>('JoinRoom', code, token).then((snapshot) => {
        if (!active) return
        setLobby(snapshot.lobby)
        // Kaçırılan olaylar önemli değil: sunucu şu anki aşamanın tamamını gönderir.
        show(viewFrom(snapshot.game), false)
        setScore(snapshot.game?.myScore ?? 0)
        setStatus('ready')
      })

    connection.on('LobbyUpdated', (state: LobbyState) => {
      if (!active) return
      setLobby(state)
      // Yeni tur: önceki oyunun ekranı kapanır, puan sıfırlanır.
      if (state.phase === 'lobby' && view !== null) {
        show(null)
        setScore(0)
      }
    })
    connection.on('Kicked', () => active && handleKicked())
    connection.on('QuestionStarted', (question: QuestionView) => {
      if (!active) return
      show({ phase: 'question', question: timed(question), answeredIds: [], myChoice: null })
    })
    connection.on('AnswerProgress', (progress: AnswerProgress) => {
      if (!active || view?.phase !== 'question' || view.question.index !== progress.questionIndex) return
      const answeredIds = [...new Set([...view.answeredIds, progress.playerId])]
      show({ ...view, answeredIds }, false)
    })
    connection.on('QuestionRevealed', (reveal: RevealView) => {
      if (!active || view?.phase !== 'question' || view.question.index !== reveal.index) return
      const mine = reveal.results.find((r) => r.playerId === playerId)
      if (mine) setScore(mine.score)
      show({ phase: 'reveal', question: view.question, reveal })
    })
    connection.on('ScoreboardShown', (scoreboard: ScoreboardView) => {
      if (!active) return
      const mine = scoreboard.standings.find((s) => s.playerId === playerId)
      if (mine) setScore(mine.score)
      show({ phase: 'scoreboard', scoreboard })
    })
    connection.onreconnecting(() => active && setStatus('reconnecting'))
    // Yeniden kurulan bağlantı yeni bir bağlantıdır: odaya tekrar tanıtmak gerekir.
    connection.onreconnected(() => void join().catch(() => active && setStatus('closed')))
    connection.onclose(() => active && setStatus('closed'))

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
  }, [code, token, playerId, attempt])

  const invoke = useCallback(async (method: string, ...args: unknown[]) => {
    const connection = connectionRef.current
    if (!connection) throw new Error('Bağlantı yok.')
    try {
      await connection.invoke(method, ...args)
    } catch (reason) {
      throw new Error(hubErrorMessage(reason), { cause: reason })
    }
  }, [])

  const reconnect = useCallback(() => {
    setStatus('connecting')
    setAttempt((a) => a + 1)
  }, [])
  const kick = useCallback((id: string) => invoke('KickPlayer', id), [invoke])
  const start = useCallback(() => invoke('StartGame'), [invoke])
  const next = useCallback(() => invoke('NextStep'), [invoke])
  const playAgain = useCallback((packId: string | null) => invoke('PlayAgain', packId), [invoke])
  const answer = useCallback(
    (questionIndex: number, choiceIndex: number) => invoke('SubmitAnswer', questionIndex, choiceIndex),
    [invoke],
  )

  return { lobby, game, score, status, error, reconnect, kick, start, next, answer, playAgain }
}
