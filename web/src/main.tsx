import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter, Route, Routes } from 'react-router'
import { Toaster } from 'sonner'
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
      <Toaster theme="system" position="bottom-right" richColors closeButton />
    </BrowserRouter>
  </StrictMode>,
)
