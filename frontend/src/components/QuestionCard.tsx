import type { AnswerResult, Question } from '../api/questions'

interface QuestionCardProps {
  question: Question
  selectedIndex: number | null
  result: AnswerResult | null
  onSelect: (choiceIndex: number) => void
}

function choiceClass(index: number, selectedIndex: number | null, result: AnswerResult | null) {
  if (!result) return index === selectedIndex ? 'choice choice--pending' : 'choice'
  if (index === result.correctIndex) return 'choice choice--correct'
  if (index === selectedIndex) return 'choice choice--wrong'
  return 'choice choice--dimmed'
}

export function QuestionCard({ question, selectedIndex, result, onSelect }: QuestionCardProps) {
  const locked = selectedIndex !== null

  return (
    <article className="card" aria-labelledby="question-text">
      <span className="badge">{question.category}</span>
      <h2 id="question-text">{question.text}</h2>
      <ul className="choices">
        {question.choices.map((choice, index) => (
          // Şıkların sırası soru boyunca sabit; metin tekrar edebileceği için key olarak index kullanılıyor.
          <li key={index}>
            <button
              type="button"
              className={choiceClass(index, selectedIndex, result)}
              disabled={locked}
              onClick={() => onSelect(index)}
            >
              {choice}
            </button>
          </li>
        ))}
      </ul>
    </article>
  )
}
