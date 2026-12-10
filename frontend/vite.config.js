import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { loadEnv } from 'vite'

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '')
  const pfxPath = env.VITE_HTTPS_PFX_PATH

  return {
    plugins: [react(), tailwindcss()],
    server: {
      host: 'localhost',
      https: pfxPath ? { pfx: readFileSync(resolve(process.cwd(), pfxPath)) } : undefined,
    },
  }
})
