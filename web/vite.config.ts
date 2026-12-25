import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

// Em desenvolvimento, a API é a da demonstração (dotnet run -- demo). Na versão final, o próprio servidor em C# entrega estes arquivos.
export default defineConfig({
  plugins: [react()],
  server: { port: 5173, proxy: { '/api': process.env.API ?? 'http://localhost:5081' } },
  build: { outDir: '../api/wwwroot', emptyOutDir: true, assetsInlineLimit: 0 },
});
