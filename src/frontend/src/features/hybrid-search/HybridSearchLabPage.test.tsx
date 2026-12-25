import { existsSync, readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { act, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { changeAppLanguage } from '@/i18n'
import enUS from '@/i18n/locales/en-US/hybridSearch.json'
import ptBR from '@/i18n/locales/pt-BR/hybridSearch.json'
import { renderWithProviders, stubBrowserLanguages } from '@/test/render'
import { findTextErrors, isSearch, isStatus, seedPolling } from './api'
import { corpusCommands } from './corpusCommands'
import { HybridSearchLabPage } from './HybridSearchLabPage'
import type { HybridResult, LexicalResult, SearchResponse, SeedProgress, StatusResponse, VectorResult } from './types'

// Fetch is mocked in these tests: every status, passage, score and time below is an invented test value, not a
// measurement. Real runs are checked by the backend's opt-in PostgreSQL tests and by the manual review.

type Language = 'en-US' | 'pt-BR'
const resources = { 'en-US': enUS, 'pt-BR': ptBR }

// Git may check text files out with CRLF line endings on Windows (core.autocrlf).
const repositoryFile = (path: string) => readFileSync(resolve(process.cwd(), '../..', path), 'utf8').replaceAll('\r\n', '\n')

const source = (id: string) => ({
  sourceId: id,
  articleId: '1',
  title: `Fixture article ${id}`,
  sourceUrl: `https://example.org/w/index.php?oldid=${id.length}`,
  language: id.startsWith('pt') ? 'pt' : 'en',
  theme: 'astronomy',
  paragraphIndex: 0,
  datasetSource: 'wikipedia-revisions',
  datasetSnapshot: '2025-01-01T00:00:00Z',
  datasetRevision: '123',
})

const idle: SeedProgress = { running: false, expected: null, committed: 0, cancelRequested: false, error: null }

const examples = [
  { id: 'en-01', text: 'Caloris Planitia', language: 'en', category: 'exact' as const },
  { id: 'pt-10', text: 'Qual é a potência instalada da usina de Itaipu?', language: 'pt', category: 'no-relevant' as const },
]

const status = (overrides: Partial<StatusResponse> = {}): StatusResponse => ({
  databaseReachable: true,
  databasePrepared: true,
  corpus: { available: true, errorCode: null, reason: null, count: 30, sha256: 'a'.repeat(64), source: 'wikipedia-revisions', snapshot: '2025-01-01T00:00:00Z', revision: 'c'.repeat(64) },
  collection: { expectedCount: 30, storedCount: 30, corpusSha256: 'a'.repeat(64), modelTag: 'embeddinggemma:300m-qat-q4_0', modelDigest: 'b'.repeat(64), embeddingProfile: 'title: none | text: {content}' },
  model: 'embeddinggemma:300m-qat-q4_0',
  embeddingProfile: 'title: none | text: {content}',
  seed: idle,
  storedCorpusMismatch: false,
  examples,
  examplesUnavailable: null,
  ...overrides,
})

const base = (rank: number, id: string) => ({ rank, id: rank * 10, sourceId: id, source: source(id), textStart: `Invented passage ${id}.` })
const lexical = (rank: number, id: string, score: number): LexicalResult => ({ ...base(rank, id), score, matchedWords: ['caloris'] })
const vector = (rank: number, id: string, distance: number): VectorResult => ({ ...base(rank, id), distance })
const hybrid = (rank: number, id: string, rrfScore: number, lexicalRank: number | null, vectorRank: number | null): HybridResult => ({
  ...base(rank, id),
  rrfScore,
  lexicalRank,
  vectorRank,
})

const searchResponse = (overrides: Partial<SearchResponse> = {}): SearchResponse => ({
  k: 5,
  passages: 30,
  settings: { k1: 1.2, b: 0.75, candidates: 20, rrfConstant: 60 },
  queryProfile: 'task: search result | query: {content}',
  lexical: { searchWords: ['caloris', 'planitia'], notInCollection: ['planitia'], results: [lexical(1, 'en:1:0:a', 3.21), lexical(2, 'en:2:0:b', 1.5)] },
  vector: { results: [vector(1, 'en:3:0:c', 0.31), vector(2, 'en:1:0:a', 0.35)] },
  hybrid: { results: [hybrid(1, 'en:1:0:a', 0.0325, 1, 2), hybrid(2, 'en:3:0:c', 0.0164, null, 1), hybrid(3, 'en:2:0:b', 0.0161, 2, null)] },
  timings: { lexical: 12.5, embedding: 840.25, vector: 3.5, fusion: 0.05 },
  evaluation: null,
  examplesUnavailable: null,
  ...overrides,
})

const evaluated = searchResponse({
  evaluation: {
    exampleId: 'en-01',
    judgments: [
      { sourceId: 'en:1:0:a', grade: 2 },
      { sourceId: 'en:3:0:c', grade: 1 },
    ],
    measures: [
      { method: 'lexical', precision: 0.2, recall: 1, reciprocalRank: 1 },
      { method: 'vector', precision: 0.2, recall: 1, reciprocalRank: 0.5 },
      { method: 'hybrid', precision: 0.2, recall: 1, reciprocalRank: 1 },
    ],
  },
})

const jsonResponse = (body: unknown, httpStatus = 200) =>
  new Response(JSON.stringify(body), { status: httpStatus, headers: { 'Content-Type': 'application/json' } })

const problem = (code: string, httpStatus: number, parameters: Record<string, unknown> | null = null) =>
  jsonResponse({ type: 'about:blank', title: 'Server title that is never shown', status: httpStatus, errors: [{ code, field: null, parameters }] }, httpStatus)

type Handler = (body: Record<string, unknown>) => Response | Promise<Response>

function mockApi(handlers: Record<string, Handler | Handler[]>) {
  const calls: Array<{ path: string; body: Record<string, unknown> }> = []
  vi.stubGlobal(
    'fetch',
    vi.fn<typeof fetch>(async (input, init) => {
      const path = String(input).replace('/api/labs/hybrid-search/', '')
      const body = JSON.parse(String(init?.body ?? '{}')) as Record<string, unknown>
      calls.push({ path, body })
      const entry = handlers[path]
      const handler = Array.isArray(entry) ? (entry[calls.filter((call) => call.path === path).length - 1] ?? entry[entry.length - 1]) : entry
      if (!handler) throw new Error(`Unexpected request to ${path}`)
      return handler(body)
    }),
  )
  return { calls }
}

function renderPage(language: Language = 'en-US') {
  stubBrowserLanguages(language)
  return { user: userEvent.setup(), ...renderWithProviders(<HybridSearchLabPage />) }
}

const about = () => screen.getByRole('region', { name: /^(About this lab|Sobre este lab)$/ })
const searchText = () => screen.findByRole('textbox', { name: /^(Your text|Seu texto)$/ })

beforeEach(() => {
  seedPolling.intervalMs = 0
})

afterEach(() => {
  vi.unstubAllGlobals()
  localStorage.clear()
})

describe('HybridSearchLabPage — educational text', () => {
  /** The About text of one language in the specification, as plain lines, without part headings, tags or Markdown. */
  function specAbout(language: Language) {
    const spec = repositoryFile('docs/labs/LAB-005-hybrid-search.md')
    const start = spec.indexOf(`### ${language}\n`)
    const next = spec.indexOf('\n### ', start + 1)
    return spec
      .slice(start, next)
      .split('\n')
      .slice(1)
      .map((line) => line.trim())
      // Formulas are checked as MathML below; the figure, by its own test.
      .filter((line) => line !== '' && !/^\*\*(Part|Parte) \d/.test(line) && !/^- \[(Figure|Figura|Formula|Fórmula)/.test(line))
      .map((line) => line.replace(/^- /, '').replace(/^\[(Text|Texto)\] /, '').replaceAll('**', ''))
  }

  it.each(['en-US', 'pt-BR'] as const)('shows the subtitle and the About text of the specification (%s)', async (language) => {
    mockApi({ status: () => jsonResponse(status()) })
    renderPage(language)

    expect(screen.getByTestId('lab-subtitle')).toHaveTextContent(resources[language].subtitle)
    const text = about().textContent?.replace(/\s+/g, ' ') ?? ''
    const lines = specAbout(language)
    expect(lines.length).toBeGreaterThanOrEqual(10)
    for (const line of lines) expect(text).toContain(line)
    // Two alternatives, named with the tab names; the vector search of LAB-004 is named inside the hybrid bullet.
    const methodNames = resources[language].labels.methods
    expect([...about().querySelectorAll('[data-about-alternative] > strong')].map((name) => name.textContent)).toEqual([
      `${methodNames.lexical}:`,
      `${methodNames.hybrid}:`,
    ])
    // The formulas are MathML, each centred on its own line, with the translated words.
    const formulas = [...about().querySelectorAll<HTMLElement>('[data-about-formula]')]
    expect(formulas.map((formula) => formula.dataset.aboutFormula)).toEqual(['idf', 'word-score', 'rrf'])
    for (const formula of formulas) {
      expect(formula).toHaveClass('text-center')
      // No scroll container: it showed a scrollbar beside the tall brackets (refinement of 2026-12-10).
      expect(formula.className).not.toMatch(/overflow/)
      expect(formula.querySelector('math[displaystyle="true"] mfrac')).not.toBeNull()
    }
    expect(formulas[0]).toHaveTextContent(language === 'en-US' ? '0.5' : '0,5')
    expect(formulas[1]).toHaveTextContent(resources[language].about.formulas.averageLength)
    expect(formulas[2]).toHaveTextContent(resources[language].about.formulas.position)
    await screen.findByRole('textbox', { name: /^(Your text|Seu texto)$/ })
  })

  it.each([
    ['en-US', 'Fixed example, not a result of your search', 'Position 1A1/61 + 1/62 ≈ 0.0325'],
    ['pt-BR', 'Exemplo fixo, não é resultado da sua busca', 'Posição 1A1/61 + 1/62 ≈ 0,0325'],
  ] as const)('shows the RRF figure with its label and fixed values (%s)', async (language, label, firstItem) => {
    mockApi({ status: () => jsonResponse(status()) })
    renderPage(language)

    const figure = within(about()).getByTestId('rrf-figure')
    expect(figure).toHaveTextContent(label)
    expect(figure).toHaveClass('bg-card')
    // Each combined item wraps without a scroll area (refinement of 2026-12-10): the sum moves below as a whole.
    const first = within(figure).getByTestId('figure-combined').querySelector<HTMLElement>('li')!
    expect(first.textContent).toBe(firstItem)
    expect(first).toHaveClass('flex-wrap')
    expect(figure.querySelector('[class*="overflow"]')).toBeNull()
    expect(first.querySelector('[data-figure-sum]')).toHaveClass('whitespace-nowrap')
    expect([...within(figure).getByTestId('figure-combined').querySelectorAll('ol > li .font-semibold')].map((node) => node.textContent)).toEqual(['A', 'C', 'B', 'D'])
    expect(figure.querySelectorAll('button, a, input, select, [tabindex]')).toHaveLength(0)
    // The visible label names the figure for screen readers; the lists are its description.
    expect(within(about()).getByRole('figure', { name: label })).toBe(figure)
    // Built from aboutExamples.json, the same data as the visible lists.
    expect(figure).toHaveAccessibleDescription(
      {
        'en-US': 'Two lists combined with RRF. Lexical list: A, B, C. Vector list: C, A, D. Combined list: A, C, B, D.',
        'pt-BR': 'Duas listas combinadas com a RRF. Lista lexical: A, B, C. Lista vetorial: C, A, D. Lista combinada: A, C, B, D.',
      }[language],
    )
    await searchText()
  })
})

describe('HybridSearchLabPage — collection and dependencies', () => {
  it('shows the steps that generate a missing corpus, with the README commands unchanged', async () => {
    mockApi({
      status: () =>
        jsonResponse(status({ corpus: { ...status().corpus, available: false, errorCode: 'CORPUS_MISSING', count: 0 }, collection: { ...status().collection, expectedCount: null, storedCount: 0 } })),
    })
    renderPage()

    const steps = await screen.findByTestId('corpus-steps')
    expect(steps).toHaveTextContent(corpusCommands.install)
    expect(steps).toHaveTextContent(corpusCommands.generate)
    const readme = repositoryFile('README.md')
    expect(readme).toContain(corpusCommands.install)
    expect(readme).toContain(corpusCommands.generate)
  })

  it('asks to generate the corpus for a partial collection without it, with no loading button', async () => {
    mockApi({
      status: () =>
        jsonResponse(status({ corpus: { ...status().corpus, available: false, errorCode: 'CORPUS_MISSING', count: 0 }, collection: { ...status().collection, storedCount: 12 } })),
    })
    renderPage()

    expect(await screen.findByTestId('corpus-steps')).toBeInTheDocument()
    expect(screen.getByTestId('seed-progress')).toHaveTextContent(
      '12 of 30 sample passages are stored. Generate the corpus files with the steps above, then continue the loading.',
    )
    // The missing corpus is said once, above: no button can only repeat it.
    expect(screen.queryByRole('button', { name: 'Continue loading' })).toBeNull()
    expect(document.querySelector('[data-section="search"]')).toBeNull()
  })

  it('says at once, in both languages, that passages of another corpus must be reset, and offers no loading or search', async () => {
    const { calls } = mockApi({ status: () => jsonResponse(status({ storedCorpusMismatch: true })) })
    const { i18n } = renderPage()

    expect(await screen.findByTestId('seed-progress')).toHaveTextContent(
      '30 sample passages are stored, but they come from another version of the corpus, so they cannot be completed or searched. Reset LAB-005 as described in README, then load the sample passages again.',
    )
    expect(screen.queryByRole('button', { name: /Load sample passages|Continue loading/ })).toBeNull()
    expect(document.querySelector('[data-section="search"]')).toBeNull()
    await act(async () => changeAppLanguage(i18n, 'pt-BR'))
    expect(screen.getByTestId('seed-progress')).toHaveTextContent(
      'Há 30 trechos de exemplo gravados, mas eles vêm de outra versão do corpus; por isso, não podem ser completados nem pesquisados.',
    )
    expect(calls.some((call) => call.path === 'seed/start')).toBe(false)
  })

  it('says how to start the database when it is not reachable', async () => {
    mockApi({ status: () => jsonResponse(status({ databaseReachable: false, databasePrepared: false })) })
    renderPage('pt-BR')

    expect(await screen.findByTestId('dependencies')).toHaveTextContent(ptBR.dependencies.databaseUnavailable)
    expect(screen.queryByRole('textbox', { name: 'Seu texto' })).toBeNull()
  })

  it('prepares the database, then loads the passages in the background and hides the search until they are all stored', async () => {
    const api = mockApi({
      status: [
        () => jsonResponse(status({ databasePrepared: false, collection: { ...status().collection, expectedCount: null, storedCount: 0 } })),
        () => jsonResponse(status({ collection: { ...status().collection, expectedCount: null, storedCount: 0 } })),
        () => jsonResponse(status()),
      ],
      setup: () => jsonResponse(status({ collection: { ...status().collection, expectedCount: null, storedCount: 0 } })),
      'seed/start': () => jsonResponse({ ...idle, running: true, expected: 30, committed: 0 }),
      'seed/progress': [() => jsonResponse({ ...idle, running: true, expected: 30, committed: 16 }), () => jsonResponse({ ...idle, expected: 30, committed: 30 })],
    })
    const { user } = renderPage()

    await user.click(await screen.findByRole('button', { name: 'Prepare database' }))
    await user.click(await screen.findByRole('button', { name: 'Load sample passages' }))
    expect(await screen.findByTestId('seed-progress')).toHaveTextContent('Loading in the background')
    expect(screen.queryByRole('textbox', { name: 'Your text' })).toBeNull()
    expect(await searchText()).toBeInTheDocument()
    expect(screen.queryByRole('region', { name: 'Collection' })).toBeNull()
    expect(api.calls.map((call) => call.path)).toContain('seed/progress')
  })

  it('offers to continue a partial loading', async () => {
    mockApi({ status: () => jsonResponse(status({ collection: { ...status().collection, storedCount: 12 } })) })
    renderPage('pt-BR')

    expect(await screen.findByRole('button', { name: 'Continuar carregando' })).toBeInTheDocument()
    expect(screen.getByTestId('seed-progress')).toHaveTextContent('12 de 30 trechos de exemplo carregados.')
  })
})

describe('HybridSearchLabPage — search', () => {
  it('fills the text from an example, notes an edited example and keeps the raw example text in both languages', async () => {
    mockApi({ status: () => jsonResponse(status()) })
    const { user, i18n } = renderPage()

    const select = await screen.findByRole('combobox', { name: 'Example searches' })
    expect(within(select).getByRole('option', { name: 'Caloris Planitia (Exact name or number)' })).toBeInTheDocument()
    await user.selectOptions(select, 'pt-10')
    expect(await searchText()).toHaveValue('Qual é a potência instalada da usina de Itaipu?')
    expect(screen.queryByTestId('edited-example')).toBeNull()

    await user.type(await searchText(), '!')
    expect(screen.getByTestId('edited-example')).toHaveTextContent(enUS.search.editedExample)

    await act(async () => changeAppLanguage(i18n, 'pt-BR'))
    expect(await searchText()).toHaveValue('Qual é a potência instalada da usina de Itaipu?!')
    expect(screen.getByTestId('edited-example')).toHaveTextContent(ptBR.search.editedExample)
    expect(within(screen.getByRole('combobox', { name: 'Buscas de exemplo' })).getByRole('option', { name: 'Caloris Planitia (Nome ou número exato)' })).toBeInTheDocument()
  })

  it.each([
    ['en-US', 'The example searches are not available: the file was judged for another collection. The search still works.'],
    ['pt-BR', 'As buscas de exemplo não estão disponíveis: o arquivo foi julgado para outra coleção. A busca continua funcionando.'],
  ] as const)('says why the examples are unavailable (%s)', async (language, message) => {
    mockApi({ status: () => jsonResponse(status({ examples: [], examplesUnavailable: 'corpusMismatch' })) })
    renderPage(language)

    expect(await screen.findByTestId('examples-unavailable')).toHaveTextContent(message)
  })

  it('shows the three lists in tabs, the Hybrid tab first, with judgments, measures, inputs and times', async () => {
    const api = mockApi({ status: () => jsonResponse(status()), search: () => jsonResponse(evaluated) })
    const { user } = renderPage()

    await user.selectOptions(await screen.findByRole('combobox', { name: 'Example searches' }), 'en-01')
    await user.click(screen.getByRole('button', { name: 'Search' }))

    const tabs = await screen.findAllByRole('tab')
    expect(tabs.map((tab) => tab.textContent)).toEqual(['Lexical search (BM25)', 'Vector search', 'Hybrid search (RRF)'])
    expect(screen.getByRole('tab', { name: 'Hybrid search (RRF)' })).toHaveAttribute('aria-selected', 'true')
    expect(api.calls.find((call) => call.path === 'search')?.body).toEqual({ text: 'Caloris Planitia', k: 5 })

    const table = screen.getByTestId('results-hybrid')
    expect([...table.querySelectorAll('thead th')].map((cell) => cell.textContent)).toEqual(['Position', 'Article', 'RRF score', 'In lexical', 'In vector', 'Judgment'])
    const rows = within(table).getAllByRole('row').slice(1)
    expect(rows[0]).toHaveTextContent('0.0325')
    expect(rows[0]).toHaveTextContent('Relevant')
    expect(within(rows[1]).getByLabelText('Not among the first 20')).toBeInTheDocument()
    expect(rows[1]).toHaveTextContent('Partially relevant')

    const measures = screen.getByTestId('measures')
    expect(measures).toHaveTextContent('For this example only; one example does not show which method is better.')
    expect(within(measures).getByRole('row', { name: /Vector search/ })).toHaveTextContent('0.2000 1.0000 0.5000'.replaceAll(' ', ''))
    expect(measures.querySelector('[class*="text-lg"], [class*="bg-primary"]')).toBeNull()

    // Small cards below the whole search; the search text, K and the query instruction are not repeated.
    const summary = (key: string) => document.querySelector(`[data-summary="${key}"]`)?.textContent
    expect(['passages', 'k1', 'b', 'candidates', 'rrfConstant', 'notInCollection'].map(summary)).toEqual(['30', '1.2', '0.75', '20', '60', 'planitia'])
    expect(['lexical', 'embedding', 'vector', 'fusion'].map(summary)).toEqual(['12.50 ms', '840.25 ms', '3.50 ms', '0.05 ms'])
    // Only measured values are highlighted; fixed settings and words use the body size (refinement of 2026-12-11).
    const highlighted = [...document.querySelectorAll<HTMLElement>('[data-summary]')].filter((node) => node.classList.contains('text-2xl'))
    expect(highlighted.map((node) => node.dataset.summary)).toEqual(['passages', 'lexical', 'embedding', 'vector', 'fusion'])
    expect(screen.getByTestId('result-summary').closest('[data-section="search"]')).not.toBeNull()
    expect(screen.getByTestId('result-summary').closest('[data-results-row]')).toBeNull()
    expect(document.body).not.toHaveTextContent('task: search result')
    expect(document.body).not.toHaveTextContent('Search text:')
    expect(screen.queryByTestId('outdated')).toBeNull()
  })

  it('keeps the selected tab, the text and the result when the language changes', async () => {
    mockApi({ status: () => jsonResponse(status()), search: () => jsonResponse(searchResponse()) })
    const { user, i18n } = renderPage()

    await user.type(await searchText(), 'caloris planitia')
    await user.click(screen.getByRole('button', { name: 'Search' }))
    await user.click(await screen.findByRole('tab', { name: 'Lexical search (BM25)' }))
    expect(screen.getByTestId('lexical-note')).toHaveTextContent('Only 2 passages contain words of your search.')

    await act(async () => changeAppLanguage(i18n, 'pt-BR'))
    expect(await screen.findByRole('tab', { name: 'Busca lexical (BM25)' })).toHaveAttribute('aria-selected', 'true')
    expect(await searchText()).toHaveValue('caloris planitia')
    expect(screen.getByTestId('lexical-note')).toHaveTextContent('Apenas 2 trechos contêm palavras da sua busca.')
    expect(screen.getByTestId('results-lexical')).toHaveTextContent('3,2100')
    expect(document.querySelector('[data-summary="lexical"]')).toHaveTextContent('12,50 ms')
    expect(document.querySelector('[data-summary="k1"]')).toHaveTextContent('1,2')
  })

  it('notes when the form no longer matches the result shown', async () => {
    mockApi({ status: () => jsonResponse(status()), search: () => jsonResponse(searchResponse()) })
    const { user } = renderPage('pt-BR')

    await user.type(await searchText(), 'caloris')
    await user.click(screen.getByRole('button', { name: 'Buscar' }))
    await screen.findByTestId('results-hybrid')
    expect(screen.queryByTestId('outdated')).toBeNull()

    await user.type(await searchText(), ' planitia')
    expect(screen.getByTestId('outdated')).toHaveTextContent(ptBR.results.outdated)
    await user.clear(await searchText())
    await user.type(await searchText(), 'caloris')
    expect(screen.queryByTestId('outdated')).toBeNull()
    await user.selectOptions(screen.getByRole('combobox', { name: 'Resultados (K)' }), '10')
    expect(screen.getByTestId('outdated')).toHaveTextContent('Este resultado é de uma busca anterior; pressione Buscar para atualizar.')
  })

  it.each([
    [{ searchWords: [], notInCollection: [], results: [] }, 'Your search has no words that the lexical search can compare.'],
    [{ searchWords: ['zzz'], notInCollection: ['zzz'], results: [] }, 'No passage contains words of your search.'],
    [{ searchWords: ['x'], notInCollection: [], results: [lexical(1, 'en:1:0:a', 1)] }, 'Only one passage contains words of your search.'],
  ])('explains a short lexical list', async (lexicalSection, note) => {
    mockApi({ status: () => jsonResponse(status()), search: () => jsonResponse(searchResponse({ lexical: lexicalSection })) })
    const { user } = renderPage()

    await user.type(await searchText(), '!!!')
    await user.click(screen.getByRole('button', { name: 'Search' }))
    await user.click(await screen.findByRole('tab', { name: 'Lexical search (BM25)' }))
    expect(screen.getByTestId('lexical-note')).toHaveTextContent(note)
  })

  it('shows "Not applicable" and the note when the example has no relevant passage', async () => {
    const none = searchResponse({
      evaluation: {
        exampleId: 'pt-10',
        judgments: [],
        measures: (['lexical', 'vector', 'hybrid'] as const).map((method) => ({ method, precision: 0, recall: null, reciprocalRank: null })),
      },
    })
    mockApi({ status: () => jsonResponse(status()), search: () => jsonResponse(none) })
    const { user } = renderPage('pt-BR')

    await user.selectOptions(await screen.findByRole('combobox', { name: 'Buscas de exemplo' }), 'pt-10')
    await user.click(screen.getByRole('button', { name: 'Buscar' }))

    const measures = await screen.findByTestId('measures')
    expect(measures).toHaveTextContent(ptBR.results.measures.noRelevant)
    expect(within(measures).getAllByText('Não se aplica')).toHaveLength(6)
  })

  it('opens a passage tooltip on keyboard focus, with its excerpt, subject and ID', async () => {
    mockApi({ status: () => jsonResponse(status()), search: () => jsonResponse(searchResponse()) })
    const { user } = renderPage()

    await user.type(await searchText(), 'caloris')
    await user.click(screen.getByRole('button', { name: 'Search' }))
    await screen.findByTestId('results-hybrid')
    const link = document.querySelector<HTMLElement>('[data-result-link="en:1:0:a"]')!
    act(() => link.focus())
    const details = await screen.findAllByTestId('result-details')
    expect(details[0]).toHaveTextContent('Invented passage en:1:0:a.')
    expect(details[0]).toHaveTextContent('Astronomy')
    expect(details[0]).toHaveTextContent('en:1:0:a')
  })

  it.each(['en-US', 'pt-BR'] as const)('explains every summary card in a tooltip that opens on keyboard focus (%s)', async (language) => {
    mockApi({ status: () => jsonResponse(status()), search: () => jsonResponse(searchResponse()) })
    const { user } = renderPage(language)

    await user.type(await searchText(), 'caloris')
    await user.click(screen.getByRole('button', { name: language === 'en-US' ? 'Search' : 'Buscar' }))
    await screen.findByTestId('result-summary')
    const { summary } = resources[language].results
    const keys = ['passages', 'k1', 'b', 'candidates', 'rrfConstant', 'notInCollection', 'lexical', 'embedding', 'vector', 'fusion'] as const
    expect([...document.querySelectorAll<HTMLElement>('[data-summary-label]')].map((label) => label.dataset.summaryLabel)).toEqual([...keys])
    for (const key of keys) {
      const button = within(document.querySelector<HTMLElement>(`[data-summary-label="${key}"]`)!).getByRole('button')
      act(() => button.focus())
      expect((await screen.findAllByRole('tooltip'))[0]).toHaveTextContent(summary.help[key])
      act(() => button.blur())
    }
  })

  it.each([
    ['DATABASE_NOT_PREPARED', status({ databasePrepared: false, collection: { ...status().collection, expectedCount: null, storedCount: 0 } }), 'Prepare database'],
    ['COLLECTION_INCOMPLETE', status({ collection: { ...status().collection, storedCount: 12 } }), 'Continue loading'],
  ] as const)('reads the status again after %s, so the Collection section comes back with the error', async (code, after, action) => {
    const { calls } = mockApi({
      status: [() => jsonResponse(status()), () => jsonResponse(after)],
      search: () => problem(code, 409, code === 'COLLECTION_INCOMPLETE' ? { stored: 12, expected: 30 } : null),
    })
    const { user } = renderPage()

    await user.type(await searchText(), 'comet')
    await user.click(screen.getByRole('button', { name: 'Search' }))

    const collection = await screen.findByRole('region', { name: 'Collection' })
    expect(within(collection).getByRole('button', { name: action })).toBeInTheDocument()
    expect(collection.querySelector(`[data-error-code="${code}"]`)).not.toBeNull()
    expect(calls.filter((call) => call.path === 'status')).toHaveLength(2)
    expect(document.querySelector('[data-section="search"]')).toBeNull()
  })

  it('keeps a corpus mismatch in the Search area when the status still shows a complete collection', async () => {
    mockApi({ status: () => jsonResponse(status()), search: () => problem('CORPUS_MISMATCH', 409) })
    const { user } = renderPage()

    await user.type(await searchText(), 'comet')
    await user.click(screen.getByRole('button', { name: 'Search' }))

    const searchSection = document.querySelector<HTMLElement>('[data-section="search"]')!
    expect(await within(searchSection).findByText(enUS.errors.corpusMismatch)).toBeInTheDocument()
    expect(document.querySelector('[data-section="collection"]')).toBeNull()
  })

  it('shows a missing corpus once, at the top, after a search finds the collection gone', async () => {
    const gone = status({
      corpus: { ...status().corpus, available: false, errorCode: 'CORPUS_MISSING', count: 0, sha256: null },
      collection: { expectedCount: null, storedCount: 0, corpusSha256: null, modelTag: null, modelDigest: null, embeddingProfile: null },
    })
    mockApi({ status: [() => jsonResponse(status()), () => jsonResponse(gone)], search: () => problem('CORPUS_MISSING', 409) })
    const { user } = renderPage()

    await user.type(await searchText(), 'comet')
    await user.click(screen.getByRole('button', { name: 'Search' }))

    expect(await screen.findByTestId('dependencies')).toHaveTextContent(enUS.dependencies.corpusMissing)
    expect(await screen.findByRole('region', { name: 'Collection' })).toBeInTheDocument()
    expect(document.querySelector('[data-error-code="CORPUS_MISSING"]')).toBeNull()
  })

  it.each(['CORPUS_MISSING', 'CORPUS_INVALID'])('asks to search again when a complete collection contradicts %s', async (code) => {
    mockApi({ status: () => jsonResponse(status()), search: () => problem(code, 409, code === 'CORPUS_INVALID' ? { reason: 'checksum' } : null) })
    const { user } = renderPage()

    await user.type(await searchText(), 'comet')
    await user.click(screen.getByRole('button', { name: 'Search' }))

    expect(await screen.findByText(enUS.errors.collectionChanged)).toBeInTheDocument()
    expect(document.querySelector(`[data-error-code="${code}"]`)).toBeNull()
  })

  it('asks to search again when the status read after a "not loaded" error shows a complete collection', async () => {
    mockApi({ status: () => jsonResponse(status()), search: () => problem('COLLECTION_INCOMPLETE', 409, { stored: 12, expected: 30 }) })
    const { user } = renderPage()

    await user.type(await searchText(), 'comet')
    await user.click(screen.getByRole('button', { name: 'Search' }))

    expect(await screen.findByText(enUS.errors.collectionChanged)).toBeInTheDocument()
    expect(screen.queryByText('Only 12 of the 30 sample passages are loaded. Continue loading to search.')).toBeNull()
    expect(document.querySelector('[data-section="search"]')).not.toBeNull()
  })

  it('shows the status error when the status cannot be read after a search error', async () => {
    mockApi({
      status: [() => jsonResponse(status()), () => problem('DATABASE_UNAVAILABLE', 503)],
      search: () => problem('DATABASE_NOT_PREPARED', 409),
    })
    const { user } = renderPage()

    await user.type(await searchText(), 'comet')
    await user.click(screen.getByRole('button', { name: 'Search' }))

    expect(await screen.findByText(enUS.errors.databaseUnavailable)).toBeInTheDocument()
    expect(document.querySelector('[data-error-code="DATABASE_NOT_PREPARED"]')).toBeNull()
  })

  it('translates errors and adds that the lexical results are not shown alone when Ollama is missing', async () => {
    mockApi({
      status: [() => jsonResponse(status()), () => jsonResponse(status({ collection: { ...status().collection, storedCount: 12 } }))],
      search: [() => problem('EMBEDDING_SERVICE_UNAVAILABLE', 503), () => problem('COLLECTION_INCOMPLETE', 409, { stored: 12, expected: 30 })],
    })
    const { user } = renderPage('pt-BR')

    await user.type(await searchText(), 'teste')
    await user.click(screen.getByRole('button', { name: 'Buscar' }))
    expect(await screen.findByText(ptBR.errors.serviceUnavailable)).toBeInTheDocument()
    expect(screen.getByText(ptBR.errors.lexicalNotAlone)).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Buscar' }))
    expect(await screen.findByText('Apenas 12 dos 30 trechos de exemplo estão carregados. Continue carregando para buscar.')).toBeInTheDocument()
  })

  it.each([
    ['en-US', 'The sample passages cannot be used: a SHA-256 checksum does not match. See README.'],
    ['pt-BR', 'Os trechos de exemplo não podem ser usados: um checksum SHA-256 não confere. Veja o README.'],
  ] as const)('translates the reason of an invalid corpus returned when the loading starts (%s)', async (language, message) => {
    // The corpus is read when the loading starts (SeedService.PrepareAsync), so this is where the error comes from.
    mockApi({
      status: () => jsonResponse(status({ collection: { ...status().collection, storedCount: 12 } })),
      'seed/start': () => problem('CORPUS_INVALID', 409, { reason: 'checksum' }),
    })
    const { user } = renderPage(language)

    await user.click(await screen.findByRole('button', { name: language === 'en-US' ? 'Continue loading' : 'Continuar carregando' }))
    expect(await screen.findByText(message)).toBeInTheDocument()
  })

  it('checks the text before calling the API', async () => {
    const api = mockApi({ status: () => jsonResponse(status()) })
    const { user } = renderPage()

    await searchText()
    await user.click(screen.getByRole('button', { name: 'Search' }))
    expect(await screen.findByText(enUS.errors.textRequired)).toBeInTheDocument()
    expect(api.calls.map((call) => call.path)).not.toContain('search')
    expect(findTextErrors('a'.repeat(601))[0]?.code).toBe('TEXT_TOO_LONG')
  })
})

describe('HybridSearchLabPage — under the hood and API guards', () => {
  it('lists only backend files that exist', async () => {
    mockApi({ status: () => jsonResponse(status()) })
    renderPage()

    await searchText()
    const paths = [...document.querySelectorAll('li > code')].map((node) => node.textContent ?? '').filter((path) => path.startsWith('src/'))
    expect(paths.length).toBeGreaterThan(5)
    for (const path of paths) {
      expect(path).toMatch(/^src\/backend\/AiEngineeringLab\.(Application\/(UseCases\/HybridSearch|HybridRetrieval)|Domain\/(HybridSearch|Embeddings)|Infrastructure\/(PostgreSql\/HybridSearch|Files\/Wikipedia\/HybridSearch|Ollama))\//)
      expect(existsSync(resolve(process.cwd(), '../..', path)), path).toBe(true)
    }
  })

  it('rejects malformed answers', () => {
    expect(isStatus(status())).toBe(true)
    expect(isStatus({ ...status(), examplesUnavailable: 'other' })).toBe(false)
    expect(isStatus({ ...status(), storedCorpusMismatch: undefined })).toBe(false)
    expect(isStatus({ ...status(), corpus: { ...status().corpus, count: undefined } })).toBe(false)
    expect(isSearch(evaluated)).toBe(true)
    expect(isSearch({ ...searchResponse(), hybrid: { results: [{ ...hybrid(1, 'x', 1, 0, null) }] } })).toBe(false)
    expect(isSearch({ ...searchResponse(), lexical: { searchWords: [], notInCollection: [] } })).toBe(false)
    expect(isSearch({ ...searchResponse(), settings: { k1: 1.2, b: 0.75, candidates: 20 } })).toBe(false)
    expect(isSearch({ ...searchResponse(), timings: { lexical: 1, embedding: 2, vector: '3', fusion: 4 } })).toBe(false)
  })

})
