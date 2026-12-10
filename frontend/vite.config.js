import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { existsSync, readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { loadEnv } from 'vite'

export default defineConfig(({ mode, command }) => {
  const env = loadEnv(mode, process.cwd(), '')
  const pfxPath = env.VITE_HTTPS_PFX_PATH
  const pfxPassphrase = env.REBOOT_LOCAL_HTTPS_PFX_PASSPHRASE || undefined
  const pfxFile = pfxPath ? resolve(process.cwd(), pfxPath) : undefined
  const https = pfxFile && existsSync(pfxFile)
    ? { pfx: readFileSync(pfxFile), passphrase: pfxPassphrase }
    : undefined

  if (command === 'serve' && !https) {
    console.warn('REBOOT local HTTPS certificate is unavailable; Vite is starting over HTTP. Login and authenticated API actions require HTTPS. Run the documented dotnet dev-certs commands from the repository root, then restart Vite.')
  }

  return {
    plugins: [react(), tailwindcss()],
    server: {
      host: 'localhost',
      https,
    },
  }
})
