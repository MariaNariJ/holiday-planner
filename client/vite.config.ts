import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      // Forward all /api calls to the .NET API during development
      '/api': {
        target: 'https://localhost:7228',
        changeOrigin: true,
        secure: false,
      },
    },
  },
})