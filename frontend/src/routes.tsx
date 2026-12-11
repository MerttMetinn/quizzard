import type { RouteObject } from 'react-router'
import { Layout } from './components/Layout'
import { DesignPage, HostPreviewPage, PlayerPreviewPage } from './pages/DesignPage'
import { HostLobbyPage } from './pages/HostLobbyPage'
import { JoinPage } from './pages/JoinPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { EditPackPage, NewPackPage } from './pages/PackEditorPage'
import { PackPlayPage } from './pages/PackPlayPage'
import { PacksPage } from './pages/PacksPage'
import { PlayPage } from './pages/PlayPage'
import { PlayerLobbyPage } from './pages/PlayerLobbyPage'

/**
 * Uygulamanın sayfa haritası. Nesne olarak tanımlanıyor çünkü "data router" (createBrowserRouter)
 * bunu istiyor; data router da kaydedilmemiş değişiklik uyarısı (useBlocker) için gerekli.
 * Router ve QueryClient sağlayıcıları main.tsx'te (testlerde test/render.tsx'te).
 */
export const routes: RouteObject[] = [
  {
    element: <Layout />,
    children: [
      { index: true, element: <PlayPage /> },
      { path: 'packs', element: <PacksPage /> },
      { path: 'packs/new', element: <NewPackPage /> },
      { path: 'packs/:id/edit', element: <EditPackPage /> },
      { path: 'packs/:id/play', element: <PackPlayPage /> },
      { path: 'katil', element: <JoinPage /> },
      { path: 'katil/:code', element: <JoinPage /> },
      { path: 'tasarim', element: <DesignPage /> },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
  // Düzen önizlemeleri uygulama kabuğu olmadan, tam ekran açılır.
  { path: 'tasarim/host', element: <HostPreviewPage /> },
  { path: 'tasarim/oyuncu', element: <PlayerPreviewPage /> },
  // Oda ekranları da tam ekran: host TV'de, oyuncu telefonda.
  { path: 'oda/:code/host', element: <HostLobbyPage /> },
  { path: 'oda/:code', element: <PlayerLobbyPage /> },
]
