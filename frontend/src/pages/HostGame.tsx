import type { ReactNode } from 'react'
import type { ScoreboardView } from '../api/game'
import type { LobbyState } from '../api/rooms'
import { ChoicePlates } from '../components/ChoicePlates'
import { HostLayout } from '../components/HostLayout'
import { Button } from '../components/ui/Button'
import { useCountdown } from '../realtime/useCountdown'
import type { GameView, TimedQuestion } from '../realtime/useRoom'

interface HostGameProps {
  lobby: LobbyState
  game: GameView | null
  busy: boolean
  error: string | null
  onNext: () => void
}

/** Büyük ekranda oyun: soru + geri sayım, kimin cevapladığı, cevap gösterimi, ara skor. */
export function HostGame({ lobby, game, busy, error, onNext }: HostGameProps) {
  const answeredIds =
    game?.phase === 'question'
      ? game.answeredIds
      : game?.phase === 'reveal'
        ? game.reveal.results.filter((r) => r.choice !== null).map((r) => r.playerId)
        : []
  const players = lobby.players.map((p) => ({
    id: p.id,
    name: p.nickname,
    answered: answeredIds.includes(p.id),
  }))

  const controls = (label: string) => (
    <div className="oyun__alt">
      <Button onClick={onNext} disabled={busy}>
        {label}
      </Button>
      {error && (
        <p className="lobi__hata" role="alert">
          {error}
        </p>
      )}
    </div>
  )

  let body: ReactNode
  if (!game) {
    body = <Waiting />
  } else if (game.phase === 'question') {
    body = (
      <>
        <QuestionHeader question={game.question} running>
          {game.answeredIds.length}/{lobby.players.length} cevapladı
        </QuestionHeader>
        <h1 className="host__soru">{game.question.text}</h1>
        <ChoicePlates choices={game.question.choices} className="host__tasvirler" label="Şıklar" disabled />
        {controls('Cevabı göster')}
      </>
    )
  } else if (game.phase === 'reveal') {
    const { question, reveal } = game
    const isLast = question.index + 1 >= question.total
    body = (
      <>
        <QuestionHeader question={question} running={false}>
          Doğru cevap: {String.fromCharCode(65 + reveal.correctIndex)}
        </QuestionHeader>
        <h1 className="host__soru">{question.text}</h1>
        <ChoicePlates
          choices={question.choices}
          className="host__tasvirler"
          label="Şıklar ve kaç kişinin seçtiği"
          disabled
          stateOf={(i) => (i === reveal.correctIndex ? 'correct' : 'dimmed')}
          detailOf={(i) => `${reveal.distribution[i] ?? 0} kişi`}
        />
        {controls(isLast ? 'Sonuçlar' : 'Skorlar')}
      </>
    )
  } else {
    body = (
      <>
        <Scoreboard scoreboard={game.scoreboard} />
        {!game.scoreboard.isFinal && controls('Sonraki soru')}
      </>
    )
  }

  return (
    <HostLayout title={lobby.packTitle} roomCode={lobby.code} players={players}>
      {body}
    </HostLayout>
  )
}

function QuestionHeader({
  question,
  running,
  children,
}: {
  question: TimedQuestion
  running: boolean
  children: ReactNode
}) {
  return (
    <div className="host__sayac">
      <span>
        Soru {question.index + 1}/{question.total}
      </span>
      <span aria-live="polite">{children}</span>
      {running ? <Countdown question={question} /> : <span className="sayi">0 sn</span>}
    </div>
  )
}

/** Ayrı bileşen: saniyede dört kez yalnızca sayaç yeniden çizilsin, şıklar değil. */
function Countdown({ question }: { question: TimedQuestion }) {
  const seconds = useCountdown(question)
  return (
    <span className="sayi" role="timer" aria-label={`Kalan süre ${seconds} saniye`}>
      {seconds} sn
    </span>
  )
}

/** Ara skor ve son tablo; podyum tasarımı #31'de. */
function Scoreboard({ scoreboard }: { scoreboard: ScoreboardView }) {
  return (
    <div className="skor">
      <h1 className="skor__baslik">
        {scoreboard.isFinal ? 'Oyun bitti!' : `Skorlar · ${scoreboard.afterQuestion + 1}/${scoreboard.total}`}
      </h1>
      <ol className="skor__liste" aria-label="Sıralama">
        {scoreboard.standings.map((s) => (
          <li key={s.playerId}>
            <span className="skor__derece">{s.rank}.</span>
            <span className="skor__ad">{s.nickname}</span>
            <span className="skor__puan">{s.score} puan</span>
          </li>
        ))}
      </ol>
    </div>
  )
}

function Waiting() {
  return (
    <div className="lobi lobi--basladi">
      <h1 className="host__soru">Oyun sürüyor</h1>
      <p className="lobi__durum">Sıradaki aşama bekleniyor…</p>
    </div>
  )
}
