import { QueryClient } from '@tanstack/react-query'

export function createQueryClient() {
  return new QueryClient({
    defaultOptions: {
      queries: {
        // Paket listesi gibi veriler sık değişmez: 30 sn boyunca "taze" sayılır, sekmeye dönünce
        // gereksiz yere tekrar çekilmez.
        staleTime: 30_000,
        retry: 1,
      },
    },
  })
}
