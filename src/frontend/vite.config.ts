/// <reference types="vitest/config" />
import { fileURLToPath, URL } from 'node:url'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig, searchForWorkspaceRoot } from 'vite'

// The API runs on loopback during local development; Vite forwards /api calls to it.
const apiTarget = process.env.API_PROXY_TARGET ?? 'http://127.0.0.1:5080'

// datasets/ at the repository root is the single source of truth for sample texts (ADR-005).
// The Docker image mirrors the repository layout, so this relative path works everywhere.
const datasetsDir = fileURLToPath(new URL('../../datasets', import.meta.url))

export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
      '@datasets': datasetsDir,
    },
  },
  server: {
    host: '127.0.0.1',
    port: 5173,
    strictPort: true,
    proxy: {
      '/api': apiTarget,
    },
    // datasets/ is outside the frontend root, so the dev server must be allowed to read it.
    fs: {
      allow: [searchForWorkspaceRoot(process.cwd()), datasetsDir],
    },
  },
  test: {
    environment: 'jsdom',
    setupFiles: ['./src/test/setup.ts'],
    css: false,
    // Interaction tests (typing, tooltips) can take several seconds on slower machines and CI;
    // the 5 s default made them fail by timeout, not by behavior.
    testTimeout: 15_000,
  },
})
