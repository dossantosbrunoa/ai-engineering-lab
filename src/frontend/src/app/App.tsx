import type { ReactElement } from 'react'
import { Route, Routes } from 'react-router'
import { ChunkingLabPage } from '@/features/chunking/ChunkingLabPage'
import { HomePage } from '@/features/home/HomePage'
import { TextEmbeddingsLabPage } from '@/features/text-embeddings/TextEmbeddingsLabPage'
import { TokenEmbeddingsLabPage } from '@/features/token-embeddings/TokenEmbeddingsLabPage'
import { TokenizationLabPage } from '@/features/tokenization/TokenizationLabPage'
import { HybridSearchLabPage } from '@/features/hybrid-search/HybridSearchLabPage'
import { LanguageModelInferenceLabPage } from '@/features/language-model-inference/LanguageModelInferenceLabPage'
import { VectorSearchLabPage } from '@/features/vector-search/VectorSearchLabPage'
import { VectorizationLabPage } from '@/features/vectorization/VectorizationLabPage'
import { AppShell } from './AppShell'
import { labs, type LabEntry } from './labs'
import { NotFoundPage } from './NotFoundPage'

const pages: Record<LabEntry['id'], ReactElement> = {
  chunking: <ChunkingLabPage />,
  tokenization: <TokenizationLabPage />,
  vectorization: <VectorizationLabPage />,
  textEmbeddings: <TextEmbeddingsLabPage />,
  vectorSearch: <VectorSearchLabPage />,
  hybridSearch: <HybridSearchLabPage />,
  tokenEmbeddings: <TokenEmbeddingsLabPage />,
  languageModelInference: <LanguageModelInferenceLabPage />,
}

// One route per visible lab (labs.ts). The address of a hidden lab shows the not-found page.
export function App() {
  return (
    <Routes>
      <Route element={<AppShell />}>
        <Route index element={<HomePage />} />
        {labs.map((lab) => (
          <Route key={lab.id} path={lab.path} element={pages[lab.id]} />
        ))}
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  )
}
