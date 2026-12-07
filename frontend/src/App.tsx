import { Route, Routes } from 'react-router'
import { Layout } from './components/Layout'
import { NotFoundPage } from './pages/NotFoundPage'
import { PacksPage } from './pages/PacksPage'
import { PlayPage } from './pages/PlayPage'

/** Uygulamanın sayfa haritası. Router ve QueryClient sağlayıcıları main.tsx'te (testlerde test/render.tsx'te). */
export default function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<PlayPage />} />
        <Route path="packs" element={<PacksPage />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  )
}
