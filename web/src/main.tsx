import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter, Route, Routes } from 'react-router'
import { Toaster } from 'sonner'
import '@fontsource-variable/inter/index.css'
import '@fontsource-variable/jetbrains-mono/index.css'
import './tokens.css'
import './index.css'
import App from './App.tsx'
import { AccessUpdated } from './repositories/RepositoryAccess.tsx'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BrowserRouter>
      <Routes>
        <Route path="/github/setup" element={<AccessUpdated />} />
        <Route path="*" element={<App />} />
      </Routes>
      <Toaster
        theme="system"
        position="top-right"
        closeButton
        toastOptions={{
          style: {
            background: 'var(--surface)',
            borderColor: 'var(--line)',
            boxShadow: 'var(--shadow-float)',
            color: 'var(--ink)',
            fontFamily: 'var(--font-sans)',
          },
        }}
      />
    </BrowserRouter>
  </StrictMode>,
)
