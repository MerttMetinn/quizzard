/** Backend'in hata gövdesi (RFC 9457 ProblemDetails). Doğrulama hatalarında `errors` alan bazlı mesajları taşır. */
export interface ProblemDetails {
  title?: string
  status?: number
  detail?: string
  errors?: Record<string, string[]>
}

export class ApiError extends Error {
  readonly status: number
  readonly problem: ProblemDetails | null

  constructor(status: number, statusText: string, problem: ProblemDetails | null) {
    super(`İstek başarısız: ${status} ${statusText}`)
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }
}

export async function request<T>(input: string, init?: RequestInit): Promise<T> {
  const response = await fetch(input, init)
  if (!response.ok) {
    throw new ApiError(response.status, response.statusText, await readProblem(response))
  }
  if (response.status === 204) {
    return undefined as T
  }
  return (await response.json()) as T
}

/** JSON gövdeli istek (POST/PUT) için kısayol. */
export function sendJson<T>(input: string, method: 'POST' | 'PUT', body: unknown): Promise<T> {
  return request<T>(input, {
    method,
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  })
}

async function readProblem(response: Response): Promise<ProblemDetails | null> {
  try {
    return (await response.json()) as ProblemDetails
  } catch {
    return null
  }
}
