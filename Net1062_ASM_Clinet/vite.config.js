import { fileURLToPath, URL } from 'node:url';
import { defineConfig } from 'vite';
import vue from '@vitejs/plugin-vue';

export default defineConfig({
  plugins: [vue()],

  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url))
    }
  },

  server: {
    port: 5173,
    proxy: {
      // Proxy API: /api -> https://localhost:7119/
      '/api': {
        target: 'https://localhost:7119/',
        changeOrigin: true,
        secure: false
      },
      // Proxy Ảnh: /uploads -> https://localhost:7119/
      '/uploads': {
        target: 'https://localhost:7119/',
        changeOrigin: true,
        secure: false
      }
    }
  }
});
