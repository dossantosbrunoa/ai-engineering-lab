// Mirrors src/backend/AiEngineeringLab.Api/Features/HybridSearch (HybridSearchContracts.cs) and the types of AiEngineeringLab.Domain/HybridSearch that it uses.
// Text lengths are UTF-16 code units, the same unit as String.prototype.length.
import type { ClientErrorCode, LabApiError, LabRunResult } from '@/lib/labApi'

// Must match SearchTextRules, HybridSearchValidator and CorpusPassage in the backend. The API is authoritative.
export const limits = {
  maxTextLength: 600,
  kValues: [5, 10],
  defaultK: 5,
  /** Characters of a stored passage the API sends with each result; a longer passage was cut there. */
  textStartLength: 300,
} as const

/** The three methods, in the order of the About text and of the result tabs. */
export const methods = ['lexical', 'vector', 'hybrid'] as const
export type Method = (typeof methods)[number]

/** Example categories as the API sends them, and their translation keys (search.categories.*). */
export const categoryKeys = {
  exact: 'exact',
  'other-words': 'otherWords',
  'other-language': 'otherLanguage',
  'name-and-other-words': 'nameAndOtherWords',
  'no-relevant': 'noRelevant',
} as const
export type Category = keyof typeof categoryKeys

export const examplesUnavailableReasons = ['missing', 'invalid', 'corpusMismatch', 'unknownPassage', 'collectionNotReady'] as const
export type ExamplesUnavailableReason = (typeof examplesUnavailableReasons)[number]

export interface CorpusStatus {
  available: boolean
  errorCode: string | null
  reason: string | null
  count: number
  sha256: string | null
  source: string | null
  snapshot: string | null
  revision: string | null
}

export interface CollectionStatus {
  expectedCount: number | null
  storedCount: number
  corpusSha256: string | null
  modelTag: string | null
  modelDigest: string | null
  embeddingProfile: string | null
}

export interface ExampleSummary {
  id: string
  text: string
  language: string
  category: Category
}

export interface SeedProgress {
  running: boolean
  expected: number | null
  committed: number
  cancelRequested: boolean
  error: ApiError | null
}

export interface StatusResponse {
  databaseReachable: boolean
  databasePrepared: boolean
  corpus: CorpusStatus
  collection: CollectionStatus
  /** True when the corpus is usable and the stored collection comes from another corpus: it must be reset. */
  storedCorpusMismatch: boolean
  model: string
  embeddingProfile: string
  seed: SeedProgress
  examples: ExampleSummary[]
  examplesUnavailable: ExamplesUnavailableReason | null
}

export interface PassageSource {
  sourceId: string
  articleId: string
  title: string
  sourceUrl: string
  language: string
  theme: string
  paragraphIndex: number
  datasetSource: string
  datasetSnapshot: string
  datasetRevision: string
}

interface ResultBase {
  rank: number
  id: number
  sourceId: string
  source: PassageSource
  textStart: string
}

export interface LexicalResult extends ResultBase {
  score: number
  matchedWords: string[]
}

export interface VectorResult extends ResultBase {
  distance: number
}

export interface HybridResult extends ResultBase {
  rrfScore: number
  lexicalRank: number | null
  vectorRank: number | null
}

export type AnyResult = LexicalResult | VectorResult | HybridResult

export interface JudgedPassage {
  sourceId: string
  grade: 1 | 2
}

export interface MethodMeasures {
  method: Method
  precision: number
  recall: number | null
  reciprocalRank: number | null
}

export interface Evaluation {
  exampleId: string
  judgments: JudgedPassage[]
  measures: MethodMeasures[]
}

export interface SearchResponse {
  k: number
  passages: number
  settings: { k1: number; b: number; candidates: number; rrfConstant: number }
  queryProfile: string
  lexical: { searchWords: string[]; notInCollection: string[]; results: LexicalResult[] }
  vector: { results: VectorResult[] }
  hybrid: { results: HybridResult[] }
  timings: { lexical: number; embedding: number; vector: number; fusion: number }
  evaluation: Evaluation | null
  examplesUnavailable: ExamplesUnavailableReason | null
}

export interface SearchRequest {
  /** The learner's search text, sent unchanged. */
  text: string
  k: number
}

// Stable codes from the API. NETWORK_ERROR and UNKNOWN_ERROR are produced by the frontend.
export const apiErrorCodes = [
  'INVALID_REQUEST',
  'TEXT_REQUIRED',
  'TEXT_TOO_LONG',
  'INVALID_TEXT',
  'K_OUT_OF_RANGE',
  'DATABASE_NOT_PREPARED',
  'CORPUS_MISSING',
  'CORPUS_INVALID',
  'CORPUS_MISMATCH',
  'COLLECTION_INCOMPLETE',
  'EMBEDDING_MODEL_CHANGED',
  'OPERATION_BUSY',
  'DATABASE_UNAVAILABLE',
  'DATABASE_TIMEOUT',
  'EMBEDDING_SERVICE_UNAVAILABLE',
  'EMBEDDING_MODEL_NOT_AVAILABLE',
  'EMBEDDING_TIMEOUT',
  'INVALID_EMBEDDING_RESPONSE',
  'EMBEDDING_FAILED',
  'HYBRID_SEARCH_FAILED',
] as const

// COLLECTION_CHANGED is produced by this page: an error about the collection that the status read just after the
// search no longer confirms (a loading finished meanwhile), so the learner is asked to search again.
export type ApiErrorCode = (typeof apiErrorCodes)[number] | ClientErrorCode | 'COLLECTION_CHANGED'
export type ApiError = LabApiError<ApiErrorCode>
export type Result<Response> = LabRunResult<Response, (typeof apiErrorCodes)[number]>
