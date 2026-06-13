import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// On GitHub Pages a project site is served from /<repo>/, so the CI sets
// VITE_BASE_PATH (e.g. "/cv-extract/"). Locally it defaults to "/".
// https://vite.dev/config/
export default defineConfig({
  base: process.env.VITE_BASE_PATH || '/',
  plugins: [react()],
})
