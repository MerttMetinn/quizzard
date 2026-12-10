import type { AnswerResult, Question } from '../api/questions'
import { ChoicePlates, type PlateState } from './ChoicePlates'
import { Badge } from './ui/Badge'
import { Stage } from './ui/Stage'

interface QuestionCardProps {
  question: Question
  selectedIndex: number | null
  result: AnswerResult | null
  onSelect: (choiceIndex: number) => void
}

function plateState(index: number, selectedIndex: number | null, result: AnswerResult | null): PlateState {
  if (!result) return index === selectedIndex ? 'selected' : 'idle'
  if (index === result.correctIndex) return 'correct'
  if (index === selectedIndex) return 'wrong'
  return 'dimmed'
}

export function QuestionCard({ question, selectedIndex, result, onSelect }: QuestionCardProps) {
  return (
    // key: her yeni soruda perde yeniden yanar.
    <Stage as="article" key={question.id} lightUp aria-labelledby="question-text">
      <Badge>{question.category}</Badge>
      <h2 id="question-text" className="soru__metin">
        {question.text}
      </h2>
      <ChoicePlates
        choices={question.choices}
        disabled={selectedIndex !== null}
        stateOf={(i) => plateState(i, selectedIndex, result)}
        onSelect={onSelect}
      />
    </Stage>
  )
}
