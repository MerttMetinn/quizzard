import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import App from './App'

const question = {
  id: 'q-1',
  category: 'Yazılım',
  text: 'HTTP 418 durum kodunun anlamı nedir?',
  choices: ['Not Found', "I'm a teapot", 'Too Many Requests', 'Gone'],
}

function jsonResponse(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

describe('App', () => {
  const fetchMock = vi.fn<typeof fetch>()

  beforeEach(() => {
    fetchMock.mockReset()
    vi.stubGlobal('fetch', fetchMock)
  })

  it('soruyu ve şıkları gösterir', async () => {
    fetchMock.mockResolvedValueOnce(jsonResponse(question))

    render(<App />)

    expect(await screen.findByText(question.text)).toBeInTheDocument()
    for (const choice of question.choices) {
      expect(screen.getByRole('button', { name: choice })).toBeInTheDocument()
    }
  })

  it('doğru cevapta skoru ve seriyi artırır', async () => {
    fetchMock
      .mockResolvedValueOnce(jsonResponse(question))
      .mockResolvedValueOnce(jsonResponse({ correct: true, correctIndex: 1 }))

    render(<App />)
    await userEvent.click(await screen.findByRole('button', { name: "I'm a teapot" }))

    expect(await screen.findByText(/Doğru!/)).toBeInTheDocument()
    expect(screen.getByTestId('score')).toHaveTextContent('1')
    expect(screen.getByTestId('streak')).toHaveTextContent('1')
    expect(fetchMock).toHaveBeenLastCalledWith(
      '/api/questions/q-1/answer',
      expect.objectContaining({ method: 'POST', body: JSON.stringify({ choiceIndex: 1 }) }),
    )
  })

  it('yanlış cevapta skoru artırmaz', async () => {
    fetchMock
      .mockResolvedValueOnce(jsonResponse(question))
      .mockResolvedValueOnce(jsonResponse({ correct: false, correctIndex: 1 }))

    render(<App />)
    await userEvent.click(await screen.findByRole('button', { name: 'Gone' }))

    expect(await screen.findByText(/Yanlış!/)).toBeInTheDocument()
    expect(screen.getByTestId('score')).toHaveTextContent('0')
  })

  it('backend hatasında hata mesajı gösterir', async () => {
    fetchMock.mockResolvedValueOnce(jsonResponse({}, 500))

    render(<App />)

    expect(await screen.findByRole('alert')).toHaveTextContent(/Backend'e ulaşılamadı/)
  })
})
