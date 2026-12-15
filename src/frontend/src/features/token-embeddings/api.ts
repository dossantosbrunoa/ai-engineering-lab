import { isObject, postLabRequest } from '@/lib/labApi'
import {
  apiErrorCodes,
  type CompareRowsResponse,
  type Result,
  type RunLayersResponse,
  type TokenizeResponse,
} from './types'

export const endpoints = {
  tokenize: '/api/labs/token-embeddings/tokenize',
  compareRows: '/api/labs/token-embeddings/compare-rows',
  runLayers: '/api/labs/token-embeddings/run-layers',
} as const

const isInteger = (value: unknown): value is number => typeof value === 'number' && Number.isInteger(value)
const isNumber = (value: unknown): value is number => typeof value === 'number' && Number.isFinite(value)
const isNumberOrNull = (value: unknown) => value === null || isNumber(value)

const isModel = (value: unknown) =>
  isObject(value) &&
  typeof value.name === 'string' &&
  typeof value.revision === 'string' &&
  isInteger(value.layersRun) &&
  isInteger(value.layersTotal) &&
  isInteger(value.dimension)

const isToken = (value: unknown) =>
  isObject(value) && isInteger(value.position) && isInteger(value.id) && (value.value === null || typeof value.value === 'string')

const isSentence = (value: unknown) =>
  isObject(value) &&
  typeof value.text === 'string' &&
  Array.isArray(value.tokens) &&
  value.tokens.every(isToken) &&
  // Positions are the selection keys: they must run 0, 1, 2, …
  value.tokens.every((token: Record<string, unknown>, index) => token.position === index)

function isTokenizeResponse(value: unknown): value is TokenizeResponse {
  return isObject(value) && isModel(value.model) && isSentence(value.a) && isSentence(value.b) && isInteger(value.maxTokens)
}

function isCompareRowsResponse(value: unknown): value is CompareRowsResponse {
  return (
    isObject(value) &&
    isModel(value.model) &&
    isToken(value.tokenA) &&
    isToken(value.tokenB) &&
    Array.isArray(value.previewA) &&
    value.previewA.every(isNumber) &&
    Array.isArray(value.previewB) &&
    value.previewB.every(isNumber) &&
    Array.isArray(value.tailA) &&
    value.tailA.every(isNumber) &&
    Array.isArray(value.tailB) &&
    value.tailB.every(isNumber) &&
    isNumberOrNull(value.cosine) &&
    typeof value.zeroVector === 'boolean' &&
    typeof value.exactlyIdentical === 'boolean' &&
    isNumber(value.maxAbsDifference)
  )
}

const isState = (value: unknown, index: number) =>
  isObject(value) &&
  value.state === index &&
  isNumberOrNull(value.cosine) &&
  typeof value.exactlyIdentical === 'boolean' &&
  isNumber(value.maxAbsDifference) &&
  isNumberOrNull(value.referenceCosine)

function isRunLayersResponse(value: unknown): value is RunLayersResponse {
  return (
    isObject(value) &&
    isModel(value.model) &&
    isToken(value.tokenA) &&
    isToken(value.tokenB) &&
    (value.reference === null || isToken(value.reference)) &&
    Array.isArray(value.states) &&
    isObject(value.model) &&
    value.states.length === (value.model.layersRun as number) + 1 &&
    value.states.every(isState)
  )
}

/** Sends the two texts as typed. The backend tokenizes them; the page never does. */
export function tokenize(textA: string, textB: string, signal?: AbortSignal): Promise<Result<TokenizeResponse>> {
  return postLabRequest({ endpoint: endpoints.tokenize, body: { textA, textB }, errorCodes: apiErrorCodes, isResponse: isTokenizeResponse, signal })
}

export interface SelectionBody {
  textA: string
  textB: string
  positionA: number
  positionB: number
}

export function compareRows(body: SelectionBody, signal?: AbortSignal): Promise<Result<CompareRowsResponse>> {
  return postLabRequest({ endpoint: endpoints.compareRows, body, errorCodes: apiErrorCodes, isResponse: isCompareRowsResponse, signal })
}

export function runLayers(body: SelectionBody, signal?: AbortSignal): Promise<Result<RunLayersResponse>> {
  return postLabRequest({ endpoint: endpoints.runLayers, body, errorCodes: apiErrorCodes, isResponse: isRunLayersResponse, signal })
}
