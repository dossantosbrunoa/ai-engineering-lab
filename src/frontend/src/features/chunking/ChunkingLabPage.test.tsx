import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { act, renderHook, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import type { ReactNode } from 'react'
import { I18nextProvider } from 'react-i18next'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { changeAppLanguage, createAppI18n } from '@/i18n'
import { renderWithProviders, stubBrowserLanguages } from '@/test/render'
import { ChunkingLabPage } from './ChunkingLabPage'
import { useErrorMessage } from './format'
import { apiErrorCodes, type ApiError, type ChunkingResponse } from './types'

// Test fixture: the exact API output for the worked example "The cat sat on the mat." with
// size 10 and overlap 3. The backend test ChunkingRunnerTests.WorkedExample_ReturnsExpectedChunksAndMetrics
// asserts the same values against the real implementation. Fetch is mocked in tests only.
const workedExampleResponse: ChunkingResponse = {
  strategy: 'fixed',
  configuration: { chunkSize: 10, overlap: 3 },
  countingUnit: 'utf16-code-unit',
  chunks: [
    { index: 0, start: 0, end: 10, length: 10, overlapWithPrevious: 0, endsMidWord: true, content: 'The cat sa' },
    { index: 1, start: 7, end: 17, length: 10, overlapWithPrevious: 3, endsMidWord: true, content: ' sat on th' },
    { index: 2, start: 14, end: 23, length: 9, overlapWithPrevious: 3, endsMidWord: false, content: ' the mat.' },
  ],
  metrics: {
    textLength: 23,
    chunkCount: 3,
    totalChunkLength: 29,
    coveredLength: 23,
    uncoveredLength: 0,
    repeatedLength: 6,
    redundancyRatio: 6 / 23,
    minChunkLength: 9,
    maxChunkLength: 10,
    averageChunkLength: 29 / 3,
    midWordCuts: 2,
  },
}

const workedExampleText = 'The cat sat on the mat.'

// Same text, size 10, overlap 0: the other worked example asserted by FixedSizeChunkerTests.WorkedExample_English_ProducesDocumentedChunks.
const noOverlapResponse: ChunkingResponse = {
  strategy: 'fixed',
  configuration: { chunkSize: 10, overlap: 0 },
  countingUnit: 'utf16-code-unit',
  chunks: [
    { index: 0, start: 0, end: 10, length: 10, overlapWithPrevious: 0, endsMidWord: true, content: 'The cat sa' },
    { index: 1, start: 10, end: 20, length: 10, overlapWithPrevious: 0, endsMidWord: true, content: 't on the m' },
    { index: 2, start: 20, end: 23, length: 3, overlapWithPrevious: 0, endsMidWord: false, content: 'at.' },
  ],
  metrics: {
    textLength: 23,
    chunkCount: 3,
    totalChunkLength: 23,
    coveredLength: 23,
    uncoveredLength: 0,
    repeatedLength: 0,
    redundancyRatio: 0,
    minChunkLength: 3,
    maxChunkLength: 10,
    averageChunkLength: 23 / 3,
    midWordCuts: 2,
  },
}

// The worked example has no blank line, so the paragraph strategy returns it as one chunk.
const paragraphResponse: ChunkingResponse = {
  strategy: 'paragraph',
  configuration: { chunkSize: null, overlap: null },
  countingUnit: 'utf16-code-unit',
  chunks: [{ index: 0, start: 0, end: 23, length: 23, overlapWithPrevious: 0, endsMidWord: false, content: workedExampleText }],
  metrics: {
    textLength: 23,
    chunkCount: 1,
    totalChunkLength: 23,
    coveredLength: 23,
    uncoveredLength: 0,
    repeatedLength: 0,
    redundancyRatio: 0,
    minChunkLength: 23,
    maxChunkLength: 23,
    averageChunkLength: 23,
    midWordCuts: 0,
  },
}

const cardMetrics = () => [...document.querySelectorAll('[data-metric]')].map((el) => el.getAttribute('data-metric'))
const comparisonRows = () => [...document.querySelectorAll('[data-comparison-metric]')] as HTMLElement[]
const comparisonCell = (metric: string, column: 'previous' | 'current' | 'difference') =>
  document.querySelector(`[data-comparison-metric="${metric}"] [data-col="${column}"]`)

const jsonResponse = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

const problem = (errors: ApiError[]) =>
  jsonResponse({ type: 'about:blank', title: 'Invalid chunking request', status: 400, errors }, 400)

function mockFetch(...responses: Array<Response | Error>) {
  const fetchMock = vi.fn<typeof fetch>()
  for (const response of responses) {
    if (response instanceof Error) fetchMock.mockRejectedValueOnce(response)
    else fetchMock.mockResolvedValueOnce(response)
  }
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

const sentBody = (fetchMock: ReturnType<typeof mockFetch>, call = 0) =>
  JSON.parse(String(fetchMock.mock.calls[call]?.[1]?.body)) as unknown

async function setUpWorkedExampleRun(language: 'en-US' | 'pt-BR' = 'en-US') {
  stubBrowserLanguages(language)
  const user = userEvent.setup()
  const view = renderWithProviders(<ChunkingLabPage />)
  const textarea = screen.getByRole('textbox')
  await user.clear(textarea)
  await user.click(textarea)
  await user.paste(workedExampleText)
  const [chunkSize, overlap] = screen.getAllByRole('spinbutton')
  await user.clear(chunkSize!)
  await user.type(chunkSize!, '10')
  await user.clear(overlap!)
  await user.type(overlap!, '3')
  return { ...view, user, textarea, chunkSize: chunkSize!, overlap: overlap! }
}

const runButton = () => screen.getByRole('button', { name: /^(Run|Executar)$/ })

/** The colored chunk boxes on the right side of the Experiment card. */
const chunkBoxes = () =>
  [...screen.getByRole('region', { name: /^(Chunks returned by the API|Fragmentos retornados pela API)$/ }).querySelectorAll<HTMLElement>('ol > li[data-chunk-index]')]

/** Hovers an element and returns the accessible tooltip that Radix renders for it. */
async function tooltipFor(user: ReturnType<typeof userEvent.setup>, element: HTMLElement) {
  await user.hover(element)
  return screen.findByRole('tooltip')
}

describe('ChunkingLabPage — education', () => {
  it.each([
    [
      'en-US',
      ['About this lab', ['Experiment', 'Under the hood']],
      // Introduction: what chunking is, that many strategies exist, that this introductory lab explores three.
      [/^Chunking is the process of splitting a long text/, /There are many chunking strategies/, /In this introductory lab, we will explore three simple strategies:$/],
      ['Fixed size', 'Paragraphs', 'Sentences'],
      // Use in the flow: a concrete application, prepared in advance, relevant chunks only, other file types, later labs.
      [/^Imagine an AI-powered application/, /prepare the document in advance/, /retrieve only the relevant chunks/, /PDF documents, Word files/, /In later labs/],
      // Conclusion (three paragraphs): trade-off and what to try; the introductory scope and what it cannot prove;
      // then what is still missing and the next lab, without making this lab a requirement for it.
      [/^There is no single way of splitting/, /Fixed size strategy to split it into chunks of 80 characters without overlap/],
      [/^This lab presents the fundamentals of splitting text/, /simplified for teaching/, /More advanced strategies may be explored in later labs/, /no AI model is used here\.$/],
      [/^At the end of this lab/, /each chunk is still text/, /In the next lab, .+ list of numbers/, /splitting the document is not required/],
    ],
    [
      'pt-BR',
      ['Sobre este lab', ['Experimento', 'Por dentro do código']],
      [/^Chunking é dividir um texto longo/, /Existem diversas estratégias de chunking/, /Neste lab introdutório, vamos explorar três estratégias simples:$/],
      ['Tamanho fixo', 'Parágrafos', 'Frases'],
      [/^Imagine uma aplicação de inteligência artificial/, /preparar o documento antecipadamente/, /apenas os fragmentos relevantes/, /documentos PDF, arquivos Word/, /Nos próximos labs/],
      [/^Não existe uma forma de cortar/, /estratégia Tamanho fixo para cortar em fragmentos de 80 caracteres sem overlap/],
      [/^O lab apresenta os fundamentos da fragmentação de textos/, /simplificadas para fins didáticos/, /Estratégias mais avançadas poderão ser exploradas nos próximos labs/, /nenhum modelo de IA é usado aqui\.$/],
      [/^Ao final deste lab/, /cada fragmento ainda é um texto/, /No próximo lab, .+ lista de números/, /dividir o documento não é obrigatório/],
    ],
  ] as const)('shows "About this lab" before the controls in %s', (language, [aboutName, headings], intro, strategyNames, usage, conclusion, scope, nextLab) => {
    stubBrowserLanguages(language)

    renderWithProviders(<ChunkingLabPage />)

    // The introductory text has no visible heading and no card; then the Experiment and Under the hood cards.
    expect(screen.getAllByRole('heading', { level: 2 }).map((heading) => heading.textContent)).toEqual(headings)
    const text = screen.getByTestId('lab-about-text')
    expect(text).toBe(screen.getByRole('region', { name: aboutName }))
    expect(within(text).queryAllByRole('heading')).toHaveLength(0)
    const part = (name: string) => text.querySelector(`[data-about-part="${name}"]`)!
    expect([...text.querySelectorAll('[data-about-part]')].map((el) => el.getAttribute('data-about-part'))).toEqual([
      'introduction',
      'usage',
      'conclusion',
    ])

    // 1. Introduction sentence + one bullet per strategy, with the bold name used by the Configuration radios.
    for (const pattern of intro) expect(part('introduction').querySelector('p')?.textContent).toMatch(pattern)
    const bullets = within(part('introduction') as HTMLElement).getAllByRole('listitem')
    expect(bullets.map((li) => li.querySelector('strong')?.textContent)).toEqual(strategyNames)
    for (const name of strategyNames) expect(screen.getByRole('radio', { name: new RegExp(`^${name}`) })).toBeInTheDocument()
    // Overlap belongs to the fixed-size strategy only: it is described in that bullet and nowhere else in the list.
    expect(bullets[0]).toHaveTextContent(/overlap/i)
    expect(bullets[1]).not.toHaveTextContent(/overlap/i)
    expect(bullets[2]).not.toHaveTextContent(/overlap/i)

    // 2 and 3. Use in the flow; conclusion in three paragraphs (trade-off, introductory scope, next lab).
    for (const pattern of usage) expect(part('usage').textContent).toMatch(pattern)
    const conclusionParagraphs = [...part('conclusion').querySelectorAll('p')].map((p) => p.textContent ?? '')
    expect(conclusionParagraphs).toHaveLength(3)
    for (const pattern of conclusion) expect(conclusionParagraphs[0]).toMatch(pattern)
    for (const pattern of scope) expect(conclusionParagraphs[1]).toMatch(pattern)
    for (const pattern of nextLab) expect(conclusionParagraphs[2]).toMatch(pattern)

    // The UI text is the spec text verbatim (docs/labs/LAB-001-chunking.md, "About this lab").
    const spec = readFileSync(resolve(process.cwd(), '../../docs/labs/LAB-001-chunking.md'), 'utf8').replace(/\r\n/g, '\n')
    expect(spec).toContain(part('introduction').querySelector('p')!.textContent!)
    for (const li of bullets) {
      const name = li.querySelector('strong')!.textContent!
      expect(spec).toContain(`- **${name}**: ${li.textContent!.slice(name.length + 2)}`)
    }
    expect(spec).toContain(part('usage').textContent!)
    for (const paragraph of conclusionParagraphs) expect(spec).toContain(paragraph)

    // The lab title states its introductory nature.
    const title = screen.getByRole('heading', { level: 1 })
    expect(title).toHaveTextContent(language === 'en-US' ? 'LAB-001 — Introduction to Chunking' : 'LAB-001 — Introdução ao Chunking')

    // Subtitle: the practical question, between the title and the About text, in plain words
    // (no term that only the About text explains), and copied verbatim from the spec.
    const subtitle = screen.getByTestId('lab-subtitle')
    expect(subtitle).toHaveTextContent(
      language === 'en-US'
        ? 'Where should a long document be cut into pieces, and what changes when it is cut differently?'
        : 'Onde cortar um documento longo em pedaços, e o que muda quando o corte é feito de outro jeito?',
    )
    expect(title.compareDocumentPosition(subtitle) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    expect(subtitle.compareDocumentPosition(text) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    expect(subtitle.textContent).not.toMatch(/overlap|chunk size|tamanho do fragmento/i)
    expect(spec).toContain(subtitle.textContent!)

    // The optional "How characters are counted" block was removed.
    expect(screen.queryByText(/(How characters are counted|Como os caracteres são contados)/)).not.toBeInTheDocument()
    expect(document.querySelector('details')).toBeNull()
  })

  it('lists only backend files under the hood', () => {
    stubBrowserLanguages('en-US')

    renderWithProviders(<ChunkingLabPage />)

    const underTheHood = screen.getByRole('region', { name: 'Under the hood' })
    const paths = within(underTheHood)
      .getAllByRole('listitem')
      .map((item) => item.querySelector('code')?.textContent)
    expect(paths).toHaveLength(7)
    for (const path of paths) expect(path).toMatch(/^src\/backend\/AiEngineeringLab\.Api\/Features\/Chunking\/(Endpoints|Application|Domain)\/\w+\.cs$/)
  })

  it.each([
    ['en-US', 'Under the hood', /comes from the backend; the page only divides two of its numbers to compute Text volume increase and subtracts the two runs in the comparison\./],
    ['pt-BR', 'Por dentro do código', /vêm do backend; a página só divide dois desses números para calcular o Aumento do volume de texto e subtrai as duas execuções na comparação\./],
  ] as const)('says under the hood which small calculations the page does itself (%s)', (language, cardName, intro) => {
    stubBrowserLanguages(language)

    renderWithProviders(<ChunkingLabPage />)

    // The backend computes every result; the page only derives Text volume increase and the comparison differences.
    expect(within(screen.getByRole('region', { name: cardName })).getByText(intro)).toBeInTheDocument()
  })
})

describe('ChunkingLabPage — sample', () => {
  const samplePath = resolve(process.cwd(), '../../datasets/chunking/sample.txt')

  it('starts with the bundled sample, identical to datasets/chunking/sample.txt, without calling the API', async () => {
    stubBrowserLanguages('en-US')
    const fetchMock = mockFetch()
    const user = userEvent.setup()
    renderWithProviders(<ChunkingLabPage />)
    const fileText = readFileSync(samplePath, 'utf8')
    const textarea = screen.getByRole('textbox')

    expect(fileText).toHaveLength(354)
    expect(fileText).not.toContain('\r')
    expect(textarea).toHaveValue(fileText)

    await user.click(screen.getByRole('button', { name: 'Clear' }))
    expect(textarea).toHaveValue('')
    await user.click(screen.getByRole('button', { name: 'Load sample' }))

    expect(textarea).toHaveValue(fileText)
    expect(screen.getByText('Length: 354 characters')).toBeInTheDocument()
    expect(fetchMock).not.toHaveBeenCalled()
  })
})

describe('ChunkingLabPage — running', () => {
  beforeEach(() => {
    mockFetch(jsonResponse(workedExampleResponse))
  })

  it('sends the exact request and shows the real response', async () => {
    const fetchMock = mockFetch(jsonResponse(workedExampleResponse))
    const { user } = await setUpWorkedExampleRun()

    await user.click(runButton())

    expect(fetchMock).toHaveBeenCalledWith('/api/labs/chunking/run', expect.objectContaining({ method: 'POST' }))
    expect(sentBody(fetchMock)).toEqual({ text: workedExampleText, strategy: 'fixed', chunkSize: 10, overlap: 3 })
    const experiment = within(screen.getByRole('region', { name: 'Experiment' }))
    expect(experiment.queryByText(/Real measurement/)).not.toBeInTheDocument() // Only simulations have a label.

    // Right side: one colored box per chunk, with the exact returned content (whitespace preserved).
    const boxes = chunkBoxes()
    expect(boxes.map((box) => box.dataset.chunkIndex)).toEqual(['0', '1', '2'])
    expect(boxes.map((box) => box.textContent)).toEqual([
      'Chunk 1: The cat sa',
      'Chunk 2: Repeated from the previous chunk:  sa Rest of the chunk: t on th',
      'Chunk 3: Repeated from the previous chunk:  th Rest of the chunk: e mat.',
    ])
    // Overlap: the repeated prefix is marked (underlined, not color alone).
    const overlapMarks = document.querySelectorAll('mark[data-overlap="true"]')
    expect([...overlapMarks].map((mark) => mark.textContent)).toEqual([' sa', ' th'])
    expect(overlapMarks[0]).toHaveClass('underline')

    // Summary cards for the fixed-size strategy: 4 main metrics + the 3 that only apply to it.
    expect(cardMetrics()).toEqual([
      'chunkCount',
      'textLength',
      'totalChunkLength',
      'averageChunkLength',
      'repeatedLength',
      'volumeIncrease',
      'midWordCuts',
    ])
    expect(document.querySelector('[data-metric="chunkCount"]')).toHaveTextContent('3')
    expect(document.querySelector('[data-metric="textLength"]')).toHaveTextContent('23')
    expect(document.querySelector('[data-metric="totalChunkLength"]')).toHaveTextContent('29')
    expect(document.querySelector('[data-metric="averageChunkLength"]')).toHaveTextContent('9.7')
    expect(document.querySelector('[data-metric="repeatedLength"]')).toHaveTextContent('6')
    // (29 − 23) ÷ 23 = 26.1 %
    expect(document.querySelector('[data-metric="volumeIncrease"]')).toHaveTextContent('26.1%')
    expect(document.querySelector('[data-metric="midWordCuts"]')).toHaveTextContent('2')
    // The long metrics table and the comparison (no previous run yet) are not shown.
    expect(screen.queryByRole('table')).not.toBeInTheDocument()
    expect(screen.queryByText('Redundancy')).not.toBeInTheDocument()
  })

  it.each([
    ['paragraph', 'Paragraphs'],
    ['sentence', 'Sentences'],
  ] as const)('hides overlap and cuts inside words for the %s strategy, where they do not apply', async (strategy, radioName) => {
    // The worked example is one paragraph and one sentence, so both strategies return it as one chunk.
    const fetchMock = mockFetch(jsonResponse({ ...paragraphResponse, strategy }))
    const { user } = await setUpWorkedExampleRun()
    await user.click(screen.getByRole('radio', { name: radioName }))
    await user.click(runButton())

    expect(sentBody(fetchMock)).toEqual({ text: workedExampleText, strategy, chunkSize: null, overlap: null })
    expect(cardMetrics()).toEqual(['chunkCount', 'textLength', 'totalChunkLength', 'averageChunkLength'])
    expect(screen.queryByText(/Underlined text is repeated/)).not.toBeInTheDocument()

    const tooltip = await tooltipFor(user, chunkBoxes()[0]!)
    expect(tooltip).toHaveTextContent(/Start\s*0/)
    expect(tooltip).toHaveTextContent(/End\s*23/)
    expect(tooltip).toHaveTextContent(/Length\s*23 characters/)
    expect(tooltip).not.toHaveTextContent(/Overlap/)
    expect(tooltip).not.toHaveTextContent(/Ends inside a word/)
  })

  it('shows the data of each chunk in a tooltip (mouse and keyboard)', async () => {
    mockFetch(jsonResponse(workedExampleResponse))
    const { user } = await setUpWorkedExampleRun()
    await user.click(runButton())

    const tooltip = await tooltipFor(user, chunkBoxes()[1]!)
    expect(tooltip).toHaveTextContent('Chunk 2')
    expect(tooltip).toHaveTextContent(/Start\s*7/)
    expect(tooltip).toHaveTextContent(/End\s*17/)
    expect(tooltip).toHaveTextContent(/Length\s*10 characters/)
    expect(tooltip).toHaveTextContent(/Overlap\s*3 characters/)
    expect(tooltip).toHaveTextContent(/Ends inside a word\s*Yes/)
    // Start and End are explained: positions counted from 0, End is the first position after the chunk.
    expect(tooltip).toHaveTextContent('Positions in the original text, counted from 0. End is the first position after the chunk.')
    await user.unhover(chunkBoxes()[1]!)
  })

  it('makes the chunk list a single Tab stop and moves between boxes with the arrow keys', async () => {
    mockFetch(jsonResponse(workedExampleResponse))
    const { user } = await setUpWorkedExampleRun()
    await user.click(runButton())

    // Roving tabindex: only one box is in the Tab order, so long results do not add many Tab stops.
    expect(chunkBoxes().map((box) => box.getAttribute('tabindex'))).toEqual(['0', '-1', '-1'])
    act(() => chunkBoxes()[0]!.focus())
    expect(await screen.findByRole('tooltip')).toHaveTextContent('Chunk 1')

    await user.keyboard('{ArrowRight}')
    expect(chunkBoxes()[1]).toHaveFocus()
    await user.keyboard('{End}')
    expect(chunkBoxes()[2]).toHaveFocus()
    expect(await screen.findByRole('tooltip')).toHaveTextContent(/Ends inside a word\s*No/)
    await user.keyboard('{ArrowRight}') // stays on the last box
    expect(chunkBoxes()[2]).toHaveFocus()
    await user.keyboard('{ArrowLeft}')
    expect(chunkBoxes()[1]).toHaveFocus()
    await user.keyboard('{Home}')
    expect(chunkBoxes()[0]).toHaveFocus()
    // The box that was focused last is the one Tab returns to.
    await user.keyboard('{End}')
    expect(chunkBoxes().map((box) => box.getAttribute('tabindex'))).toEqual(['-1', '-1', '0'])
  })

  it('uses one text size for the subtitle, the About text and the text inside both cards', async () => {
    mockFetch(jsonResponse(noOverlapResponse), jsonResponse(workedExampleResponse))
    const { user, overlap } = await setUpWorkedExampleRun()
    await user.clear(overlap)
    await user.type(overlap, '0')
    await user.click(runButton())
    await user.clear(overlap)
    await user.type(overlap, '3')
    await user.click(runButton()) // two runs, so the comparison is shown too

    const areas = [
      screen.getByTestId('lab-subtitle'),
      screen.getByTestId('lab-about-text'),
      screen.getByRole('region', { name: 'Experiment' }),
      screen.getByRole('region', { name: 'Under the hood' }),
    ]
    for (const area of areas) {
      const smaller = [area, ...area.querySelectorAll('*')].filter((element) => /\btext-(xs|sm|lg)\b/.test(element.getAttribute('class') ?? ''))
      expect(smaller.map((element) => element.outerHTML.slice(0, 80))).toEqual([])
    }
    // Tooltips also use the body size: the chunk tooltip and a metric explanation. The element with
    // role="tooltip" is a hidden copy for screen readers; the visible box is the tooltip-content slot.
    // Each visible box is picked by its own text, so the check never looks at a tooltip left open.
    const visibleTooltip = (text: RegExp) =>
      [...document.querySelectorAll('[data-slot="tooltip-content"]')].find((element) => text.test(element.textContent ?? ''))
    await user.hover(chunkBoxes()[0]!)
    await waitFor(() => expect(visibleTooltip(/Positions in the original text/)).toHaveClass('text-base'))
    expect(visibleTooltip(/Positions in the original text/)).not.toHaveClass('text-xs')
    await user.unhover(chunkBoxes()[0]!)
    // The summary and the comparison table both have this button; the first one is in the summary.
    await user.hover(screen.getAllByRole('button', { name: 'What does “Chunks” mean?' })[0]!)
    await waitFor(() => expect(visibleTooltip(/How many pieces the text was cut into/)).toHaveClass('text-base'))
    expect(visibleTooltip(/How many pieces the text was cut into/)).not.toHaveClass('text-xs')
  })

  it('starts the keyboard position on the first chunk after every new run', async () => {
    mockFetch(jsonResponse(workedExampleResponse), jsonResponse(workedExampleResponse))
    const { user } = await setUpWorkedExampleRun()
    await user.click(runButton())
    act(() => chunkBoxes()[0]!.focus())
    await user.keyboard('{End}')
    expect(chunkBoxes().map((box) => box.getAttribute('tabindex'))).toEqual(['-1', '-1', '0'])

    await user.click(runButton())

    expect(chunkBoxes().map((box) => box.getAttribute('tabindex'))).toEqual(['0', '-1', '-1'])
    // The focus was on the Run button, so it stays there.
    expect(runButton()).toHaveFocus()
  })

  /** First run answers at once; the second run waits until the test calls `finish`. */
  function mockFetchWithDelayedSecondRun() {
    let finish: (response: Response) => void = () => {}
    const fetchMock = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(jsonResponse(workedExampleResponse))
      .mockImplementationOnce(() => new Promise<Response>((resolve) => (finish = resolve)))
    vi.stubGlobal('fetch', fetchMock)
    return { fetchMock, finish: (response: Response) => finish(response) }
  }

  it('moves the focus to the first new chunk when a result arrives while a chunk box has the focus', async () => {
    const { finish } = mockFetchWithDelayedSecondRun()
    const { user } = await setUpWorkedExampleRun()
    await user.click(runButton())
    await user.click(runButton()) // the second run is now in progress

    // While it runs, the learner navigates the previous result with the keyboard.
    expect(screen.getByRole('button', { name: 'Running…' })).toBeInTheDocument()
    act(() => chunkBoxes()[0]!.focus())
    await user.keyboard('{End}')
    expect(chunkBoxes()[2]).toHaveFocus()

    await act(async () => finish(jsonResponse(noOverlapResponse)))

    await waitFor(() => expect(chunkBoxes()[0]).toHaveFocus())
    expect(chunkBoxes().map((box) => box.textContent)).toContain('Chunk 2: t on the m')
  })

  it('keeps the focus on the chunk box when the new run fails', async () => {
    const { finish } = mockFetchWithDelayedSecondRun()
    const { user } = await setUpWorkedExampleRun()
    await user.click(runButton())
    await user.click(runButton())
    act(() => chunkBoxes()[0]!.focus())
    await user.keyboard('{End}')

    await act(async () => finish(problem([{ code: 'TEXT_REQUIRED', field: 'text', parameters: null }])))

    await waitFor(() => expect(screen.getByRole('alert')).toBeInTheDocument())
    // The previous result is kept, so the focused box is still there and keeps the focus.
    expect(chunkBoxes()[2]).toHaveFocus()
  })

  it('keeps the focus on the Run button during and after a run started from the keyboard', async () => {
    const { fetchMock, finish } = mockFetchWithDelayedSecondRun()
    const { user } = await setUpWorkedExampleRun()
    await user.click(runButton())

    act(() => runButton().focus())
    await user.keyboard('{Enter}')

    // The button is unavailable (aria-disabled, not disabled), so it keeps the focus and a second
    // Enter does not start another run.
    const running = screen.getByRole('button', { name: 'Running…' })
    expect(running).toHaveAttribute('aria-disabled', 'true')
    expect(running).toHaveFocus()
    await user.keyboard('{Enter}')
    await user.click(running)
    expect(fetchMock).toHaveBeenCalledTimes(2)

    await act(async () => finish(jsonResponse(noOverlapResponse)))
    await waitFor(() => expect(runButton()).toHaveAttribute('aria-disabled', 'false'))
    expect(runButton()).toHaveFocus()
  })

  it('names the chunk list once, through its region', async () => {
    mockFetch(jsonResponse(workedExampleResponse))
    const { user } = await setUpWorkedExampleRun()
    await user.click(runButton())

    const list = chunkBoxes()[0]!.parentElement!
    expect(list.tagName).toBe('OL')
    expect(list).not.toHaveAttribute('aria-label')
  })

  it('ignores Enter in a settings field while a run is in progress', async () => {
    let finish: (response: Response) => void = () => {}
    const fetchMock = vi.fn<typeof fetch>(() => new Promise<Response>((resolve) => (finish = resolve)))
    vi.stubGlobal('fetch', fetchMock)
    const { user, overlap } = await setUpWorkedExampleRun()

    await user.click(runButton())
    expect(screen.getByRole('button', { name: 'Running…' })).toHaveAttribute('aria-disabled', 'true')
    await user.type(overlap, '{Enter}')
    expect(fetchMock).toHaveBeenCalledTimes(1)

    await act(async () => finish(jsonResponse(workedExampleResponse)))
    await waitFor(() => expect(chunkBoxes()).toHaveLength(3))
  })

  it('explains each summary metric in a tooltip instead of always-visible text', async () => {
    mockFetch(jsonResponse(workedExampleResponse))
    const { user } = await setUpWorkedExampleRun('pt-BR')
    await user.click(runButton())

    const help = /Quanto texto a mais os fragmentos têm em relação ao original: \(comprimento total dos fragmentos − texto original\) ÷ texto original/
    expect(screen.queryByText(help)).not.toBeInTheDocument()
    const tooltip = await tooltipFor(user, screen.getByRole('button', { name: 'O que significa “Aumento do volume de texto”?' }))
    expect(tooltip).toHaveTextContent(help)
    await user.unhover(screen.getByRole('button', { name: 'O que significa “Aumento do volume de texto”?' }))

    // Keyboard: the information buttons are focusable and open the same tooltip.
    const button = screen.getByRole('button', { name: 'O que significa “Fragmentos”?' })
    act(() => button.focus())
    expect(await screen.findByRole('tooltip')).toHaveTextContent(/Em quantos fragmentos o texto foi cortado/)
  })

  it('formats numbers for pt-BR but never changes offsets or raw content', async () => {
    mockFetch(jsonResponse(workedExampleResponse))
    const { user } = await setUpWorkedExampleRun('pt-BR')

    await user.click(runButton())

    expect(document.querySelector('[data-metric="volumeIncrease"]')).toHaveTextContent('26,1%')
    expect(document.querySelector('[data-metric="averageChunkLength"]')).toHaveTextContent('9,7')
    const box = chunkBoxes()[1]!
    expect(box.querySelector('mark')?.textContent).toBe(' sa') // raw content, whitespace preserved
    const tooltip = await tooltipFor(user, box)
    expect(tooltip).toHaveTextContent('Fragmento 2')
    expect(tooltip).toHaveTextContent(/Início\s*7/) // raw offsets, not localized
    expect(tooltip).toHaveTextContent(/Fim\s*17/)
    expect(tooltip).toHaveTextContent(/Termina no meio de palavra\s*Sim/)
  })

  it('compares the previous and current runs with a neutral difference column', async () => {
    mockFetch(jsonResponse(noOverlapResponse), jsonResponse(workedExampleResponse))
    const { user, overlap } = await setUpWorkedExampleRun()
    await user.clear(overlap)
    await user.type(overlap, '0')
    await user.click(runButton())
    expect(screen.queryByRole('table')).not.toBeInTheDocument() // nothing to compare yet

    await user.clear(overlap)
    await user.type(overlap, '3')
    await user.click(runButton())

    expect(screen.getAllByRole('columnheader').map((header) => header.textContent)).toEqual([
      'Metric',
      'Previous run',
      'Current run',
      'Difference',
    ])
    // Settings of each run: strategy, chunk size and overlap.
    expect(document.querySelector('[data-run="previous"]')).toHaveTextContent('Fixed size (chunk size 10, overlap 0)')
    expect(document.querySelector('[data-run="current"]')).toHaveTextContent('Fixed size (chunk size 10, overlap 3)')
    // Both runs are fixed size, so all 7 metrics are comparable.
    expect(comparisonRows()).toHaveLength(7)
    expect(comparisonCell('chunkCount', 'difference')).toHaveTextContent(/^0$/)
    expect(comparisonCell('totalChunkLength', 'previous')).toHaveTextContent('23')
    expect(comparisonCell('totalChunkLength', 'current')).toHaveTextContent('29')
    expect(comparisonCell('totalChunkLength', 'difference')).toHaveTextContent('+6')
    expect(comparisonCell('repeatedLength', 'difference')).toHaveTextContent('+6')
    expect(comparisonCell('averageChunkLength', 'difference')).toHaveTextContent('+2.0')
    expect(comparisonCell('volumeIncrease', 'previous')).toHaveTextContent('0.0%')
    expect(comparisonCell('volumeIncrease', 'difference')).toHaveTextContent('+26.1 pp')
    // Same text in both runs: no warning.
    expect(screen.queryByRole('note')).not.toBeInTheDocument()
    // The difference is not judged: no "better/worse" wording and no green/red coloring.
    const table = screen.getByRole('table')
    expect(table.textContent).not.toMatch(/better|worse|improv/i)
    expect(table.querySelector('[class*="green"], [class*="red"], [class*="emerald"]')).toBeNull()
  })

  it('compares only the metrics relevant for both strategies', async () => {
    mockFetch(jsonResponse(workedExampleResponse), jsonResponse(paragraphResponse))
    const { user } = await setUpWorkedExampleRun('pt-BR')
    await user.click(runButton())
    await user.click(screen.getByRole('radio', { name: 'Parágrafos' }))
    await user.click(runButton())

    expect(document.querySelector('[data-run="previous"]')).toHaveTextContent('Tamanho fixo (tamanho do fragmento 10, overlap 3)')
    expect(document.querySelector('[data-run="current"]')).toHaveTextContent(/^Parágrafos$/)
    expect(comparisonRows().map((row) => row.dataset.comparisonMetric)).toEqual([
      'chunkCount',
      'textLength',
      'totalChunkLength',
      'averageChunkLength',
    ])
    expect(comparisonCell('chunkCount', 'difference')?.textContent).toMatch(/^[-−]2$/)
    expect(comparisonCell('averageChunkLength', 'difference')).toHaveTextContent('+13,3')
  })

  it('warns discreetly when the two runs used different texts', async () => {
    mockFetch(jsonResponse(workedExampleResponse), jsonResponse(workedExampleResponse))
    const { user, textarea } = await setUpWorkedExampleRun()
    await user.click(runButton())
    await user.type(textarea, ' More text.')
    await user.click(runButton())

    expect(screen.getByRole('note')).toHaveTextContent(
      'The two runs used different texts, so this is not a controlled comparison on the same document.',
    )
  })

  it('runs with Enter in a settings field, because Run submits the settings form', async () => {
    const fetchMock = mockFetch(jsonResponse(workedExampleResponse))
    const { user, overlap } = await setUpWorkedExampleRun()

    await user.type(overlap, '{Enter}')

    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(sentBody(fetchMock)).toEqual({ text: workedExampleText, strategy: 'fixed', chunkSize: 10, overlap: 3 })
  })

  it('shows chunk size and overlap only for the fixed-size strategy, keeping their values', async () => {
    stubBrowserLanguages('en-US')
    const user = userEvent.setup()
    renderWithProviders(<ChunkingLabPage />)
    expect(screen.getByRole('radio', { name: 'Fixed size' })).toBeChecked()
    expect(screen.getByRole('spinbutton', { name: 'Chunk size (characters)' })).toHaveValue(80)
    expect(screen.getByRole('spinbutton', { name: 'Overlap (characters)' })).toHaveValue(0)

    const settings = screen.getByTestId('fixed-size-settings')
    for (const other of ['Paragraphs', 'Sentences']) {
      await user.click(screen.getByRole('radio', { name: other }))
      // Hidden from view, focus and screen readers...
      expect(screen.queryAllByRole('spinbutton')).toHaveLength(0)
      expect(settings).toHaveAttribute('aria-hidden', 'true')
      expect(settings).toHaveAttribute('inert')
      // ...but still in the layout (visibility, not removal), so the panels below do not move.
      expect(settings).toBeInTheDocument()
      expect(settings.style.visibility).toBe('hidden')
    }

    await user.click(screen.getByRole('radio', { name: 'Fixed size' }))
    expect(screen.getByRole('spinbutton', { name: 'Chunk size (characters)' })).toHaveValue(80)
    expect(screen.getByRole('spinbutton', { name: 'Overlap (characters)' })).toHaveValue(0)
  })

  it('keeps every experiment element inside the single Experiment card, input on the left and chunks on the right', async () => {
    mockFetch(jsonResponse(workedExampleResponse))
    const { user } = await setUpWorkedExampleRun()
    await user.click(runButton())

    const card = screen.getByRole('region', { name: 'Experiment' })
    const textarea = within(card).getByRole('textbox', { name: 'Text to split' })
    const results = within(card).getByRole('region', { name: 'Chunks returned by the API' })
    expect(within(card).getByRole('group', { name: 'Strategy' })).toBeInTheDocument()
    // The action buttons are in one row under the text: Load sample, Clear, Run.
    const loadSample = within(card).getByRole('button', { name: 'Load sample' })
    const actions = [...loadSample.parentElement!.querySelectorAll('button')].map((button) => button.textContent)
    expect(actions).toEqual(['Load sample', 'Clear', 'Run'])
    expect(within(card).getByRole('heading', { name: 'Summary of this run' })).toBeInTheDocument()
    // Input comes before the result panel in reading order (left column, then right column).
    expect(textarea.compareDocumentPosition(results) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    // The table, length bars and source view were removed: the colored boxes replace them.
    expect(screen.queryByText(/Every chunk returned by the API|Chunk lengths|Source text with boundaries/)).not.toBeInTheDocument()
    expect(screen.queryByText(/only apply to the fixed-size strategy/)).not.toBeInTheDocument()
  })

  it.each(['en-US', 'pt-BR'] as const)('shows no request/response JSON and no JSON download after a run (%s)', async (language) => {
    mockFetch(jsonResponse(workedExampleResponse))
    const { user } = await setUpWorkedExampleRun(language)

    await user.click(runButton())

    expect(chunkBoxes().length).toBeGreaterThan(0) // results are shown
    expect(document.body.textContent).not.toMatch(/JSON/)
    expect(document.body.textContent).not.toContain('"chunkSize"')
    expect(screen.queryByRole('button', { name: /JSON/ })).not.toBeInTheDocument()
  })
})

describe('ChunkingLabPage — language switch', () => {
  it('keeps input, configuration, results, previous run and errors without a new request', async () => {
    const fetchMock = mockFetch(
      jsonResponse(workedExampleResponse),
      jsonResponse(workedExampleResponse),
      problem([{ code: 'OVERLAP_OUT_OF_RANGE', field: 'overlap', parameters: { min: 0, max: 9, actual: 10 } }]),
    )
    const { user, i18n, textarea, chunkSize, overlap } = await setUpWorkedExampleRun()
    await user.click(runButton())
    await user.click(runButton())
    await user.clear(overlap)
    await user.type(overlap, '10')
    await user.click(runButton())
    expect(screen.getByRole('alert')).toHaveTextContent('Overlap must be between 0 and 9 (received 10).')

    await act(() => changeAppLanguage(i18n, 'pt-BR'))

    expect(screen.getByRole('region', { name: 'Sobre este lab' })).toBeInTheDocument()
    expect(textarea).toHaveValue(workedExampleText)
    expect(chunkSize).toHaveValue(10)
    expect(overlap).toHaveValue(10)
    expect(screen.getByRole('radio', { name: /Tamanho fixo/ })).toBeChecked()
    expect(cardMetrics()).toHaveLength(7)
    expect(comparisonRows()).toHaveLength(7)
    expect(chunkBoxes().map((box) => box.dataset.chunkIndex)).toEqual(['0', '1', '2'])
    expect(chunkBoxes()[0]).toHaveTextContent('Fragmento 1: The cat sa')
    expect(screen.getByRole('columnheader', { name: 'Diferença' })).toBeInTheDocument()
    expect(document.querySelector('[data-run="previous"]')).toHaveTextContent('Tamanho fixo (tamanho do fragmento 10, overlap 3)')
    expect(screen.getByRole('alert')).toHaveTextContent('O overlap deve estar entre 0 e 9 (recebido: 10).')
    expect(overlap).toHaveAccessibleDescription(/O overlap deve estar entre 0 e 9/)
    expect(fetchMock).toHaveBeenCalledTimes(3)
  })
})

describe('ChunkingLabPage — errors', () => {
  it('shows every validation error from the API, localized and linked to its field', async () => {
    stubBrowserLanguages('en-US')
    mockFetch(
      problem([
        { code: 'TEXT_REQUIRED', field: 'text', parameters: null },
        { code: 'CHUNK_SIZE_OUT_OF_RANGE', field: 'chunkSize', parameters: { min: 10, max: 5000, actual: 5001 } },
      ]),
    )
    const user = userEvent.setup()
    renderWithProviders(<ChunkingLabPage />)

    await user.click(runButton())

    const alert = screen.getByRole('alert')
    expect(within(alert).getAllByRole('listitem').map((item) => item.dataset.errorCode)).toEqual(['TEXT_REQUIRED', 'CHUNK_SIZE_OUT_OF_RANGE'])
    expect(alert).toHaveTextContent('Chunk size must be between 10 and 5,000 (received 5,001).')
    expect(screen.getByRole('textbox')).toHaveAttribute('aria-invalid', 'true')
    expect(screen.getByRole('textbox')).toHaveAccessibleDescription(/Enter some text first/)
    expect(screen.queryByRole('table')).not.toBeInTheDocument()
    expect(document.querySelector('[data-chunk-index]')).toBeNull()
  })

  it.each([
    ['network failure', new TypeError('Failed to fetch'), 'Could not reach the API'],
    ['proxy without API (502)', new Response('Bad Gateway', { status: 502 }), 'Could not reach the API'],
    ['unexpected server error', new Response('oops', { status: 500 }), 'Unexpected response from the API (HTTP status 500)'],
    ['unknown error code', problem([{ code: 'SOMETHING_NEW' as ApiError['code'] }]), 'Unexpected response from the API (HTTP status 400)'],
  ])('handles %s', async (_name, response, message) => {
    stubBrowserLanguages('en-US')
    mockFetch(response)
    const user = userEvent.setup()
    renderWithProviders(<ChunkingLabPage />)

    await user.click(runButton())

    expect(screen.getByRole('alert')).toHaveTextContent(message)
  })

  it.each([
    ['fixed', 'Fixed size', 'These settings would create about 19,991 chunks; the maximum is 10,000. Use a larger chunk size or a smaller overlap.'],
    ['paragraph', 'Paragraphs', 'With this strategy the text would create 10,001 chunks; the maximum is 10,000. Use a shorter text.'],
    ['sentence', 'Sentences', 'With this strategy the text would create 10,001 chunks; the maximum is 10,000. Use a shorter text.'],
  ] as const)('explains TOO_MANY_CHUNKS for the %s strategy', async (strategy, radioName, message) => {
    stubBrowserLanguages('en-US')
    mockFetch(problem([{ code: 'TOO_MANY_CHUNKS', parameters: { max: 10000, estimated: strategy === 'fixed' ? 19991 : 10001 } }]))
    const user = userEvent.setup()
    renderWithProviders(<ChunkingLabPage />)
    await user.click(screen.getByRole('radio', { name: radioName }))
    await user.click(runButton())

    expect(screen.getByRole('alert')).toHaveTextContent(message)
    // The message belongs to the run that failed: picking another strategy afterwards does not change it.
    await user.click(screen.getByRole('radio', { name: strategy === 'fixed' ? 'Sentences' : 'Fixed size' }))
    expect(screen.getByRole('alert')).toHaveTextContent(message)
  })

  it.each(['en-US', 'pt-BR'] as const)('rejects a decimal number next to its field without calling the API (%s)', async (language) => {
    stubBrowserLanguages(language)
    const fetchMock = mockFetch()
    const user = userEvent.setup()
    renderWithProviders(<ChunkingLabPage />)
    const [chunkSize] = screen.getAllByRole('spinbutton')
    await user.clear(chunkSize!)
    await user.type(chunkSize!, '10.5')
    await user.click(runButton())

    const message =
      language === 'en-US' ? 'Enter a whole number, without decimals or letters.' : 'Digite um número inteiro, sem casas decimais nem letras.'
    expect(fetchMock).not.toHaveBeenCalled()
    expect(screen.getByRole('alert')).toHaveTextContent(message)
    expect(chunkSize).toHaveAttribute('aria-invalid', 'true')
    expect(chunkSize).toHaveAccessibleDescription(new RegExp(message.replace('.', '\\.')))
  })

  it('rejects text that is not a number (for example "1e") instead of treating it as missing', async () => {
    stubBrowserLanguages('en-US')
    const fetchMock = mockFetch()
    const user = userEvent.setup()
    renderWithProviders(<ChunkingLabPage />)
    const overlap = screen.getByRole<HTMLInputElement>('spinbutton', { name: 'Overlap (characters)' })
    // A browser reports such text in a number field as an empty value plus validity.badInput.
    // jsdom does not implement badInput, so the test sets that state directly.
    await user.clear(overlap)
    Object.defineProperty(overlap, 'validity', { configurable: true, value: { ...overlap.validity, badInput: true } })
    await user.click(runButton())

    expect(fetchMock).not.toHaveBeenCalled()
    expect(overlap).toHaveAttribute('aria-invalid', 'true')
    expect(overlap).toHaveAccessibleDescription(/Enter a whole number, without decimals or letters\./)
  })

  // en-US is covered by 'explains TOO_MANY_CHUNKS for the %s strategy' above.
  it('explains TOO_MANY_CHUNKS for paragraphs in pt-BR', async () => {
    stubBrowserLanguages('pt-BR')
    mockFetch(problem([{ code: 'TOO_MANY_CHUNKS', parameters: { max: 10000, estimated: 10001 } }]))
    const user = userEvent.setup()
    renderWithProviders(<ChunkingLabPage />)
    await user.click(screen.getByRole('radio', { name: 'Parágrafos' }))
    await user.click(runButton())

    expect(screen.getByRole('alert')).toHaveTextContent(
      'Com esta estratégia, o texto criaria 10.001 fragmentos; o máximo é 10.000. Use um texto menor.',
    )
  })

  it('shows the input limits on the controls', async () => {
    stubBrowserLanguages('en-US')
    const user = userEvent.setup()
    renderWithProviders(<ChunkingLabPage />)
    const textarea = screen.getByRole('textbox')
    const overlap = screen.getByRole('spinbutton', { name: 'Overlap (characters)' })
    const chunkSize = screen.getByRole('spinbutton', { name: 'Chunk size (characters)' })

    expect(textarea).toHaveAccessibleDescription(/up to 100,000 characters/)
    // The length line is in the textarea's description, so it is not a live region announced on every key.
    expect(screen.getByText('Length: 354 characters')).not.toHaveAttribute('aria-live')
    expect(overlap).toHaveAttribute('max', '79')
    await user.clear(chunkSize)
    await user.type(chunkSize, '20')
    expect(overlap).toHaveAttribute('max', '19')
  })

  describe.each(['en-US', 'pt-BR'] as const)('error messages in %s', (language) => {
    const parameters: Record<string, Record<string, unknown>> = {
      TEXT_TOO_LONG: { max: 100000, actual: 100001 },
      STRATEGY_UNSUPPORTED: { actual: 'semantic', supported: ['fixed', 'paragraph', 'sentence'] },
      CHUNK_SIZE_OUT_OF_RANGE: { min: 10, max: 5000, actual: 5001 },
      OVERLAP_OUT_OF_RANGE: { min: 0, max: 79, actual: 80 },
      TOO_MANY_CHUNKS: { max: 10000, estimated: 19991 },
      UNKNOWN_ERROR: { status: 500 },
    }

    function renderMessages() {
      stubBrowserLanguages(language)
      const i18n = createAppI18n()
      const wrapper = ({ children }: { children: ReactNode }) => <I18nextProvider i18n={i18n}>{children}</I18nextProvider>
      return renderHook(() => useErrorMessage(), { wrapper }).result.current
    }

    it.each(apiErrorCodes)('%s has a complete translated message', (code) => {
      const message = renderMessages()({ code, parameters: parameters[code] ?? null })

      expect(message.trim()).not.toBe('')
      expect(message).not.toContain('{{')
      expect(message).not.toContain('errors.')
    })

    it('formats numeric parameters for the language', () => {
      const message = renderMessages()({ code: 'TEXT_TOO_LONG', parameters: parameters.TEXT_TOO_LONG ?? null })

      expect(message).toContain(language === 'en-US' ? '100,001' : '100.001')
    })
  })
})
