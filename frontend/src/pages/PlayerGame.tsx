import { useState, type ReactNode } from 'react'
import type { PlateState } from '../components/ChoicePlates'
import { ChoicePlates } from '../components/ChoicePlates'
import { PlayerLayout } from '../components/PlayerLayout'
import { Badge } from '../components/ui/Badge'
import { climb, type ScoreboardView } from '../api/game'
import { useCountdown } from '../realtime/useCountdown'
import type { GameView, TimedQuestion } from '../realtime/useRoom'

interface PlayerGameProps {
  game: GameView | null
  playerId: string
  nickname: string
  /** Bilinen son toplam puan. */
  score: number
  onAnswer: (questionIndex: number, choiceIndex: number) => Promise<void>
}

/**
 * Telefonda oyun. Şıklar harfli ve büyük: soru metni TV'de okunur, telefonda yalnızca harfe
 * dokunmak yeter. Cevaptan sonra "cevabın alındı", soru kapanınca doğru/yanlış ve kazanılan puan.
 */
export function PlayerGame(props: PlayerGameProps) {
  const { game } = props
  if (!game) {
    return (
      <Message {...props} stage="Oyun sürüyor.">
        Sıradaki soru bekleniyor…
      </Message>
    )
  }

  if (game.phase === 'scoreboard') {
    return <PlayerStandings {...props} scoreboard={game.scoreboard} />
  }

  // key: her yeni soruda seçim ve hata durumu sıfırdan başlar.
  return <PlayerRound key={game.question.index} {...props} game={game} />
}

interface PlayerRoundProps extends PlayerGameProps {
  game: Extract<GameView, { phase: 'question' | 'reveal' }>
}

function PlayerRound({ game, playerId, nickname, score, onAnswer }: PlayerRoundProps) {
  // Sayfa yenilenip geri gelindiyse sunucu bu sorudaki cevabımızı hatırlatır.
  const [selected, setSelected] = useState<number | null>(game.phase === 'question' ? game.myChoice : null)
  const [sending, setSending] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const { question } = game

  async function choose(choiceIndex: number) {
    setSelected(choiceIndex)
    setSending(true)
    setError(null)
    try {
      await onAnswer(question.index, choiceIndex)
    } catch (reason) {
      const message = reason instanceof Error ? reason.message : 'Cevap gönderilemedi.'
      setError(message)
      // Cevap kaydedilmediyse seçim geri alınır; süre dolduysa ya da zaten cevapladıysa denemenin anlamı yok.
      if (!/zaten|Süre doldu|kabul edilmiyor/.test(message)) setSelected(null)
    } finally {
      setSending(false)
    }
  }

  if (game.phase === 'reveal') {
    const result = game.reveal.results.find((r) => r.playerId === playerId)
    const correctIndex = game.reveal.correctIndex
    const stateOf = (i: number): PlateState =>
      i === correctIndex ? 'correct' : i === result?.choice ? 'wrong' : 'dimmed'
    const verdict = !result || result.choice === null ? 'Süre doldu.' : result.correct ? 'Doğru!' : 'Yanlış!'

    return (
      <Round
        nickname={nickname}
        score={score}
        question={question}
        running={false}
        status={<span role="status">{verdict}</span>}
      >
        <p className="oyun-sonuc" role="status">
          {result?.correct ? `+${result.points} puan` : 'Bu sefer puan yok.'}
        </p>
        <ChoicePlates choices={question.choices} className="tasvirler--oda" label="Şıklar" disabled stateOf={stateOf} />
      </Round>
    )
  }

  const answered = selected !== null && !sending && error === null
  const stateOf = (i: number): PlateState => (selected === null ? 'idle' : i === selected ? 'selected' : 'dimmed')

  return (
    <Round
      nickname={nickname}
      score={score}
      question={question}
      running
      status={answered ? <span role="status">Cevabın alındı.</span> : null}
    >
      {error && (
        <p className="lobi__hata" role="alert">
          {error}
        </p>
      )}
      <ChoicePlates
        choices={question.choices}
        className="tasvirler--oda"
        label="Şıklar"
        disabled={selected !== null}
        stateOf={stateOf}
        onSelect={(i) => void choose(i)}
      />
    </Round>
  )
}

interface RoundProps {
  nickname: string
  score: number
  question: TimedQuestion
  running: boolean
  status: ReactNode
  children: ReactNode
}

function Round({ nickname, score, question, running, status, children }: RoundProps) {
  return (
    <PlayerLayout
      name={nickname}
      status={<Badge tone="oda">{score} puan</Badge>}
      stage={
        <>
          <div className="sayac">
            <span>
              Soru {question.index + 1}/{question.total}
            </span>
            {running ? <Countdown question={question} /> : <span className="sayi">0 sn</span>}
          </div>
          <p className="oyun-soru">{question.text}</p>
          <p className="oyun-durum">{status}</p>
        </>
      }
    >
      {children}
    </PlayerLayout>
  )
}

function Countdown({ question }: { question: TimedQuestion }) {
  const seconds = useCountdown(question)
  return (
    <span className="sayi" role="timer" aria-label={`Kalan süre ${seconds} saniye`}>
      {seconds} sn
    </span>
  )
}

function Message({
  nickname,
  score,
  stage,
  children,
}: {
  nickname: string
  score: number
  stage: string
  children: ReactNode
}) {
  return (
    <PlayerLayout
      name={nickname}
      status={<Badge tone="oda">{score} puan</Badge>}
      stage={<h1 className="soru__metin">{stage}</h1>}
    >
      <p className="oyun-sonuc">{children}</p>
    </PlayerLayout>
  )
}

/**
 * Telefonda skor: oyuncunun kendi sırası büyük (TV'de ilk 5 görünür, herkes kendini burada bulur),
 * altında ilk 5 ya da oyun sonunda ilk 3.
 */
function PlayerStandings({
  nickname,
  score,
  playerId,
  scoreboard,
}: PlayerGameProps & { scoreboard: ScoreboardView }) {
  const me = scoreboard.standings.find((s) => s.playerId === playerId)
  const up = me ? climb(me) : 0
  const shown = scoreboard.standings.slice(0, scoreboard.isFinal ? 3 : 5)

  return (
    <PlayerLayout
      name={nickname}
      status={<Badge tone="oda">{score} puan</Badge>}
      stage={
        <>
          <h1 className="soru__metin">{scoreboard.isFinal ? 'Oyun bitti!' : 'Skorlar'}</h1>
          {me && (
            <p className="oyun-durum">
              {scoreboard.isFinal ? `${me.rank}. oldun` : `${me.rank}. sıradasın`}
              <span className="oyun-durum__kac"> / {scoreboard.standings.length}</span>
            </p>
          )}
        </>
      }
    >
      {up > 0 && !scoreboard.isFinal && <p className="oyun-sonuc">▲ {up} sıra yükseldin!</p>}
      <ol className="oyuncu-skor" aria-label={scoreboard.isFinal ? 'Podyum' : 'İlk beş'}>
        {shown.map((s) => (
          <li key={s.playerId} className={s.playerId === playerId ? 'oyuncu-skor__ben' : undefined}>
            <span>{s.rank}.</span>
            <span>{s.nickname}</span>
            <span>{s.score}</span>
          </li>
        ))}
      </ol>
      {scoreboard.isFinal && <p className="oyuncu-skor__not">Host yeni tur başlatabilir; bu ekranda bekle.</p>}
    </PlayerLayout>
  )
}
