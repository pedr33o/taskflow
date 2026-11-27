import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    // Em desenvolvimento, o Vite repassa tudo que começa com /api para o backend.
    // Assim o navegador acha que é tudo um endereço só (e o cookie de login funciona).
    proxy: {
      '/api': 'http://localhost:5218',
    },
  },
  build: {
    // "npm run build" coloca o site pronto dentro do backend, que passa a servir tudo
    outDir: '../backend-csharp/wwwroot',
    emptyOutDir: true,
  },
})
