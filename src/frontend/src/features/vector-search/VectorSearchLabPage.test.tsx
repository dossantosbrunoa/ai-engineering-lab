import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { act, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { changeAppLanguage } from '@/i18n'
import { languageStorageKey } from '@/i18n/languages'
import enUS from '@/i18n/locales/en-US/vectorSearch.json'
import ptBR from '@/i18n/locales/pt-BR/vectorSearch.json'
import { renderWithProviders, stubBrowserLanguages } from '@/test/render'
import { findTextErrors, isSearch, isSeedProgress, isStatus, seedPolling } from './api'
import { corpusCommands } from './corpusCommands'
import { useErrorMessage } from './format'
import {
  apiErrorCodes,
  type MethodResult,
  type SearchResponse,
  type SearchResultItem,
  type SeedProgress,
  type StatusResponse,
} from './types'
import { VectorSearchLabPage } from './VectorSearchLabPage'

// Fetch is mocked in these tests: every status, passage, distance and time below is an invented test value,
// not a measurement. Real runs are checked by the backend's opt-in PostgreSQL tests and by the manual review.

type Language = 'en-US' | 'pt-BR'
const resources = { 'en-US': enUS, 'pt-BR': ptBR }

// Git may check text files out with CRLF line endings on Windows (core.autocrlf).
const repositoryFile = (path: string) => readFileSync(resolve(process.cwd(), '../..', path), 'utf8').replaceAll('\r\n', '\n')

const source = (id: number, language = 'en') => ({
  sourceId: `${language}:${id}:fixture`,
  articleId: String(id),
  title: `Fixture article ${id}`,
  sourceUrl: `https://example.org/wiki/${id}`,
  language,
  datasetSource: 'wikipedia-revisions',
  datasetSnapshot: '2025-01-01T00:00:00Z',
  datasetRevision: 'c'.repeat(64),
})

const idle: SeedProgress = { running: false, targetSize: null, committed: 0, phase: null, indexBuilding: null, cancelRequested: false, error: null }
const loading = (overrides: Partial<SeedProgress> = {}): SeedProgress => ({ ...idle, running: true, targetSize: 100, phase: 'embedding', ...overrides })

const status = (overrides: Partial<StatusResponse> = {}): StatusResponse => ({
  databaseReachable: true,
  databasePrepared: true,
  pgvectorVersion: '0.8.7',
  corpus: {
    available: true,
    errorCode: null,
    reason: null,
    count: 100,
    sha256: 'a'.repeat(64),
    source: 'wikipedia-revisions',
    snapshot: '2025-01-01T00:00:00Z',
    revision: 'c'.repeat(64),
  },
  seedRecords: 100,
  seedRecordsInTarget: 100,
  storedCorpusMismatch: false,
  model: 'embeddinggemma:300m-qat-q4_0',
  embeddingProfile: 'title: none | text: {content}',
  storedModelDigest: 'b'.repeat(64),
  indexes: [
    { method: 'hnsw', ready: true, lists: null, m: 16, efConstruction: 64, sizeBytes: 417792, buildMilliseconds: 124.5, recordCountAtBuild: 100 },
    { method: 'ivfflat', ready: true, lists: 4, m: null, efConstruction: null, sizeBytes: 442368, buildMilliseconds: 58.25, recordCountAtBuild: 100 },
  ],
  seed: idle,
  ...overrides,
})

const item = (rank: number, id: number, distance: number): SearchResultItem => ({
  rank,
  id,
  kind: 'seed',
  textStart: `Invented passage ${id}.`,
  source: source(id, id % 2 === 1 ? 'en' : 'pt'),
  distance,
})

const methodResult = (overrides: Partial<MethodResult> & Pick<MethodResult, 'method' | 'methodUsed'>): MethodResult => ({
  planMatches: true,
  results: [item(1, 14, 0.2221), item(2, 12, 0.3196), item(3, 29, 0.5361)],
  medianMilliseconds: 1.5,
  timedRunsMilliseconds: [1.4, 1.5, 1.6, 1.5, 1.7],
  recall: null,
  missedExactIds: [],
  boundaryTie: false,
  settings: {},
  ...overrides,
})

const searchResponse = (methods: MethodResult[], k = 3): SearchResponse => ({
  k,
  records: 100,
  queryProfile: 'task: search result | query: {content}',
  exactNeighbors: [item(1, 14, 0.2221), item(2, 12, 0.3196), item(3, 29, 0.5361)],
  methods,
})

const jsonResponse = (body: unknown, httpStatus = 200) =>
  new Response(JSON.stringify(body), { status: httpStatus, headers: { 'Content-Type': 'application/json' } })

const problem = (code: string, httpStatus: number, parameters: Record<string, unknown> | null = null, field: string | null = null) =>
  jsonResponse({ type: 'about:blank', title: 'Server title that is never shown', status: httpStatus, errors: [{ code, field, parameters }] }, httpStatus)

type Handler = (body: Record<string, unknown>) => Response | Promise<Response>

/** A fetch double that answers by endpoint; a handler given as a list answers its calls in order (the last repeats). */
function mockApi(handlers: Record<string, Handler | Handler[]>) {
  const calls: Array<{ path: string; body: Record<string, unknown> }> = []
  const fetchMock = vi.fn<typeof fetch>(async (input, init) => {
    const path = String(input).replace('/api/labs/vector-search/', '')
    const body = JSON.parse(String(init?.body ?? '{}')) as Record<string, unknown>
    calls.push({ path, body })
    const entry = handlers[path]
    const handler = Array.isArray(entry) ? (entry[calls.filter((call) => call.path === path).length - 1] ?? entry[entry.length - 1]) : entry
    if (!handler) throw new Error(`Unexpected request to ${path}`)
    return handler(body)
  })
  vi.stubGlobal('fetch', fetchMock)
  return { calls, pathsCalled: () => calls.map((call) => call.path) }
}

const readyApi = (extra: Record<string, Handler | Handler[]> = {}) => mockApi({ status: () => jsonResponse(status()), ...extra })

function renderPage(language: Language = 'en-US') {
  stubBrowserLanguages(language)
  return { user: userEvent.setup(), ...renderWithProviders(<VectorSearchLabPage />) }
}

const about = () => screen.getByRole('region', { name: /^(About this lab|Sobre este lab)$/ })
const errorCodes = () => [...document.querySelectorAll<HTMLElement>('[data-error-code]')].map((element) => element.dataset.errorCode)

const searchText = () => screen.findByRole('textbox', { name: /^(Your text|Seu texto)$/ })

async function typeSearchText(user: ReturnType<typeof userEvent.setup>, text = 'solar energy') {
  await user.type(await searchText(), text)
}

// The page reads the progress of a running loading every 2 s; the tests do not wait that long.
beforeEach(() => {
  seedPolling.intervalMs = 0
})

afterEach(() => {
  vi.unstubAllGlobals()
  localStorage.clear()
})

describe('VectorSearchLabPage — educational text', () => {
  /** The About text of one language in the specification, as plain lines without part headings or Markdown. */
  function specAbout(language: Language) {
    const spec = repositoryFile('docs/labs/LAB-004-vector-search.md')
    const start = spec.indexOf(`### ${language}\n`)
    const end = spec.indexOf('\n## ', start + 1)
    const next = spec.indexOf('\n### ', start + 1)
    return spec
      .slice(start, next > 0 && next < end ? next : end)
      .split('\n')
      .slice(1)
      .filter((line) => line.trim() !== '' && !/^\*\*(Part|Parte) \d/.test(line))
      .map((line) => line.replace(/^- /, '').replaceAll('**', ''))
  }

  it.each(['en-US', 'pt-BR'] as const)('shows the subtitle and the About text of the specification (%s)', async (language) => {
    readyApi()
    renderPage(language)

    expect(screen.getByTestId('lab-subtitle')).toHaveTextContent(resources[language].subtitle)
    const text = about().textContent?.replace(/\s+/g, ' ') ?? ''
    const lines = specAbout(language)
    expect(lines.length).toBeGreaterThanOrEqual(8)
    for (const line of lines) expect(text).toContain(line.replace(/\s+/g, ' '))
    await searchText()
  })

  it('takes the bold method names from the same keys as the method selector', async () => {
    readyApi()
    renderPage()

    const names = [...about().querySelectorAll('[data-about-alternative] > strong:first-child')].map((element) => element.textContent)
    expect(names).toEqual(['Exact search:', 'HNSW:', 'IVFFlat:'])
    const options = [...(await screen.findByRole('combobox', { name: 'Method' })).querySelectorAll('option')].map((option) => option.textContent)
    expect(options).toEqual(['Exact search', 'HNSW', 'IVFFlat', 'Compare all'])
    // The settings of each alternative are explained inside its bullet.
    expect(about().querySelector('[data-about-alternative="hnsw"]')).toHaveTextContent('search effort')
    expect(about().querySelector('[data-about-alternative="ivfflat"]')).toHaveTextContent('lists searched')
  })

  it.each(['en-US', 'pt-BR'] as const)('shows one fixed-example figure inside each method bullet, with its steps in words (%s)', async (language) => {
    readyApi()
    renderPage(language)
    await searchText()
    const figures = resources[language].figures

    for (const method of ['exact', 'hnsw', 'ivfflat']) {
      const figure = about().querySelector<HTMLElement>(`[data-about-alternative="${method}"] figure[data-figure="${method}"]`)
      expect(figure).not.toBeNull()
      // Labelled as a fixed example, not a result of the learner's text, with a key for the search text.
      expect(within(figure!).getByText(figures.fixedExample)).toBeInTheDocument()
      expect(figure!.querySelector('[data-query-key]')).toHaveTextContent(`${figures.words.puppy}: ${figures.queryKey}`)
      // The drawings repeat the text, so only they are hidden from screen readers; nothing is focusable.
      for (const drawing of figure!.querySelectorAll('[data-drawing]')) expect(drawing).toHaveAttribute('aria-hidden', 'true')
      expect(figure!.querySelectorAll('a, button, input, select, textarea, [tabindex]')).toHaveLength(0)
    }

    // The sentence on how the drawings simplify the vectors is shown once, in the first figure only.
    const simplification = figures.simplification.split('{{')[0]!
    const captions = [...about().querySelectorAll('figure > figcaption')].map((caption) => caption.textContent ?? '')
    expect(captions).toHaveLength(3)
    // The fixed-example label comes first in every figure, before the drawing it describes.
    for (const figure of about().querySelectorAll('figure')) expect(figure.firstElementChild?.tagName).toBe('FIGCAPTION')
    expect(captions.map((caption) => caption.includes(simplification))).toEqual([true, false, false])
    // In the first figure, the simplification comes right after the label, before the caption about lines and rings.
    expect(captions[0]!.startsWith(`${figures.fixedExample} ${simplification}`)).toBe(true)

    const text = (method: string) => about().querySelector(`figure[data-figure="${method}"]`)?.textContent ?? ''
    if (language === 'en-US') {
      expect(text('exact')).toContain('with all 11 words, one by one: 11 comparisons.')
      expect(text('exact')).toContain('It keeps the 3 closest, marked with rings: dog, wolf, and cat.')
      expect(text('hnsw')).toContain('the search starts at the entry point, banana, and follows the links while they lead closer to “puppy”: banana → car.')
      expect(text('hnsw')).toContain('starts at wolf and visits wolf → dog → cat, keeping the 3 closest words it has found (search effort = 3).')
      expect(text('hnsw')).toContain('On the way, it also compares fox and hamster, linked words that are farther away, so it does not move to them.')
      expect(text('hnsw')).toContain('with 7 comparisons instead of 11.')
      expect(text('ivfflat')).toContain('Lists searched = 1: the search compares “puppy” with the 4 centers and checks only list 2')
      expect(text('ivfflat')).toContain('misses wolf, which is in a list it did not check. Recall: 0.6667. Comparisons: 7, the centers included.')
      expect(text('ivfflat')).toContain('Lists searched = 2: the search checks lists 2 and 3')
      expect(text('ivfflat')).toContain('Recall: 1.0000. Comparisons: 9, the centers included.')
    } else {
      expect(text('exact')).toContain('Ela fica com as 3 mais próximas, marcadas com anéis: cachorro, lobo e gato.')
      expect(text('hnsw')).toContain('Camada 2, o topo: a busca começa no ponto de entrada, banana')
      expect(text('hnsw')).toContain('Camada 0, a de baixo, onde estão todas as palavras: ela começa em lobo e visita lobo → cachorro → gato')
      expect(text('hnsw')).toContain('No caminho, também compara raposa e hamster, palavras ligadas mais distantes, para as quais não avança.')
      expect(text('hnsw')).toContain('com 7 comparações em vez de 11.')
      expect(text('ivfflat')).toContain('deixa de fora lobo, que está em uma lista não verificada. Recall: 0,6667. Comparações: 7, contando os centros.')
      expect(text('ivfflat')).toContain('a busca verifica as listas 2 e 3')
    }
  })

  it('draws the figures on a 2D plane from the fixed example, each text right below its drawing', async () => {
    readyApi()
    renderPage('pt-BR')
    await searchText()
    const figure = (name: string) => about().querySelector<HTMLElement>(`figure[data-figure="${name}"]`)!
    const values = (root: Element, attribute: string) =>
      [...root.querySelectorAll<HTMLElement>(`[data-${attribute}]`)].map((element) => element.getAttribute(`data-${attribute}`)).filter(Boolean)
    const follows = (first: Element, second: Element) => Boolean(first.compareDocumentPosition(second) & Node.DOCUMENT_POSITION_FOLLOWING)

    // Exact search: one line per word compared and rings on the 3 nearest; no ranking and no circle.
    expect(figure('exact').querySelectorAll('[data-plane="exact"] svg line')).toHaveLength(11)
    expect(values(figure('exact'), 'found')).toEqual(['dog', 'wolf', 'cat'])
    expect(figure('exact').querySelector('[data-rank], [data-circle]')).toBeNull()
    // Every word is named on the drawing; the search text is named in the key above it.
    expect(values(figure('exact'), 'label')).toHaveLength(11)
    expect(values(figure('exact'), 'label')).not.toContain('puppy')

    // HNSW: one block per layer, from the top, each with its drawing and then its own step text.
    const blocks = [...figure('hnsw').querySelectorAll<HTMLElement>('[data-layer-block]')]
    expect(blocks.map((block) => block.dataset.layerBlock)).toEqual(['2', '1', '0'])
    expect(blocks.map((block) => block.querySelector('[data-plane-title]')?.textContent)).toEqual([
      'Camada 2 (topo)',
      'Camada 1',
      'Camada 0 (todas as palavras)',
    ])
    for (const block of blocks) {
      const steps = block.querySelector('[data-figure-steps]')!
      expect(follows(block.querySelector('[data-drawing]')!, steps)).toBe(true)
      expect(steps).toHaveTextContent(`Camada ${block.dataset.layerBlock}`)
    }
    const layer = (n: number) => figure('hnsw').querySelector<HTMLElement>(`[data-plane="layer-${n}"]`)!
    expect(values(layer(2), 'member')).toEqual(['banana', 'car'])
    expect(values(layer(1), 'member')).toEqual(['banana', 'wolf', 'car'])
    expect(values(layer(0), 'member')).toHaveLength(11)
    expect(values(layer(2), 'start')).toEqual(['banana'])
    expect(values(layer(1), 'start')).toEqual(['car'])
    expect(values(layer(0), 'start')).toEqual(['wolf'])
    expect(values(layer(0), 'arrow')).toEqual(['wolf-dog', 'dog-cat'])
    expect(values(layer(2), 'label')).toEqual(['banana', 'car'])
    // The result comes after the last layer.
    expect(follows(blocks[2]!, figure('hnsw').querySelector('[data-figure-result]')!)).toBe(true)

    // IVFFlat: 1 list, then 2 lists, each drawing followed by its own text; numbered lists; no cross.
    const runs = [...figure('ivfflat').querySelectorAll<HTMLElement>('[data-run-block]')]
    expect(runs.map((run) => run.dataset.runBlock)).toEqual(['1', '2'])
    for (const run of runs) {
      expect(follows(run.querySelector('[data-drawing]')!, run.querySelector(`[data-run-text="${run.dataset.runBlock}"]`)!)).toBe(true)
      expect(values(run, 'label').filter((id) => id!.startsWith('list-'))).toEqual(['list-1', 'list-2', 'list-3', 'list-4'])
      expect(run.querySelector('[data-label="list-3"]')).toHaveTextContent('Lista 3')
    }
    expect(figure('ivfflat').querySelector('[data-missed]')).toBeNull()
    expect(values(runs[0]!, 'checked-list')).toEqual(['false', 'true', 'false', 'false'])
    expect(values(runs[1]!, 'checked-list')).toEqual(['false', 'true', 'true', 'false'])
    // A list that is not checked is gray; list 3, where wolf is, turns red when it is checked.
    expect(runs[0]!.querySelector('[data-list="3"]')).toHaveAttribute('data-color', 'gray')
    expect(runs[1]!.querySelector('[data-list="3"]')).toHaveAttribute('data-color', 'text-destructive')
    expect(runs[1]!.querySelector('[data-list="2"]')).not.toHaveAttribute('data-color', 'text-destructive')
    expect(values(runs[0]!, 'checked')).toEqual(['hamster', 'cat', 'dog'])
    expect(values(runs[1]!, 'found')).toEqual(['dog', 'wolf', 'cat'])
  })

  it('uses only the body text size inside the lab (no text-xs, text-sm or text-lg)', async () => {
    readyApi({ search: () => jsonResponse(searchResponse([methodResult({ method: 'exact', methodUsed: 'sequentialScan' })])) })
    const { user } = renderPage()
    await typeSearchText(user)
    await user.click(screen.getByRole('button', { name: 'Search' }))
    await screen.findByTestId('searched-inputs')
    // The per-result details are in a tooltip: open one so its classes are checked too.
    act(() => screen.getAllByRole('link', { name: 'Fixture article 14' })[0]!.focus())
    await screen.findAllByTestId('result-details')

    expect(document.querySelectorAll('.text-xs, .text-sm, .text-lg')).toHaveLength(0)
  })

  it('lists only backend files under the hood', async () => {
    readyApi()
    renderPage()
    await searchText()
    const card = screen.getByRole('region', { name: 'Under the hood' })
    const paths = [...card.querySelectorAll('code')].map((code) => code.textContent).filter((text) => text?.startsWith('src/'))
    expect(paths.length).toBeGreaterThan(0)
    for (const path of paths) {
      expect(path).toMatch(/^src\/backend\/AiEngineeringLab\.(Application\/UseCases\/VectorSearch|Domain\/(VectorSearch|Embeddings)|Infrastructure\/(PostgreSql\/VectorSearch|Files\/Wikipedia\/VectorSearch|Ollama))\//)
      expect(() => repositoryFile(path!)).not.toThrow()
    }
  })
})

describe('VectorSearchLabPage — dependencies and setup', () => {
  it('explains an unreachable database and checks again on request', async () => {
    const api = mockApi({ status: [() => jsonResponse(status({ databaseReachable: false, databasePrepared: false })), () => jsonResponse(status())] })
    const { user } = renderPage()

    const alert = await screen.findByTestId('dependencies')
    expect(alert).toHaveTextContent('The lab database is not reachable')
    expect(screen.queryByRole('heading', { name: 'Collection' })).not.toBeInTheDocument()

    await user.click(within(alert).getByRole('button', { name: 'Check again' }))
    await searchText()
    expect(api.pathsCalled().filter((path) => path === 'status')).toHaveLength(2)
  })

  it('explains a missing or invalid corpus in both languages', async () => {
    mockApi({
      status: () =>
        jsonResponse(
          status({ seedRecords: 0, seedRecordsInTarget: 0, corpus: { ...status().corpus, available: false, errorCode: 'CORPUS_INVALID', reason: 'checksum', count: 0 } }),
        ),
    })
    renderPage('pt-BR')

    expect(await screen.findByTestId('dependencies')).toHaveTextContent('não podem ser usados: um checksum SHA-256 não confere.')
    expect(screen.getByTestId('corpus-steps')).toHaveTextContent('Como gerar os trechos de exemplo')
  })

  it('explains every reason of an invalid corpus in plain words, and shows an unknown one unchanged', async () => {
    const invalid = (reason: string) =>
      status({ seedRecords: 0, seedRecordsInTarget: 0, corpus: { ...status().corpus, available: false, errorCode: 'CORPUS_INVALID', reason, count: 0 } })
    mockApi({ status: [() => jsonResponse(invalid('count')), () => jsonResponse(invalid('future-reason'))] })
    const { user } = renderPage()

    expect(await screen.findByTestId('dependencies')).toHaveTextContent(
      'The sample passages on this computer cannot be used: the number of records differs from the manifest.',
    )
    await user.click(within(screen.getByTestId('dependencies')).getByRole('button', { name: 'Check again' }))
    await waitFor(() => expect(screen.getByTestId('dependencies')).toHaveTextContent('cannot be used: future-reason.'))
    expect(Object.keys(enUS.dependencies.corpusReasons)).toEqual(['manifest', 'checksum', 'line', 'language', 'duplicate', 'count'])
  })

  it('asks for the corpus when a partial collection has no corpus files, and hides the search', async () => {
    mockApi({
      status: () =>
        // Without a corpus, the API counts every stored passage (StatusUseCase.GetAsync). The indexes are built
        // only after the last passage of a loading, so a partial collection has none.
        jsonResponse(
          status({
            seedRecords: 64,
            seedRecordsInTarget: 64,
            corpus: { ...status().corpus, available: false, errorCode: 'CORPUS_MISSING', count: 0 },
            indexes: status().indexes.map((index) => ({ ...index, ready: false })),
          }),
        ),
    })
    renderPage()

    expect(await screen.findByTestId('corpus-steps')).toBeInTheDocument()
    expect(screen.queryByRole('region', { name: 'Search' })).not.toBeInTheDocument()
    // Without the corpus there is no target to count towards and nothing to load from.
    expect(screen.getByTestId('seed-progress')).toHaveTextContent(
      '64 sample passages are stored. The corpus files are needed to continue the loading: generate them with the steps above.',
    )
    expect(screen.queryByRole('button', { name: 'Continue loading' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Load sample passages' })).not.toBeInTheDocument()
  })

  it('says at once, in both languages, that passages of another corpus must be reset, and offers no loading or search', async () => {
    // A collection loaded from another corpus: its passages do not count for the current one, its indexes are ready.
    const api = mockApi({ status: () => jsonResponse(status({ seedRecords: 10000, seedRecordsInTarget: 0, storedCorpusMismatch: true })) })
    const { i18n } = renderPage()

    expect(await screen.findByTestId('seed-progress')).toHaveTextContent(
      '10,000 sample passages are stored, but they come from another version of the corpus, so they cannot be completed or searched. Reset the LAB-004 database as described in README, then load the sample passages again.',
    )
    expect(screen.queryByRole('button', { name: 'Load sample passages' })).not.toBeInTheDocument()
    expect(screen.queryByRole('region', { name: 'Search' })).not.toBeInTheDocument()
    await act(async () => changeAppLanguage(i18n, 'pt-BR'))
    expect(screen.getByTestId('seed-progress')).toHaveTextContent(
      'Há 10.000 trechos de exemplo gravados, mas eles vêm de outra versão do corpus; por isso, não podem ser completados nem pesquisados.',
    )
    expect(api.pathsCalled()).not.toContain('seed/start')
  })

  it('asks for no corpus when the collection is complete without the corpus files', async () => {
    mockApi({
      status: () =>
        jsonResponse(
          status({ seedRecords: 100, seedRecordsInTarget: 100, corpus: { ...status().corpus, available: false, errorCode: 'CORPUS_MISSING', count: 0 } }),
        ),
    })
    renderPage()

    expect(await screen.findByRole('button', { name: 'Search' })).toBeInTheDocument()
    expect(screen.queryByTestId('dependencies')).not.toBeInTheDocument()
    expect(screen.queryByTestId('corpus-steps')).not.toBeInTheDocument()
  })

  it('shows, in both languages, the steps that generate a missing corpus, with the README commands unchanged', async () => {
    const missing = status({ seedRecords: 0, seedRecordsInTarget: 0, corpus: { ...status().corpus, available: false, errorCode: 'CORPUS_MISSING', count: 0 } })
    mockApi({ status: () => jsonResponse(missing) })
    const { i18n } = renderPage()

    const steps = await screen.findByTestId('corpus-steps')
    const items = within(steps).getAllByRole('listitem')
    expect(items.map((step) => step.textContent)).toEqual([
      enUS.dependencies.corpusSteps.node,
      enUS.dependencies.corpusSteps.install + corpusCommands.install,
      enUS.dependencies.corpusSteps.generate + corpusCommands.generate,
      enUS.dependencies.corpusSteps.done,
    ])
    expect(screen.getByTestId('dependencies')).toHaveTextContent(enUS.dependencies.corpusMissing)
    await act(async () => changeAppLanguage(i18n, 'pt-BR'))
    expect(within(steps).getAllByRole('listitem')[0]).toHaveTextContent(ptBR.dependencies.corpusSteps.node)
    expect(within(steps).getByText(corpusCommands.generate)).toBeInTheDocument()

    // The page and the README give the same commands, which are also LAB-005's: the corpus is shared (ADR-014).
    const readme = repositoryFile('README.md')
    for (const command of Object.values(corpusCommands)) expect(readme).toContain(`\n${command}\n`)
    // Features do not import each other, so LAB-005's file is read as text.
    const hybridCommands = repositoryFile('src/frontend/src/features/hybrid-search/corpusCommands.ts')
    for (const command of Object.values(corpusCommands)) expect(hybridCommands).toContain(`'${command}'`)
  })

  it('prepares the database only when the learner asks', async () => {
    const api = mockApi({
      status: [() => jsonResponse(status({ databasePrepared: false, seedRecordsInTarget: 0, seedRecords: 0 })), () => jsonResponse(status({ seedRecordsInTarget: 0, seedRecords: 0 }))],
      setup: () => jsonResponse(status({ seedRecordsInTarget: 0, seedRecords: 0 })),
    })
    const { user } = renderPage()

    await user.click(await screen.findByRole('button', { name: 'Prepare database' }))

    expect(await screen.findByRole('button', { name: 'Load sample passages' })).toBeInTheDocument()
    expect(api.pathsCalled()).toContain('setup')
    expect(screen.getByTestId('seed-progress')).toHaveTextContent('0 of 100 sample passages loaded.')
  })
})

describe('VectorSearchLabPage — collection', () => {
  it('loads in the background, follows the progress, and cancels the loading in the API', async () => {
    let releaseStop: (() => void) | undefined
    const api = mockApi({
      status: () => jsonResponse(status({ seedRecordsInTarget: 0, seedRecords: 0 })),
      'seed/start': () => jsonResponse(loading()),
      'seed/progress': [
        () => jsonResponse(loading({ committed: 64 })),
        () =>
          new Promise<Response>((resolveStop) => {
            releaseStop = () => resolveStop(jsonResponse({ ...idle, targetSize: 100, committed: 64, cancelRequested: true }))
          }),
      ],
      'seed/cancel': () => jsonResponse(loading({ committed: 64, cancelRequested: true })),
    })
    const { user } = renderPage()

    await user.click(await screen.findByRole('button', { name: 'Load sample passages' }))
    await waitFor(() => expect(screen.getByTestId('seed-progress')).toHaveTextContent('Loading in the background: 64 of 100 sample passages…'))
    // While the loading runs, nothing of the search is shown.
    expect(screen.queryByRole('region', { name: 'Search' })).not.toBeInTheDocument()
    expect(screen.queryByRole('textbox', { name: 'Your text' })).not.toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Cancel' }))
    expect(await screen.findByText('Stopping the loading…')).toBeInTheDocument()
    await waitFor(() => expect(releaseStop).toBeDefined())
    await act(async () => releaseStop?.())

    await waitFor(() => expect(screen.queryByText('Stopping the loading…')).not.toBeInTheDocument())
    // The collection is still partial, so the search stays hidden.
    expect(screen.queryByRole('region', { name: 'Search' })).not.toBeInTheDocument()
    // There is no size to choose: the loading always stores every passage of the corpus.
    expect(api.calls.find((call) => call.path === 'seed/start')?.body).toEqual({})
    expect(api.pathsCalled().filter((path) => path === 'seed/start')).toHaveLength(1)
    expect(api.pathsCalled()).toContain('seed/cancel')
    expect(api.pathsCalled().at(-1)).toBe('status')
  })

  it('continues a partial loading up to every passage of the corpus, then shows which index the loading builds', async () => {
    const partial = status({ seedRecords: 100, seedRecordsInTarget: 100, corpus: { ...status().corpus, count: 573 }, indexes: status().indexes.map((index) => ({ ...index, ready: false })) })
    const built = { ...status().indexes[0]!, recordCountAtBuild: 573 }
    let releaseBuild: (() => void) | undefined
    const api = mockApi({
      status: [
        () => jsonResponse(partial),
        () => jsonResponse(status({ seedRecords: 573, seedRecordsInTarget: 573, corpus: { ...status().corpus, count: 573 }, indexes: [built, { ...status().indexes[1]!, recordCountAtBuild: 573 }] })),
      ],
      'seed/start': () => jsonResponse(loading({ targetSize: 573, committed: 100 })),
      'seed/progress': [
        () => jsonResponse(loading({ targetSize: 573, committed: 573, phase: 'indexing', indexBuilding: 'hnsw' })),
        () =>
          new Promise<Response>((resolveBuild) => {
            releaseBuild = () => resolveBuild(jsonResponse({ ...idle, targetSize: 573, committed: 573 }))
          }),
      ],
    })
    const { user } = renderPage()

    // There is no size to choose, and a partial collection cannot be searched.
    expect(await screen.findByTestId('seed-progress')).toHaveTextContent('100 of 573 sample passages loaded.')
    expect(screen.queryByRole('combobox')).not.toBeInTheDocument()
    expect(screen.queryByRole('region', { name: 'Search' })).not.toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Continue loading' }))
    await waitFor(() => expect(screen.getByTestId('seed-progress')).toHaveTextContent('All 573 sample passages are loaded. Building the HNSW index…'))
    expect(screen.queryByRole('region', { name: 'Search' })).not.toBeInTheDocument()
    await waitFor(() => expect(releaseBuild).toBeDefined())
    await act(async () => releaseBuild?.())

    // Once everything is loaded and built, the section is no longer needed.
    await waitFor(() => expect(screen.queryByTestId('seed-progress')).not.toBeInTheDocument())
    expect(screen.getByRole('region', { name: 'Search' })).toBeInTheDocument()
    expect(api.calls.filter((call) => call.path === 'seed/start').map((call) => call.body)).toEqual([{}])
  })

  it('follows a loading that was already running when the page opened, also across a language switch', async () => {
    const running = status({ seedRecords: 300, seedRecordsInTarget: 300, corpus: { ...status().corpus, count: 573 }, seed: loading({ targetSize: 573, committed: 300 }) })
    let releaseNext: (() => void) | undefined
    const api = mockApi({
      status: () => jsonResponse(running),
      'seed/progress': [
        () =>
          new Promise<Response>((resolveNext) => {
            releaseNext = () => resolveNext(jsonResponse(loading({ targetSize: 573, committed: 364 })))
          }),
      ],
    })
    const { i18n } = renderPage()

    expect(await screen.findByTestId('seed-progress')).toHaveTextContent('Loading in the background: 300 of 573 sample passages…')
    expect(screen.queryByRole('button', { name: 'Load sample passages' })).not.toBeInTheDocument()
    expect(screen.queryByRole('region', { name: 'Search' })).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Cancel' })).toBeInTheDocument()
    await act(async () => changeAppLanguage(i18n, 'pt-BR'))
    expect(screen.getByTestId('seed-progress')).toHaveTextContent('Carregando em segundo plano: 300 de 573 trechos de exemplo…')
    await waitFor(() => expect(releaseNext).toBeDefined())
    await act(async () => releaseNext?.())
    await waitFor(() => expect(screen.getByTestId('seed-progress')).toHaveTextContent('364 de 573'))
    expect(api.pathsCalled().filter((path) => path === 'seed/start')).toHaveLength(0)
  })

  it('shows, localized, the error that stopped the last loading, and keeps the Collection section', async () => {
    const stopped = status({ seedRecords: 64, seedRecordsInTarget: 64, seed: { ...idle, targetSize: 100, committed: 64, error: { code: 'EMBEDDING_TIMEOUT', field: null, parameters: null } } })
    mockApi({ status: () => jsonResponse(stopped) })
    renderPage('pt-BR')

    const box = await screen.findByTestId('seed-error')
    expect(box).toHaveTextContent(ptBR.errors.timeout)
    expect(errorCodes()).toEqual(['EMBEDDING_TIMEOUT'])
    expect(screen.getByRole('button', { name: 'Continuar carregando' })).toBeInTheDocument()
  })

  it('shows a refused start next to the Collection section', async () => {
    mockApi({
      status: () => jsonResponse(status({ seedRecords: 0, seedRecordsInTarget: 0 })),
      'seed/start': () => problem('OPERATION_BUSY', 409),
    })
    const { user } = renderPage()

    await user.click(await screen.findByRole('button', { name: 'Load sample passages' }))
    await waitFor(() => expect(errorCodes()).toEqual(['OPERATION_BUSY']))
  })

  it('offers no collection size: the target is every passage of the corpus', async () => {
    mockApi({ status: () => jsonResponse(status({ seedRecords: 500, seedRecordsInTarget: 500, corpus: { ...status().corpus, count: 573 }, indexes: status().indexes.map((index) => ({ ...index, ready: false })) })) })
    renderPage('pt-BR')
    await screen.findByTestId('seed-progress')

    expect(screen.queryByRole('combobox')).not.toBeInTheDocument()
    expect(screen.getByTestId('seed-progress')).toHaveTextContent('500 de 573 trechos de exemplo carregados.')
  })

  it('takes the bound of the lists searched from the index, not from a fixed value', async () => {
    readyApi({
      status: () =>
        jsonResponse(
          status({
            seedRecords: 10000,
            seedRecordsInTarget: 10000,
            corpus: { ...status().corpus, count: 10000 },
            indexes: [status().indexes[0]!, { ...status().indexes[1]!, lists: 10, recordCountAtBuild: 10000 }],
          }),
        ),
    })
    const { user } = renderPage()
    await searchText()
    await user.selectOptions(screen.getByRole('combobox', { name: 'Method' }), 'ivfflat')

    expect(screen.getByRole('spinbutton', { name: 'Lists searched' })).toHaveAttribute('max', '10')
    expect(screen.getByText('At most 10, the number of lists of the IVFFlat index.')).toBeInTheDocument()
    expect(document.querySelector('[data-index="ivfflat"]')).toHaveTextContent('Number of lists: 10. Built with 10,000 records.')
  })

  it('offers no way to add texts or choose a stored record', async () => {
    const api = readyApi()
    renderPage()
    await searchText()

    expect(screen.queryByRole('button', { name: 'Add text' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Use as reference' })).not.toBeInTheDocument()
    expect(api.pathsCalled()).toEqual(['status'])
  })

  it('hides the Collection section and the Search heading once every passage is loaded and the indexes are built', async () => {
    readyApi()
    renderPage('pt-BR')
    await searchText()

    expect(document.querySelector('[data-section="collection"]')).toBeNull()
    expect(screen.queryByTestId('seed-progress')).not.toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Coleção' })).not.toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Busca' })).not.toBeInTheDocument()
    // The search keeps its name for assistive technology, and the Indexes section stays.
    expect(screen.getByRole('region', { name: 'Busca' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Índices' })).toBeInTheDocument()
  })

  it('hides the search while the collection is partial', async () => {
    mockApi({ status: () => jsonResponse(status({ seedRecordsInTarget: 40, seedRecords: 40 })) })
    renderPage()

    expect(await screen.findByTestId('seed-progress')).toHaveTextContent('40 of 100 sample passages loaded.')
    expect(screen.getByRole('heading', { name: 'Collection' })).toBeInTheDocument()
    expect(screen.queryByRole('region', { name: 'Search' })).not.toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Search' })).not.toBeInTheDocument()
    // The index information stays.
    expect(screen.getByRole('heading', { name: 'Indexes' })).toBeInTheDocument()
  })
})

describe('VectorSearchLabPage — indexes and search', () => {
  it('shows index state, settings and measurements, below the search, without build buttons', async () => {
    readyApi()
    const { user } = renderPage()
    await searchText()

    const hnsw = document.querySelector('[data-index="hnsw"]') as HTMLElement
    expect(hnsw).toHaveTextContent('Ready. Settings: m = 16, ef_construction = 64. Built with 100 records.')
    expect(document.querySelector('[data-index="ivfflat"]')).toHaveTextContent('Ready. Number of lists: 4. Built with 100 records.')
    expect(screen.getByTestId('size-hnsw')).toHaveTextContent('408 KB')
    expect(screen.getByTestId('build-time-ivfflat')).toHaveTextContent('58.25 ms')
    expect(screen.getByText(enUS.indexes.help)).toBeInTheDocument()
    // Indexes are built by the backend when the sample passages finish loading: nothing to build or rebuild here.
    for (const name of ['Build index', 'Rebuild index']) expect(screen.queryByRole('button', { name })).not.toBeInTheDocument()
    expect(screen.queryByRole('spinbutton', { name: 'Number of lists' })).not.toBeInTheDocument()
    // The index information comes after the search, not before it.
    const search = screen.getByRole('region', { name: 'Search' })
    const indexes = screen.getByRole('heading', { name: 'Indexes' })
    expect(search.compareDocumentPosition(indexes) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()

    const explain = within(hnsw).getByRole('button', { name: 'What is Index size?' })
    await user.tab()
    explain.focus()
    expect(await screen.findAllByText('The space the index takes in the database.')).not.toHaveLength(0)
  })

  it('asks to continue loading when the passages are loaded but an index is missing, in both languages', async () => {
    const missing = status({
      indexes: [
        { method: 'hnsw', ready: false, lists: null, m: null, efConstruction: null, sizeBytes: null, buildMilliseconds: null, recordCountAtBuild: null },
        status().indexes[1]!,
      ],
    })
    const api = mockApi({
      status: [() => jsonResponse(missing), () => jsonResponse(status())],
      'seed/start': () => jsonResponse(loading({ committed: 100, phase: 'indexing' })),
      'seed/progress': () => jsonResponse({ ...idle, targetSize: 100, committed: 100 }),
    })
    const { user, i18n } = renderPage()

    expect(await screen.findByTestId('seed-progress')).toHaveTextContent(
      'All 100 sample passages are loaded, but the indexes are not built yet. Continue loading to build them.',
    )
    expect(document.querySelector('[data-index="hnsw"]')).toHaveTextContent(enUS.indexes.notBuilt)
    await act(async () => changeAppLanguage(i18n, 'pt-BR'))
    expect(screen.getByTestId('seed-progress')).toHaveTextContent('mas os índices ainda não foram construídos')
    await act(async () => changeAppLanguage(i18n, 'en-US'))

    await user.click(screen.getByRole('button', { name: 'Continue loading' }))
    // Once the index is built, the Collection section has nothing left to do and is no longer shown.
    await waitFor(() => expect(screen.queryByTestId('seed-progress')).not.toBeInTheDocument())
    expect(api.pathsCalled().filter((path) => path.startsWith('seed/'))).toEqual(['seed/start', 'seed/progress'])
    expect(screen.queryByRole('button', { name: 'Continue loading' })).not.toBeInTheDocument()
  })

  it('puts Search right after the text, the method on a row of its own and its settings last', async () => {
    readyApi()
    const { user } = renderPage()
    await searchText()
    const body = document.querySelector<HTMLElement>('[data-search-row="body"]')!
    const order = () =>
      [...body.children].map((child) => child.getAttribute('data-field') ?? (child.tagName === 'BUTTON' ? 'search' : child.querySelector('textarea') ? 'text' : '?'))
    const method = screen.getByRole('combobox', { name: 'Method' })

    expect(order()).toEqual(['text', 'search', 'k', 'method', 'efSearch', 'probes'])
    // The method has a row of its own, as wide as the column.
    expect(method.className).toContain('w-full')
    expect(method.className).not.toContain('max-w-')

    await user.selectOptions(method, 'exact')
    expect(order()).toEqual(['text', 'search', 'k', 'method'])
    expect(screen.queryByRole('spinbutton', { name: 'Search effort' })).not.toBeInTheDocument()
    expect(screen.queryByRole('spinbutton', { name: 'Lists searched' })).not.toBeInTheDocument()

    await user.selectOptions(method, 'hnsw')
    expect(order()).toEqual(['text', 'search', 'k', 'method', 'efSearch'])

    await user.selectOptions(method, 'ivfflat')
    expect(order()).toEqual(['text', 'search', 'k', 'method', 'probes'])
    const probes = screen.getByRole('spinbutton', { name: 'Lists searched' })
    expect(probes).toHaveAttribute('max', '4')
    expect(screen.getByText('At most 4, the number of lists of the IVFFlat index.')).toBeInTheDocument()

    // At the maximum, the hint says that every vector is checked.
    await user.clear(probes)
    await user.type(probes, '4')
    expect(screen.getByTestId('checks-all')).toHaveTextContent('With these settings, IVFFlat checks every vector.')

    // The text field has a fixed height and cannot be resized.
    expect(screen.getByTestId('search-text').className).toMatch(/\bh-28\b.*\bresize-none\b|\bresize-none\b.*\bh-28\b/)
  })

  it('keeps the help of the text field in a tooltip that opens on keyboard focus, and describes the field with it', async () => {
    readyApi()
    const { user } = renderPage('pt-BR')
    const textbox = await searchText()

    // Not visible as a paragraph: only in the tooltip and, for screen readers, as the field's description.
    expect(textbox).toHaveAccessibleDescription(ptBR.search.textHelp)
    expect(screen.getByText(ptBR.search.textHelp)).toHaveClass('sr-only')

    await user.tab()
    act(() => screen.getByRole('button', { name: 'Ajuda sobre Seu texto' }).focus())
    // The tooltip adds the text beside the screen-reader copy.
    await waitFor(() => expect(screen.getAllByText(ptBR.search.textHelp).length).toBeGreaterThan(1))
  })

  it('checks the search text before sending it and shows the API errors localized', async () => {
    const api = readyApi({ search: () => problem('EMBEDDING_SERVICE_UNAVAILABLE', 503) })
    const { user } = renderPage()
    const textbox = await searchText()

    await user.click(screen.getByRole('button', { name: 'Search' }))
    expect(screen.getByText('Write a word or a sentence to search for.')).toBeInTheDocument()
    expect(textbox).toHaveAttribute('aria-invalid', 'true')
    expect(api.pathsCalled()).not.toContain('search')

    await user.type(textbox, ' My own sentence ')
    expect(screen.getByText('17 of 600 characters')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Search' }))
    await waitFor(() => expect(errorCodes()).toEqual(['EMBEDDING_SERVICE_UNAVAILABLE']))
    // The text is sent exactly as typed.
    expect(api.calls.find((call) => call.path === 'search')?.body.text).toBe(' My own sentence ')
    expect(screen.getByText('Ollama is not reachable. Start it as described in README.')).toBeInTheDocument()
  })

  it('shows a text error from the API next to the text field', async () => {
    readyApi({ search: () => problem('TEXT_TOO_LONG', 400, { maxLength: 600, actual: 1234 }, 'text') })
    const { user } = renderPage('pt-BR')
    await typeSearchText(user)
    await user.click(screen.getByRole('button', { name: 'Buscar' }))

    expect(await screen.findByText('O texto tem 1.234 caracteres; o limite é 600.')).toBeInTheDocument()
    expect(errorCodes()).toEqual([])
  })

  it('shows each method as a table with position, article and distance, and the excerpt in a tooltip', async () => {
    const response = searchResponse([
      methodResult({ method: 'exact', methodUsed: 'sequentialScan' }),
      methodResult({ method: 'hnsw', methodUsed: 'hnswIndex', recall: 2 / 3, results: [item(1, 12, 0.3196), item(2, 77, 0.663)], missedExactIds: [14] }),
    ])
    readyApi({ search: () => jsonResponse(response) })
    const { user } = renderPage()
    await typeSearchText(user)
    await user.selectOptions(screen.getByRole('combobox', { name: 'Method' }), 'all')
    await user.click(screen.getByRole('button', { name: 'Search' }))
    await screen.findByRole('tab', { name: 'HNSW' })

    // Visible: the attribution sentence, the query instruction and the titles as links; not the excerpts.
    expect(screen.getByTestId('results-attribution')).toHaveTextContent('The results are excerpts of Wikipedia articles')
    expect(screen.getByText('task: search result | query: {content}')).toBeInTheDocument()

    // Exact search: Position, Article, Cosine distance. Approximate methods add the position in the exact search.
    // The headers show short names; the full names are what screen readers get.
    const columnHeaders = (table: HTMLElement) => within(table).getAllByRole('columnheader')
    const headers = (table: HTMLElement) =>
      columnHeaders(table).map((header) => header.getAttribute('aria-label') ?? header.querySelector('.sr-only')?.textContent ?? header.textContent)
    const shortHeaders = (table: HTMLElement) =>
      columnHeaders(table).map((header) => header.querySelector('[aria-hidden="true"]')?.textContent ?? header.textContent)
    const exactTable = screen.getByRole('table', { name: 'Passages found by Exact search' })
    expect(headers(exactTable)).toEqual(['Position', 'Article', 'Cosine distance'])

    await user.click(screen.getByRole('tab', { name: 'HNSW' }))
    const hnsw = document.querySelector('[data-method="hnsw"]') as HTMLElement
    const link = within(hnsw).getByRole('link', { name: 'Fixture article 77' })
    expect(link).toHaveAttribute('href', 'https://example.org/wiki/77')
    expect(link).toHaveAttribute('target', '_blank')
    expect(screen.queryByText('Invented passage 77.')).not.toBeInTheDocument()
    const hnswTable = screen.getByRole('table', { name: 'Passages found by HNSW' })
    expect(headers(hnswTable)).toEqual(['Position', 'Article', 'Cosine distance', 'In exact search'])
    expect(shortHeaders(hnswTable)).toEqual(['Pos.', 'Article', 'Distance', 'In exact'])
    const cells = (row: Element | null) => [...(row?.querySelectorAll('td') ?? [])].map((cell) => cell.textContent)
    expect(cells(hnswTable.querySelector('[data-record-id="12"]'))).toEqual(['1', 'Fixture article 12', '0.3196', '2'])
    // A dash, read as "Not among the exact neighbors", marks a passage that exact search did not find.
    expect(cells(hnswTable.querySelector('[data-record-id="77"]'))).toEqual(['2', 'Fixture article 77', '0.6630', '—Not among the exact neighbors'])
    // The missed exact neighbors are a table too, ordered by their position in the exact search.
    const missedTable = screen.getByRole('table', { name: 'Exact neighbors that HNSW did not find' })
    expect(headers(missedTable)).toEqual(['In exact search', 'Article', 'Cosine distance'])
    expect(shortHeaders(missedTable)).toEqual(['In exact', 'Article', 'Distance'])
    expect(cells(missedTable.querySelector('[data-record-id="14"]'))).toEqual(['1', 'Fixture article 14', '0.2221'])

    // Keyboard focus opens the details: excerpt, language and ID (distance and positions are columns).
    act(() => link.focus())
    const details = (await screen.findAllByTestId('result-details'))[0]!
    expect(details).toHaveTextContent('Invented passage 77.')
    expect(details).toHaveTextContent('LanguageEnglish')
    expect(details).toHaveTextContent('Record ID77')
    expect(details).not.toHaveTextContent('Cosine distance')

    // The column headers explain themselves on keyboard focus.
    act(() => within(hnswTable).getByRole('button', { name: 'What is In exact search?' }).focus())
    expect(await screen.findAllByText(enUS.results.metrics.exactRank.help)).not.toHaveLength(0)
  })

  it('shows the search settings on the left and the results on the right, with a placeholder before the first search', async () => {
    let finish: (value: Response) => void = () => {}
    readyApi({ search: () => new Promise<Response>((resolveSearch) => (finish = resolveSearch)) })
    const { user } = renderPage('pt-BR')
    await searchText()

    const placeholder = document.querySelector<HTMLElement>('[data-result-placeholder]')!
    expect(placeholder).toHaveTextContent(ptBR.search.empty)

    await typeSearchText(user)
    await user.click(screen.getByRole('button', { name: 'Buscar' }))
    // While the search runs, the loading message takes the place of the empty state, in the same box.
    const box = document.querySelector<HTMLElement>('[data-result-placeholder]')!
    expect(within(box).getByRole('status')).toBeInTheDocument()
    expect(box).not.toHaveTextContent(ptBR.search.empty)

    await act(async () => finish(jsonResponse(searchResponse([methodResult({ method: 'exact', methodUsed: 'sequentialScan' })]))))
    expect(await screen.findByTestId('searched-inputs')).toBeInTheDocument()
    expect(document.querySelector('[data-result-placeholder]')).toBeNull()
  })

  it('puts "Your text" in the row of the method tabs, with no results title, and shows Compare all in tabs', async () => {
    readyApi({
      search: () =>
        jsonResponse(
          searchResponse([
            methodResult({ method: 'exact', methodUsed: 'sequentialScan' }),
            methodResult({ method: 'hnsw', methodUsed: 'hnswIndex', recall: 1, settings: { efSearch: 40, m: 16, efConstruction: 64 } }),
            methodResult({ method: 'ivfflat', methodUsed: 'ivfflatIndex', recall: 1, settings: { probes: 2, lists: 4 } }),
          ]),
        ),
    })
    const { user } = renderPage('pt-BR')
    await typeSearchText(user)
    await user.click(screen.getByRole('button', { name: 'Buscar' }))
    await screen.findByRole('tablist', { name: 'Resultados por método' })

    // Row 1 of the grid: the label of the text field and the method names; row 2: the text field and the result.
    const label = document.querySelector('[data-search-row="header"]')!
    const header = document.querySelector('[data-results-row="header"]')!
    expect(label.className).toContain('xl:row-start-1')
    expect(header.className).toContain('xl:row-start-1')
    expect(label).toHaveTextContent('Seu texto')
    expect(document.querySelector('[data-search-row="body"]')!.className).toContain('xl:row-start-2')
    expect(document.querySelector('[data-results-row="body"]')!.className).toContain('xl:row-start-2')
    // No results title and no out-of-date note.
    expect(screen.queryByText('Trechos armazenados mais próximos do seu texto')).not.toBeInTheDocument()
    expect(screen.queryByText(/Desatualizado/)).not.toBeInTheDocument()

    // One tab per method, in order; one table at a time.
    expect(within(header as HTMLElement).getAllByRole('tab').map((tab) => tab.textContent)).toEqual(['Busca exata', 'HNSW', 'IVFFlat'])
    expect(screen.getByRole('tab', { name: 'Busca exata' })).toHaveAttribute('aria-selected', 'true')
    expect(document.querySelectorAll('[data-results-row="body"] table')).toHaveLength(1)
    expect(document.querySelector('[data-method="exact"]')).toHaveTextContent('Tempo de busca')

    // The keyboard moves between tabs.
    screen.getByRole('tab', { name: 'Busca exata' }).focus()
    await user.keyboard('{ArrowRight}')
    expect(screen.getByRole('tab', { name: 'HNSW' })).toHaveAttribute('aria-selected', 'true')
    expect(screen.getByTestId('used-setting-hnsw')).toHaveTextContent('Esforço de busca: 40')
    await user.click(screen.getByRole('tab', { name: 'IVFFlat' }))
    expect(screen.getByTestId('used-setting-ivfflat')).toHaveTextContent('Listas consultadas: 2')
    expect(document.querySelector('[data-method="hnsw"]')).toBeNull()

    // The sentences that apply to every method come once, after the tab panel.
    const notes = document.querySelector('[data-results-row="notes"]')!
    expect(notes).toHaveTextContent('Instrução adicionada antes do seu texto:')
    expect(within(notes as HTMLElement).getByTestId('results-attribution')).toBeInTheDocument()
    expect(document.querySelector('[data-method="ivfflat"]')!.compareDocumentPosition(notes) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
  })

  it('shows the name of the only method, without tabs, when one method ran', async () => {
    readyApi({ search: () => jsonResponse(searchResponse([methodResult({ method: 'hnsw', methodUsed: 'hnswIndex', recall: 1 })])) })
    const { user } = renderPage()
    await typeSearchText(user)
    await user.selectOptions(screen.getByRole('combobox', { name: 'Method' }), 'hnsw')
    await user.click(screen.getByRole('button', { name: 'Search' }))

    const header = await waitFor(() => document.querySelector<HTMLElement>('[data-results-row="header"]')!)
    expect(within(header).getByRole('heading', { name: 'HNSW' })).toBeInTheDocument()
    expect(screen.queryByRole('tablist')).not.toBeInTheDocument()
    expect(document.querySelectorAll('[data-results-row="body"] table')).toHaveLength(1)
  })

  it('compares the methods: positions in the exact search, missed neighbors, recall, time and the method used', async () => {
    const response = searchResponse([
      methodResult({ method: 'exact', methodUsed: 'sequentialScan', medianMilliseconds: 18.527 }),
      methodResult({ method: 'hnsw', methodUsed: 'hnswIndex', recall: 1, medianMilliseconds: 120.05, settings: { efSearch: 40, m: 16, efConstruction: 64 } }),
      methodResult({
        method: 'ivfflat',
        methodUsed: 'ivfflatIndex',
        recall: 1 / 3,
        results: [item(1, 77, 0.663), item(2, 14, 0.2221)],
        missedExactIds: [12, 29],
        boundaryTie: true,
        settings: { probes: 1, lists: 4 },
      }),
    ])
    expect(isSearch(response)).toBe(true)
    const api = readyApi({ search: () => jsonResponse(response) })
    const { user } = renderPage()
    await typeSearchText(user)

    await user.click(screen.getByRole('button', { name: 'Search' }))
    await screen.findByRole('tab', { name: 'HNSW' })

    expect(api.calls.find((call) => call.path === 'search')?.body).toEqual({
      text: 'solar energy',
      k: 10,
      methods: ['exact', 'hnsw', 'ivfflat'],
      efSearch: 40,
      probes: 1,
    })
    const exact = document.querySelector('[data-method="exact"]') as HTMLElement
    expect(exact).toHaveTextContent('Checked every vector')
    expect(screen.getByTestId('time-exact')).toHaveTextContent('18.53 ms')
    expect(within(exact).queryByText('Recall')).not.toBeInTheDocument()

    await user.click(screen.getByRole('tab', { name: 'HNSW' }))
    expect(document.querySelector('[data-method="hnsw"]')).toHaveTextContent('Used the HNSW index')
    expect(screen.getByTestId('recall-hnsw')).toHaveTextContent('1.0000')

    await user.click(screen.getByRole('tab', { name: 'IVFFlat' }))
    const ivfflat = document.querySelector('[data-method="ivfflat"]') as HTMLElement
    expect(screen.getByTestId('recall-ivfflat')).toHaveTextContent('0.3333')
    expect(ivfflat.querySelector('[data-record-id="14"] [data-exact-rank]')).toHaveAttribute('data-exact-rank', '1')
    expect(ivfflat.querySelector('[data-record-id="77"] [data-exact-rank]')).toHaveAttribute('data-exact-rank', '')
    expect([...screen.getByTestId('missed-table-ivfflat').querySelectorAll('[data-record-id]')].map((element) => element.getAttribute('data-record-id'))).toEqual(['12', '29'])
    expect(ivfflat).toHaveTextContent('Returned 2 of 3 neighbors.')
    expect(ivfflat).toHaveTextContent('Some neighbors are tied in distance')
    expect(screen.getByTestId('run-announcement')).toHaveTextContent('Search complete.')
  })

  it('marks a plan that did not use the requested index', async () => {
    readyApi({
      search: () =>
        jsonResponse(searchResponse([methodResult({ method: 'hnsw', methodUsed: 'sequentialScan', planMatches: false, recall: null })])),
    })
    const { user } = renderPage()
    await typeSearchText(user)
    await user.selectOptions(screen.getByRole('combobox', { name: 'Method' }), 'hnsw')
    await user.click(screen.getByRole('button', { name: 'Search' }))

    expect(await screen.findByTestId('plan-mismatch')).toHaveTextContent('The database did not use the requested index, so this time does not describe that index.')
    expect(screen.getByText('Checked every vector')).toBeInTheDocument()
    expect(screen.queryByTestId('recall-hnsw')).not.toBeInTheDocument()
  })

  it('shows the inputs the search used, also after the form changes, and keeps everything on a language switch', async () => {
    readyApi({
      search: () =>
        jsonResponse(
          searchResponse([
            methodResult({ method: 'exact', methodUsed: 'sequentialScan' }),
            methodResult({ method: 'hnsw', methodUsed: 'hnswIndex', recall: 1, settings: { efSearch: 40, m: 16, efConstruction: 64 } }),
            methodResult({ method: 'ivfflat', methodUsed: 'ivfflatIndex', recall: 1, settings: { probes: 1, lists: 4 } }),
          ]),
        ),
    })
    const { user, i18n } = renderPage()
    await typeSearchText(user, 'Kept text')
    await user.click(screen.getByRole('button', { name: 'Search' }))
    await user.click(await screen.findByRole('tab', { name: 'HNSW' }))
    expect(screen.getByTestId('searched-inputs')).toHaveTextContent('Search text: Kept text · Neighbors (K): 3 · Passages in the collection: 100')

    // The form changes after the search: the result still shows what it used, and no out-of-date note appears.
    await user.type(await searchText(), '!')
    await user.selectOptions(screen.getByRole('combobox', { name: 'Neighbors (K)' }), '5')
    await user.clear(screen.getByRole('spinbutton', { name: 'Search effort' }))
    await user.type(screen.getByRole('spinbutton', { name: 'Search effort' }), '90')
    expect(screen.getByTestId('searched-inputs')).toHaveTextContent('Search text: Kept text · Neighbors (K): 3')
    expect(screen.getByTestId('used-setting-hnsw')).toHaveTextContent('Search effort: 40')
    expect(screen.queryByText(/Out of date/)).not.toBeInTheDocument()

    await act(async () => changeAppLanguage(i18n, 'pt-BR'))

    expect(screen.getByRole('tab', { name: 'HNSW' })).toHaveAttribute('aria-selected', 'true')
    expect(screen.getByTestId('searched-inputs')).toHaveTextContent('Texto da busca: Kept text · Vizinhos (K): 3 · Trechos na coleção: 100')
    expect(screen.getByTestId('used-setting-hnsw')).toHaveTextContent('Esforço de busca: 40')
    expect(screen.getByTestId('results-attribution')).toHaveTextContent('Os resultados são trechos de artigos da Wikipedia')
    expect(screen.getByRole('textbox', { name: 'Seu texto' })).toHaveValue('Kept text!')
    expect(screen.getByRole('combobox', { name: 'Método' })).toHaveValue('all')
    expect(document.documentElement.lang).toBe('pt-BR')
    expect(localStorage.getItem(languageStorageKey)).toBe('pt-BR')
  })

  it('shows search errors localized and keeps the settings', async () => {
    readyApi({ search: () => problem('INDEX_NOT_READY', 409, { method: 'ivfflat' }, 'methods') })
    const { user } = renderPage('pt-BR')
    await typeSearchText(user)
    await user.click(screen.getByRole('button', { name: 'Buscar' }))

    await waitFor(() => expect(errorCodes()).toEqual(['INDEX_NOT_READY']))
    expect(screen.getByText('O índice IVFFlat ainda não foi construído. Carregue todos os trechos de exemplo para construí-lo.')).toBeInTheDocument()
    expect(screen.getByRole('combobox', { name: 'Método' })).toHaveValue('all')
  })
})

describe('VectorSearchLabPage — API checks and messages', () => {
  it('checks responses and the learner text with the same rules as the API', () => {
    expect(isStatus(status())).toBe(true)
    expect(isStatus({ ...status(), indexes: [{ method: 'diskann', ready: true }] })).toBe(false)
    expect(isStatus({ ...status(), seed: undefined })).toBe(false)
    // The fields that decide when the search appears are checked too.
    expect(isStatus({ ...status(), storedCorpusMismatch: undefined })).toBe(false)
    expect(isStatus({ ...status(), seedRecords: undefined })).toBe(false)
    expect(isStatus({ ...status(), corpus: { ...status().corpus, count: undefined } })).toBe(false)
    expect(isSeedProgress(loading({ phase: 'indexing', indexBuilding: 'ivfflat' }))).toBe(true)
    expect(isSeedProgress({ ...idle, error: { code: 'EMBEDDING_TIMEOUT' } })).toBe(true)
    expect(isSeedProgress({ ...idle, error: { code: 'SOMETHING_NEW' } })).toBe(false)
    expect(isSeedProgress({ ...idle, phase: 'waiting' })).toBe(false)
    expect(isSearch(searchResponse([methodResult({ method: 'exact', methodUsed: 'sequentialScan' })]))).toBe(true)
    expect(isSearch({ ...searchResponse([]), queryProfile: undefined })).toBe(false)
    expect(findTextErrors(' ')).toEqual([{ code: 'TEXT_REQUIRED', field: 'text' }])
    expect(findTextErrors('x'.repeat(601))).toEqual([{ code: 'TEXT_TOO_LONG', field: 'text', parameters: { maxLength: 600, actual: 601 } }])
    expect(findTextErrors(`a${String.fromCharCode(0xd800)}b`)).toEqual([{ code: 'INVALID_TEXT', field: 'text' }])
    expect(findTextErrors('emoji 😀')).toEqual([])
  })

  it.each(['en-US', 'pt-BR'] as const)('translates every API error code (%s)', async (language) => {
    stubBrowserLanguages(language)
    let messages: string[] = []
    function Probe() {
      const message = useErrorMessage()
      messages = [...apiErrorCodes, 'NETWORK_ERROR' as const, 'UNKNOWN_ERROR' as const].map((code) => message({ code }))
      return null
    }
    renderWithProviders(<Probe />)
    expect(messages).toHaveLength(apiErrorCodes.length + 2)
    for (const message of messages) {
      expect(message).not.toMatch(/^errors\./)
      expect(message.trim()).not.toBe('')
    }
  })

  it.each([
    ['en-US', 'The sample passages cannot be used: a record ID is repeated. See README.'],
    ['pt-BR', 'Os trechos de exemplo não podem ser usados: o ID de um registro se repete. Veja o README.'],
  ] as const)('translates the reason of CORPUS_INVALID (%s)', async (language, expected) => {
    stubBrowserLanguages(language)
    let message = ''
    function Probe() {
      message = useErrorMessage()({ code: 'CORPUS_INVALID', parameters: { reason: 'duplicate' } })
      return null
    }
    renderWithProviders(<Probe />)
    expect(message).toBe(expected)
  })
})
