import { defineConfig, loadEnv } from 'vite';
import react from '@vitejs/plugin-react';

// En desarrollo, todo lo que empiece con /api se reenvía a la API de .NET.
// Así el navegador siempre habla con el mismo origen y no hace falta configurar CORS.
// Si tu API usa otro puerto, crea frontend/.env.local con: API_URL=http://localhost:XXXX
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '');
  const apiUrl = env.API_URL || 'http://localhost:5080';

  return {
    plugins: [react()],
    server: {
      port: 5173,
      proxy: {
        '/api': { target: apiUrl, changeOrigin: true }
      }
    }
  };
});
