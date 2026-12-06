import { useCallback, useEffect, useState } from 'react'
import { fetchRandomQuestion, submitAnswer, type AnswerResult, type Question } from './api/questions'
import { QuestionCard } from './components/QuestionCard'

type Status = 'loading' | 'ready' | 'error'

export default function App() {
  const [status, setStatus] = useState<Status>('loading')
  const [question, setQuestion] = useState<Question | null>(null)
  const [selectedIndex, setSelectedIndex] = useState<number | null>(null)
  const [result, setResult] = useState<AnswerResult | null>(null)
  const [score, setScore] = useState(0)
  const [streak, setStreak] = useState(0)

  // Her "round" değişiminde yeni soru çekilir. Effect yalnızca dış sistemle (API) senkronize olur;
  // state sıfırlama işi butona basıldığı anda olay işleyicisinde yapılır.
  const [round, setRound] = useState(0)

  useEffect(() => {
    let cancelled = false // StrictMode'daki çift çalıştırmada ve hızlı tıklamalarda yarış durumunu önler
    fetchRandomQuestion()
      .then((q) => {
        if (cancelled) return
        setQuestion(q)
        setStatus('ready')
      })
      .catch(() => {
        if (!cancelled) setStatus('error')
      })
    return () => {
      cancelled = true
    }
  }, [round])

  const loadQuestion = useCallback(() => {
    setStatus('loading')
    setSelectedIndex(null)
    setResult(null)
    setRound((r) => r + 1)
  }, [])

  async function handleSelect(choiceIndex: number) {
    if (!question) return
    setSelectedIndex(choiceIndex)
    try {
      const answer = await submitAnswer(question.id, choiceIndex)
      setResult(answer)
      if (answer.correct) {
        setScore((s) => s + 1)
        setStreak((s) => s + 1)
      } else {
        setStreak(0)
      }
    } catch {
      setStatus('error')
    }
  }

  return (
    <main className="app">
      <header className="header">
        <h1>
          Quizzard <span aria-hidden="true">🧙</span>
        </h1>
        <p className="tagline">Bilgi büyücüleri arenası</p>
        <div className="stats" aria-label="Skor tablosu">
          <span>
            Skor: <strong data-testid="score">{score}</strong>
          </span>
          <span>
            Seri: <strong data-testid="streak">{streak}</strong> {streak >= 3 && '🔥'}
          </span>
        </div>
      </header>

      {status === 'loading' && <p className="muted">Büyü hazırlanıyor…</p>}

      {status === 'error' && (
        <div className="error" role="alert">
          <p>Büyü ters tepti! Backend'e ulaşılamadı.</p>
          <button type="button" onClick={loadQuestion}>
            Tekrar dene
          </button>
        </div>
      )}

      {status === 'ready' && question && (
        <>
          <QuestionCard
            question={question}
            selectedIndex={selectedIndex}
            result={result}
            onSelect={(i) => void handleSelect(i)}
          />
          {result && (
            <div className="feedback" role="status">
              <p>{result.correct ? 'Doğru! ✨' : 'Yanlış! 💥'}</p>
              <button type="button" onClick={loadQuestion}>
                Sonraki soru
              </button>
            </div>
          )}
        </>
      )}
    </main>
  )
}
