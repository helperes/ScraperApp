import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// The dev server proxies /api to the .NET backend so the SPA can use relative
// URLs. Change the target if your API runs on a different port.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': {
        target: 'http://localhost:5291',
        changeOrigin: true,
      },
    },
  },
})
