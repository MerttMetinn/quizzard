import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import { createMemoryRouter, RouterProvider } from 'react-router'
import { routes } from '../routes'

/**
 * Uygulamayı verilen adreste, gerçek sağlayıcılarla (router + TanStack Query) render eder.
 * Her test kendi QueryClient'ını alır: önbellek testler arasında taşınmaz, yeniden deneme kapalı.
 * Dönen `router` ile testler o anki adresi kontrol edebilir (router.state.location.pathname).
 */
export function renderApp(route = '/') {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  })
  const router = createMemoryRouter(routes, { initialEntries: [route] })

  const result = render(
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  )
  return { ...result, router }
}

export function jsonResponse(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}
