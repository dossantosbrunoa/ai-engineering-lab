// Mirrors src/backend/AiEngineeringLab.Api/Features/VectorSearch (VectorSearchContracts.cs) and the types of AiEngineeringLab.Domain/VectorSearch that it uses.
// Text lengths are UTF-16 code units, the same unit as String.prototype.length.
import type { ClientErrorCode, LabApiError, LabRunResult } from '@/lib/labApi'

// Must match VectorSearchValidator and Neighbor in the backend. The API is authoritative.
export const limits = {
  maxTextLength: 600,
  kValues: [5, 10, 20],
  defaultEfSearch: 40,
  maxEfSearch: 200,
  /** A first bound of the lists searched (the API's MaxIvfflatLists); the actual index gives the real number, 4 here. */
  maxIvfflatLists: 100,
  defaultProbes: 1,
  /** Characters of a stored passage the API sends with each result; a longer passage was cut there. */
  textStartLength: 300,
} as const

export const methods = ['exact', 'hnsw', 'ivfflat'] as const
export type Method = (typeof methods)[number]
export const indexedMethods = ['hnsw', 'ivfflat'] as const
export type IndexedMethod = (typeof indexedMethods)[number]

/** What the method selector offers: one method or all three. */
export const methodChoices = ['exact', 'hnsw', 'ivfflat', 'all'] as const
export type MethodChoice = (typeof methodChoices)[number]

/** Read from the executed plan by the backend. */
export type MethodUsed = 'hnswIndex' | 'ivfflatIndex' | 'sequentialScan' | 'other'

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

export interface IndexStatus {
  method: IndexedMethod
  ready: boolean
  lists: number | null
  m: number | null
  efConstruction: number | null
  sizeBytes: number | null
  buildMilliseconds: number | null
  recordCountAtBuild: number | null
}

export interface StatusResponse {
  databaseReachable: boolean
  databasePrepared: boolean
  pgvectorVersion: string | null
  corpus: CorpusStatus
  seedRecords: number
  /** Stored passages of the current corpus (same ID and corpus SHA-256); every stored passage without a corpus. */
  seedRecordsInTarget: number
  /** True when the corpus is usable and some stored passages come from another corpus: the collection must be reset. */
  storedCorpusMismatch: boolean
  model: string
  embeddingProfile: string
  storedModelDigest: string | null
  indexes: IndexStatus[]
  /** The background loading, so a page opened while it runs can follow it. */
  seed: SeedProgress
}

export type SeedPhase = 'embedding' | 'indexing'

/**
 * The state of the background loading, kept in the API's memory. When it stops, `running` becomes false and `error`
 * keeps the error that stopped it, if any, until the next start.
 */
export interface SeedProgress {
  running: boolean
  /** The passages being loaded: every passage of the corpus. */
  targetSize: number | null
  /** Passages of `targetSize` stored so far. */
  committed: number
  /** Embedding and storing passages, or building the indexes; null when nothing runs. */
  phase: SeedPhase | null
  indexBuilding: IndexedMethod | null
  cancelRequested: boolean
  error: ApiError | null
}

/** Where a stored passage came from: its Wikipedia article and the dataset snapshot. */
export interface RecordSource {
  sourceId: string
  articleId: string
  title: string
  sourceUrl: string
  language: string
  datasetSource: string
  datasetSnapshot: string
  datasetRevision: string
}

export interface SearchResultItem {
  rank: number
  id: number
  kind: string
  /** The start of the stored passage (at most limits.textStartLength characters), unchanged. */
  textStart: string
  /** Null only when a record has incomplete metadata; the page then shows the start of its text instead of a title. */
  source: RecordSource | null
  /** Cosine distance from pgvector's <=> operator: 0 is the same direction, smaller is closer. Not rounded. */
  distance: number
}

export interface MethodResult {
  method: Method
  methodUsed: MethodUsed
  planMatches: boolean
  results: SearchResultItem[]
  medianMilliseconds: number
  timedRunsMilliseconds: number[]
  /** Null for exact search and when the requested index was not used. */
  recall: number | null
  missedExactIds: number[]
  boundaryTie: boolean
  settings: Record<string, number>
}

export interface SearchResponse {
  k: number
  /** How many records were searched. */
  records: number
  /** The instruction the search text was embedded with, for example "task: search result | query: {content}". */
  queryProfile: string
  /** The exact baseline used for recall: the first K, ordered by distance and then by ID. */
  exactNeighbors: SearchResultItem[]
  methods: MethodResult[]
}

export interface SearchRequest {
  /** The learner's search text, sent unchanged. */
  text: string
  k: number
  methods: Method[]
  efSearch?: number
  probes?: number
}

// Stable codes from the API. NETWORK_ERROR and UNKNOWN_ERROR are produced by the frontend.
export const apiErrorCodes = [
  'INVALID_REQUEST',
  'TEXT_REQUIRED',
  'TEXT_TOO_LONG',
  'INVALID_TEXT',
  'K_OUT_OF_RANGE',
  'SEARCH_EFFORT_OUT_OF_RANGE',
  'PROBES_OUT_OF_RANGE',
  'INVALID_METHOD',
  'DATABASE_NOT_PREPARED',
  'CORPUS_MISSING',
  'CORPUS_INVALID',
  'CORPUS_MISMATCH',
  'EMBEDDING_MODEL_CHANGED',
  'INDEX_NOT_READY',
  'NOT_ENOUGH_RECORDS',
  'OPERATION_BUSY',
  'DATABASE_UNAVAILABLE',
  'DATABASE_TIMEOUT',
  'EMBEDDING_SERVICE_UNAVAILABLE',
  'EMBEDDING_MODEL_NOT_AVAILABLE',
  'EMBEDDING_TIMEOUT',
  'INVALID_EMBEDDING_RESPONSE',
  'EMBEDDING_FAILED',
  'VECTOR_DATABASE_FAILED',
] as const

export type ApiErrorCode = (typeof apiErrorCodes)[number] | ClientErrorCode
export type ApiError = LabApiError<ApiErrorCode>
export type Result<Response> = LabRunResult<Response, (typeof apiErrorCodes)[number]>
