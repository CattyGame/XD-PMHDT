import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import { BrowserRouter } from 'react-router-dom'
import ApplicationRoutes from './routes/ApplicationRoutes'
import BackendSessionProvider from './auth/BackendSessionProvider'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BackendSessionProvider>
      <BrowserRouter>
        <ApplicationRoutes />
      </BrowserRouter>
    </BackendSessionProvider>
  </StrictMode>,
)
