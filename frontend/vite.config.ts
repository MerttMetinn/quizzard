import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

// Geliştirmede /api isteklerini backend'e yönlendiriyoruz; böylece CORS ayarına gerek kalmıyor.
// Docker içinde çalışırken API_PROXY_TARGET ile hedef değiştirilebilir.
const apiTarget = process.env.API_PROXY_TARGET ?? 'http://localhost:5080'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': apiTarget,
      '/health': apiTarget,
      // SignalR: WebSocket yükseltmesi de yönlendirilsin.
      '/hubs': { target: apiTarget, ws: true },
    },
  },
  test: {
    environment: 'jsdom',
    setupFiles: ['./src/test/setup.ts'],
    css: false,
  },
})
