// Backend sözleşmesi (Quizzard.Api/Questions/Question.cs ile senkron tutulmalı).
// İleride OpenAPI dokümanından otomatik tip üretimine geçilecek (bkz. docs/ROADMAP.md).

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

async function request<T>(input: string, init?: RequestInit): Promise<T> {
  const response = await fetch(input, init)
  if (!response.ok) {
    throw new Error(`İstek başarısız: ${response.status} ${response.statusText}`)
  }
  return (await response.json()) as T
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
