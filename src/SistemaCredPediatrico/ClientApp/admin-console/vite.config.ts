import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import path from 'path';

export default defineConfig({
  plugins: [react()],
  base: '/admin-console/',
  build: {
    outDir: path.resolve(__dirname, '../../wwwroot/admin-console'),
    emptyOutDir: true,
    rollupOptions: {
      output: {
        entryFileNames: 'bundle.js',
        chunkFileNames: 'chunk-[name].js',
        assetFileNames: 'bundle.[ext]'
      }
    }
  },
  server: {
    port: 5173,
    proxy: {
      '/api': 'https://localhost:7001'
    }
  }
});
