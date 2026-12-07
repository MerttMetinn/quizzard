/** Backend'e JSON isteği atar; 2xx dışındaki yanıtlarda hata fırlatır. */
export async function request<T>(input: string, init?: RequestInit): Promise<T> {
  const response = await fetch(input, init)
  if (!response.ok) {
    throw new Error(`İstek başarısız: ${response.status} ${response.statusText}`)
  }
  return (await response.json()) as T
}
