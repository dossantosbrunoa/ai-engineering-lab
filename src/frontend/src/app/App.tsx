import { Route, Routes } from 'react-router'
import { ChunkingLabPage } from '@/features/chunking/ChunkingLabPage'
import { HomePage } from '@/features/home/HomePage'
import { TokenizationLabPage } from '@/features/tokenization/TokenizationLabPage'
import { AppShell } from './AppShell'
import { NotFoundPage } from './NotFoundPage'

// One route per implemented lab.
export function App() {
  return (
    <Routes>
      <Route element={<AppShell />}>
        <Route index element={<HomePage />} />
        <Route path="labs/chunking" element={<ChunkingLabPage />} />
        <Route path="labs/tokenization" element={<TokenizationLabPage />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  )
}
