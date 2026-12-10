import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { ApiError } from '../api/http'
import { fetchPackPlay, packKeys, type PackPlay } from '../api/packs'
import { submitAnswer, type AnswerResult } from '../api/questions'
import { QuestionCard } from '../components/QuestionCard'
import { Button } from '../components/ui/Button'
import { buttonClass } from '../components/ui/buttonClass'
import { FlameIcon } from '../components/ui/Icon'
import { Stage } from '../components/ui/Stage'
import { useSound } from '../sound/useSound'

export function PackPlayPage() {
  const { id = '' } = useParams()
  // Her tur ayrı bir sorgu: "Tekrar oyna" tur numarasını artırır, sunucu soruları yeniden karıştırır.
  const [round, setRound] = useState(0)
  const { data, error, isPending, refetch } = useQuery({
    queryKey: [...packKeys.play(id), round],
    queryFn: () => fetchPackPlay(id),
    // Tur ortasında (ör. sekmeye geri dönünce) sıra yeniden karışmasın; biten turun verisi saklanmasın.
    staleTime: Infinity,
    gcTime: 0,
  })

  if (isPending) {
    return (
      <p className="muted" role="status">
        Sorular karıştırılıyor…
      </p>
    )
  }

  if (error) {
    const notFound = error instanceof ApiError && error.status === 404
    return (
      <section className="empty-state" role="alert">
        <p>{notFound ? 'Bu paket bulunamadı. Silinmiş olabilir.' : 'Büyü ters tepti! Sorular yüklenemedi.'}</p>
        <div className="empty-state__actions">
          {!notFound && <Button onClick={() => void refetch()}>Tekrar dene</Button>}
          <Link to="/packs" className={buttonClass('ikincil')}>
            Paketlere dön
          </Link>
        </div>
      </section>
    )
  }

  // key: yeni turda tur state'i (skor, seri, sıradaki soru) sıfırdan başlar.
  return <SoloRound key={round} play={data} onReplay={() => setRound((r) => r + 1)} />
}

interface SoloRoundProps {
  play: PackPlay
  onReplay: () => void
}

function SoloRound({ play, onReplay }: SoloRoundProps) {
  const [index, setIndex] = useState(0)
  const [selectedIndex, setSelectedIndex] = useState<number | null>(null)
  const [result, setResult] = useState<AnswerResult | null>(null)
  const [correctCount, setCorrectCount] = useState(0)
  const [streak, setStreak] = useState(0)
  const [bestStreak, setBestStreak] = useState(0)
  const [answerError, setAnswerError] = useState(false)
  const { play: playEffect } = useSound()

  const total = play.questions.length
  const question = play.questions[index]

  async function handleSelect(choiceIndex: number) {
    setSelectedIndex(choiceIndex)
    setAnswerError(false)
    playEffect('secim')
    try {
      const answer = await submitAnswer(question.id, choiceIndex)
      setResult(answer)
      playEffect(answer.correct ? 'dogru' : 'yanlis')
      if (answer.correct) {
        setCorrectCount((c) => c + 1)
        const next = streak + 1
        setStreak(next)
        setBestStreak((best) => Math.max(best, next))
      } else {
        setStreak(0)
      }
    } catch {
      // Cevap sunucuya ulaşmadı: seçimi geri al, oyuncu tekrar deneyebilsin.
      setSelectedIndex(null)
      setAnswerError(true)
    }
  }

  function goNext() {
    if (index === total - 1) playEffect('tur-sonu')
    setIndex((i) => i + 1)
    setSelectedIndex(null)
    setResult(null)
  }

  if (!question) {
    return (
      <RoundSummary
        title={play.title}
        correctCount={correctCount}
        total={total}
        bestStreak={bestStreak}
        onReplay={onReplay}
      />
    )
  }

  const isLast = index === total - 1

  return (
    <section className="play">
      <header className="page-header page-header--center">
        <h1>{play.title}</h1>
        <p className="muted">
          Soru {index + 1}/{total}
        </p>
        <progress className="round-progress" value={index} max={total} aria-label="Tur ilerlemesi" />
        <div className="stats" aria-label="Skor tablosu">
          <span>
            Doğru: <strong data-testid="score">{correctCount}</strong>
          </span>
          <span>
            Seri: <strong data-testid="streak">{streak}</strong>
            {streak >= 3 && <FlameIcon className="simge" />}
          </span>
        </div>
      </header>

      <QuestionCard
        question={question}
        selectedIndex={selectedIndex}
        result={result}
        onSelect={(i) => void handleSelect(i)}
      />

      {answerError && (
        <p className="form-error error" role="alert">
          Cevap gönderilemedi, tekrar seç.
        </p>
      )}

      {result && (
        <div className="feedback" role="status">
          <p>{result.correct ? 'Doğru! Büyü tuttu.' : 'Yanlış! Büyü ters tepti.'}</p>
          <Button onClick={goNext}>{isLast ? 'Sonucu gör' : 'Sonraki soru'}</Button>
        </div>
      )}
    </section>
  )
}

interface RoundSummaryProps {
  title: string
  correctCount: number
  total: number
  bestStreak: number
  onReplay: () => void
}

function RoundSummary({ title, correctCount, total, bestStreak, onReplay }: RoundSummaryProps) {
  const ratio = total === 0 ? 0 : correctCount / total
  const verdict =
    ratio === 1 ? 'Kusursuz! Büyücü cübbesini hak ettin.' : ratio >= 0.6 ? 'Gayet iyi, ısındın!' : 'Isınma turu sayılır.'

  return (
    <section className="play">
      <Stage as="article" lightUp className="round-summary" aria-labelledby="round-summary-title">
        <p className="muted">{title}</p>
        <h1 id="round-summary-title">Tur bitti!</h1>
        <p className="round-summary__score">
          <strong>{correctCount}</strong>/{total} doğru
        </p>
        <p>
          En uzun seri: <strong>{bestStreak}</strong>
        </p>
        <p className="muted">{verdict}</p>
        <div className="round-summary__actions">
          <Button onClick={onReplay}>Tekrar oyna</Button>
          <Link to="/packs" className={buttonClass('ikincil')}>
            Paketlere dön
          </Link>
        </div>
      </Stage>
    </section>
  )
}
