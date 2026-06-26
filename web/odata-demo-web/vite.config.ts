import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// Proxy de /odata e /api para a API .NET (http://localhost:5259) durante o dev.
export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      '/odata': 'http://localhost:5259',
      '/api': 'http://localhost:5259',
    },
  },
})
