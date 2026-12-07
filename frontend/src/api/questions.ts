// Backend sözleşmesi (Quizzard.Api/Questions/QuestionContracts.cs ile senkron tutulmalı).
// İleride OpenAPI dokümanından otomatik tip üretimine geçilecek (bkz. docs/ROADMAP.md).
import { request } from './http'

export interface Question {
  id: string
  category: string
  text: string
  choices: string[]
}

export interface AnswerResult {
  correct: boolean
  correctIndex: number
}

export function fetchRandomQuestion(): Promise<Question> {
  return request<Question>('/api/questions/random')
}

export function submitAnswer(questionId: string, choiceIndex: number): Promise<AnswerResult> {
  return request<AnswerResult>(`/api/questions/${questionId}/answer`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ choiceIndex }),
  })
}
