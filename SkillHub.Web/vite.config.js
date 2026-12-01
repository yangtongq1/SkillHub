import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'

export default defineConfig({
  plugins: [vue()],
  server: {
    port: 5173,
    host: '127.0.0.1',   // 显式绑定 IPv4 回环（默认 [::1] 会导致 localhost 解析到 127.0.0.1 时连不上）
    // 开发时反代到本地 OWIN self-host（显式 IPv4，避免 localhost 解析差异）
    proxy: {
      '/api': {
        target: 'http://127.0.0.1:8090',
        changeOrigin: true
      }
    }
  },
  build: {
    outDir: 'dist'
  }
})
