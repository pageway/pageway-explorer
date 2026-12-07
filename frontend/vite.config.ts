import { defineConfig } from 'vite';
import { svelte } from '@sveltejs/vite-plugin-svelte';

const gateway = 'http://127.0.0.1:17174';

export default defineConfig({
  plugins: [svelte()],
  server: {
    strictPort: true,
    port: 5174,
    proxy: { '/api': gateway, '/pageway': gateway },
  },
  build: { target: 'es2022', sourcemap: false },
});
