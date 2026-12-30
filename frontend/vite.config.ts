import { defineConfig } from 'vite'

// Savanna.API runs on its own port (see 2_Savanna.API/Properties/launchSettings.json).
// The dev server forwards API and SignalR calls to it, so the browser sees one origin and needs no CORS
const apiUrl = 'http://localhost:5180'

export default defineConfig({
  server: {
    proxy: {
      '/api': apiUrl,
      '/hubs': { target: apiUrl, ws: true },
    },
  },
})
