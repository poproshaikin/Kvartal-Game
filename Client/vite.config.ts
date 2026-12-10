import { defineConfig } from 'vite';

// The game server runs separately; the dev server forwards to it.
export default defineConfig({
  server: {
    proxy: {
      '/map': 'http://localhost:5080',
      '/areas': 'http://localhost:5080',
      '/ws': { target: 'ws://localhost:5080', ws: true },
    },
  },
});
