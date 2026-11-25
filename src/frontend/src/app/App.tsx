import { Route, Routes } from 'react-router'
import { HomePage } from '@/features/home/HomePage'
import { AppShell } from './AppShell'
import { NotFoundPage } from './NotFoundPage'

// Lab routes (for example /labs/chunking) are added when each lab is implemented.
export function App() {
  return (
    <Routes>
      <Route element={<AppShell />}>
        <Route index element={<HomePage />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  )
}
