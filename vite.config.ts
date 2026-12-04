import { defineConfig } from 'vite';

export default defineConfig({
  base: './',
  build: { target: 'es2020' },
  test: { include: ['tests/**/*.test.ts'], testTimeout: 60000 },
} as any);
