import { defineConfig, loadEnv } from 'vite'

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), 'TOKSEED_')
  const target = process.env.TOKSEED_API_TARGET || env.TOKSEED_API_TARGET || 'http://127.0.0.1:5187'
  const proxy = {
    '/api': {
      target, changeOrigin: true,
      configure(server) {
        server.on('error', (_error, _request, response) => {
          if (!response || !('writeHead' in response) || response.headersSent || response.writableEnded) return
          response.writeHead(502, { 'Content-Type': 'application/problem+json' })
          response.end(JSON.stringify({ status: 502, detail: 'API недоступен. Проверьте запуск backend и адрес прокси.' }))
        })
      },
    },
  }
  return { server: { proxy }, preview: { proxy } }
})
