import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { act, screen, waitFor, within } from '@testing-library/react'
import userEvent, { type UserEvent } from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { changeAppLanguage } from '@/i18n'
import enUS from '@/i18n/locales/en-US/tokenEmbeddings.json'
import ptBR from '@/i18n/locales/pt-BR/tokenEmbeddings.json'
import { renderWithProviders, stubBrowserLanguages } from '@/test/render'
import { aboutExamples, dimension, lastId } from './aboutExamples'
import { endpoints } from './api'
import { chartMinimum } from './format'
import { TokenEmbeddingsLabPage } from './TokenEmbeddingsLabPage'
import type { ApiError, CompareRowsResponse, RunLayersResponse, Token, TokenizeResponse } from './types'

// Fetch is mocked in these tests: the tokens and numbers below are invented test values, not model outputs. Real
// results are checked by the backend tests (tiny checkpoint, opt-in full model) and by the manual review.

type Language = 'en-US' | 'pt-BR'
const resources = { 'en-US': enUS, 'pt-BR': ptBR }

// Git may check text files out with CRLF line endings on Windows (core.autocrlf).
const repositoryFile = (path: string) => readFileSync(resolve(process.cwd(), '../..', path), 'utf8').replaceAll('\r\n', '\n')

const model = { name: 'Qwen3-0.6B-Base', revision: 'da87bfb608c14b7cf20ba1ce41287e8de496c0cd', layersRun: 8, layersTotal: 28, dimension: 1024 }

const tokens = (...values: Array<[number, string | null]>): Token[] => values.map(([id, value], position) => ({ position, id, value }))

// "The river bank" / "The savings bank" as the API would return them (IDs other than 6073 are invented).
const tokenizeResponse = (overrides: Partial<TokenizeResponse> = {}): TokenizeResponse => ({
  model,
  a: { text: 'The river bank', tokens: tokens([785, 'The'], [14796, ' river'], [6073, ' bank']) },
  b: { text: 'The savings bank', tokens: tokens([785, 'The'], [18986, ' savings'], [6073, ' bank']) },
  maxTokens: 32,
  ...overrides,
})

const compareResponse: CompareRowsResponse = {
  model,
  tokenA: { position: 2, id: 6073, value: ' bank' },
  tokenB: { position: 2, id: 6073, value: ' bank' },
  previewA: [0.0123, -0.5, 0.25, 0, 1, 2, 3, 4],
  previewB: [0.0123, -0.5, 0.25, 0, 1, 2, 3, 4],
  tailA: [0.1, -0.2, 0.3],
  tailB: [0.1, -0.2, 0.3],
  cosine: 1,
  zeroVector: false,
  exactlyIdentical: true,
  maxAbsDifference: 0,
}

const layersResponse = (reference: Token | null = { position: 1, id: 14796, value: ' river' }): RunLayersResponse => ({
  model,
  tokenA: { position: 2, id: 6073, value: ' bank' },
  tokenB: { position: 2, id: 6073, value: ' bank' },
  reference,
  states: Array.from({ length: 9 }, (_, state) => ({
    state,
    cosine: state === 0 ? 1 : 1 - state * 0.01,
    exactlyIdentical: state === 0,
    maxAbsDifference: state === 0 ? 0 : state * 0.5,
    referenceCosine: reference ? 0.2 + state * 0.01 : null,
  })),
})

const jsonResponse = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

const problem = (errors: ApiError[], status: number) =>
  jsonResponse({ type: 'about:blank', title: 'Server title that is never shown', status, errors }, status)

function mockFetch(...responses: Response[]) {
  const fetchMock = vi.fn<typeof fetch>()
  for (const answer of responses) fetchMock.mockResolvedValueOnce(answer)
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

const sent = (fetchMock: { mock: { calls: Array<Parameters<typeof fetch>> } }, call = 0) => ({
  url: String(fetchMock.mock.calls[call]?.[0]),
  body: JSON.parse(String(fetchMock.mock.calls[call]?.[1]?.body)) as Record<string, unknown>,
})

const button = (name: RegExp) => screen.getByRole('button', { name })
const runButton = () => button(/^(Run|Executar|Running…|Executando…)$/)
const textA = () => screen.getByRole('textbox', { name: /^(Sentence A|Frase A)$/ }) as HTMLTextAreaElement
const textB = () => screen.getByRole('textbox', { name: /^(Sentence B|Frase B)$/ }) as HTMLTextAreaElement
const exampleSelect = () => screen.getByRole('combobox', { name: /^(Example|Exemplo)$/ }) as HTMLSelectElement
const errorCodes = () => [...document.querySelectorAll<HTMLElement>('[data-error-code]')].map((item) => item.dataset.errorCode)
const about = () => screen.getByRole('region', { name: /^(About this lab|Sobre este lab)$/ })
const radios = (key: 'a' | 'b') => within(screen.getByTestId(`tokens-${key}`)).getAllByRole('radio')
const checked = (key: 'a' | 'b') => radios(key).findIndex((radio) => radio.getAttribute('aria-checked') === 'true')

function renderPage(language: Language = 'en-US') {
  stubBrowserLanguages(language)
  return { user: userEvent.setup(), ...renderWithProviders(<TokenEmbeddingsLabPage />) }
}

/** Clicks Run and waits until every request of the run has finished. */
async function run(user: UserEvent) {
  await user.click(runButton())
  await waitFor(() => expect(runButton()).not.toHaveAttribute('aria-disabled', 'true'))
}

afterEach(() => {
  vi.unstubAllGlobals()
  localStorage.clear()
})

describe('TokenEmbeddingsLabPage — educational text', () => {
  /** The About text of one language in the specification, without part labels and the figure marker. */
  function specAbout(language: Language) {
    const spec = repositoryFile('docs/labs/LAB-007-token-embeddings-contextualization.md')
    const start = spec.indexOf(`### ${language}\n`)
    const end = spec.indexOf('\n### ', start + 1)
    return spec
      .slice(start, end)
      .split('\n')
      .slice(1)
      .filter((line) => line.trim() !== '' && !line.startsWith('**') && !line.startsWith('['))
      .map((line) => line.replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>'))
  }

  it.each(['en-US', 'pt-BR'] as const)('shows the About text of the specification, word for word (%s)', (language) => {
    const { introduction, usage, conclusion } = resources[language].about
    expect([...Object.values(introduction), ...Object.values(usage), ...Object.values(conclusion)]).toEqual(specAbout(language))
  })

  it.each([
    ['en-US', 'Does a language model represent the same token with the same numbers in every sentence?'],
    ['pt-BR', 'Um modelo de linguagem representa o mesmo token com os mesmos números em todas as frases?'],
  ] as const)('shows the subtitle, the three parts in order, and both figures inside the introduction (%s)', (language, subtitle) => {
    renderPage(language)

    expect(screen.getByTestId('lab-subtitle')).toHaveTextContent(subtitle)
    const parts = [...about().querySelectorAll<HTMLElement>('[data-about-part]')]
    expect(parts.map((part) => part.dataset.aboutPart)).toEqual(['introduction', 'usage', 'conclusion'])
    // The tracks figure follows the paragraph about the two steps; the attention figure follows the attention paragraph.
    const order = [...parts[0]!.children].map((child) => (child as HTMLElement).dataset.figure ?? child.tagName)
    expect(order).toEqual(['P', 'P', 'tracks', 'P', 'attention'])
    expect(parts[1]!.querySelector('figure')).toBeNull()
    expect(parts[2]!.querySelector('figure')).toBeNull()
    // Bold terms are real <strong> elements, not asterisks.
    expect(parts[0]!.querySelector('strong')).not.toBeNull()
    expect(about().textContent).not.toContain('**')
  })

  it.each(['en-US', 'pt-BR'] as const)('names the Run button in bold in the conclusion, with the same label as the button (%s)', (language) => {
    expect(resources[language].about.conclusion.p1).toContain(`<strong>${resources[language].run.button}</strong>`)
  })

  /** A figure's text with LAB-006's space marker turned back into a space, to compare with the raw tokens. */
  const plain = (element: Element) => element.textContent!.replaceAll('·', ' ')
  const chips = (element: Element, kind?: string) =>
    [...element.querySelectorAll(kind ? `[data-chip="${kind}"]` : '[data-chip]')].map(plain)

  it.each(['en-US', 'pt-BR'] as const)('labels the tracks figure as a fixed example and shows the checked tokens, table rows and layer (%s)', (language) => {
    renderPage(language)
    const figure = about().querySelector<HTMLElement>('figure[data-figure="tracks"]')!
    const example = aboutExamples[language]
    const copy = resources[language].figure
    const format = new Intl.NumberFormat(language)

    // The fixed-example label comes first and names the figure; the long description describes it.
    expect(figure.firstElementChild!.tagName).toBe('FIGCAPTION')
    expect(figure.querySelector('figcaption')).toHaveTextContent(copy.label)
    expect(figure).toHaveAccessibleName(copy.label)
    expect(figure).toHaveAccessibleDescription(copy.tracks.description)
    expect(figure).toHaveTextContent(copy.tracks.spaceNote)
    expect(figure).toHaveTextContent(copy.tracks.repeat)
    for (const stage of [copy.tracks.stageToken, copy.tracks.stageTable, copy.tracks.stageLayers]) expect(figure).toHaveTextContent(stage)
    // Step 1: every token of both sentences, the target marked in each.
    expect(chips(figure).slice(0, example.tokens[0].length + example.tokens[1].length)).toEqual([...example.tokens[0], ...example.tokens[1]])
    // Step 2: a real table; the target's row holds the symbolic vector and the pointer, the others only their ID.
    const table = figure.querySelector('table[data-figure-table]')!
    expect(within(table as HTMLElement).getAllByRole('columnheader')[1]).toHaveTextContent(format.format(dimension))
    const rows = [...table.querySelectorAll<HTMLElement>('tbody tr')]
    expect(rows.map((row) => row.dataset.tableRow)).toEqual(
      ['0', '1', 'gap', String(example.id - 1), String(example.id), String(example.id + 1), 'gap', String(lastId)],
    )
    const target = rows.filter((row) => row.dataset.target === 'true')
    expect(target).toHaveLength(1)
    expect(target[0]).toHaveTextContent(`[x₁, x₂, …, x₁₀₂₄]`)
    expect(chips(target[0]!, 'target')).toEqual([example.token])
    expect(target[0]).toHaveTextContent(copy.tracks.pointer)
    for (const row of rows.filter((item) => item !== target[0])) expect(row.querySelector('[data-figure-pointer]')).toBeNull()
    // Step 3: in each sentence, every token goes in and comes out of an empty layer box; the target enters with the
    // same vector in both sentences and leaves with a different one.
    const layers = [...figure.querySelectorAll('[data-figure-layers]')]
    expect(layers).toHaveLength(2)
    layers.forEach((box, sentence) => {
      expect(chips(box.querySelector('[data-figure-column="input"]')!)).toEqual(example.tokens[sentence])
      expect(chips(box.querySelector('[data-figure-column="output"]')!)).toEqual(example.tokens[sentence])
      expect(box.querySelector('[data-figure-layer-box]')!.textContent).toBe('')
      expect(box).toHaveTextContent(copy.tracks.layer)
    })
    expect(layers[0]!.querySelector('[data-figure-column="input"]')).toHaveTextContent('[x₁, x₂, …, x₁₀₂₄]')
    expect(layers[1]!.querySelector('[data-figure-column="input"]')).toHaveTextContent('[x₁, x₂, …, x₁₀₂₄]')
    expect(layers[0]!.querySelector('[data-figure-column="output"]')).toHaveTextContent('[a₁, a₂, …, a₁₀₂₄]')
    expect(layers[1]!.querySelector('[data-figure-column="output"]')).toHaveTextContent('[b₁, b₂, …, b₁₀₂₄]')
    expect(figure).toHaveTextContent(copy.tracks.outputDiffer)
    expect(figure.querySelectorAll('button, a, input, textarea, [tabindex]')).toHaveLength(0)
  })

  it.each(['en-US', 'pt-BR'] as const)('shows the illustrative attention weights as numbers and filled boxes, and the later tokens as unused (%s)', (language) => {
    renderPage(language)
    const figure = about().querySelector<HTMLElement>('figure[data-figure="attention"]')!
    const example = aboutExamples[language]
    const { tokens, highlight, weights } = example.attention
    const copy = resources[language].figure
    const two = new Intl.NumberFormat(language, { minimumFractionDigits: 2, maximumFractionDigits: 2 })

    const caption = `${copy.label} ${copy.attention.illustrative} ${copy.attention.simplified}`
    expect(figure.firstElementChild!.tagName).toBe('FIGCAPTION')
    expect(figure.querySelector('figcaption')).toHaveTextContent(caption)
    expect(figure).toHaveAccessibleName(caption)
    expect(figure).toHaveAccessibleDescription(copy.attention.description)
    expect(figure).toHaveTextContent(copy.attention.result)
    const rows = [...figure.querySelectorAll<HTMLElement>('[data-weight]')]
    const expected = tokens.slice(0, example.position + 1).map((_, index) =>
      index === example.position ? 'self' : highlight.includes(index) ? 'more' : 'less',
    )
    expect(rows.map((row) => row.dataset.weight)).toEqual([...expected, 'later'])
    // Each weight is a number and a word too, not only a colour; the largest weight fills its box.
    const largest = Math.max(...weights)
    rows.slice(0, -1).forEach((row, index) => {
      expect(chips(row)).toEqual([tokens[index]])
      expect(row.querySelector('[data-weight-value]')).toHaveTextContent(two.format(weights[index]!))
      expect(row).toHaveTextContent(copy.attention[expected[index] as 'self' | 'more' | 'less'])
      expect(parseFloat(row.querySelector<HTMLElement>('[data-weight-fill]')!.style.width)).toBeCloseTo((weights[index]! / largest) * 100, 3)
    })
    expect(chips(rows.at(-1)!, 'later')).toEqual(tokens.slice(example.position + 1))
    expect(rows.at(-1)).toHaveTextContent(copy.attention.later)
    expect(figure.querySelectorAll('button, a, input, textarea, [tabindex]')).toHaveLength(0)
  })

  it.each(['en-US', 'pt-BR'] as const)('quotes the checked pair whose only difference comes after the token (%s)', (language) => {
    const suffix = aboutExamples[language].experiments.find((item) => item.key === 'suffix')!
    expect(resources[language].about.conclusion.p1).toContain(`“${suffix.sentences[0]}”`)
    expect(resources[language].about.conclusion.p1).toContain(`“${suffix.sentences[1]}”`)
  })
})

describe('TokenEmbeddingsLabPage — experiment', () => {
  it.each(['en-US', 'pt-BR'] as const)('opens with the first example of the initial language and offers every example (%s)', (language) => {
    renderPage(language)
    const examples = aboutExamples[language].experiments

    expect([textA().value, textB().value]).toEqual(aboutExamples[language].sentences)
    expect(exampleSelect().value).toBe('prefix')
    expect(within(exampleSelect()).getAllByRole('option').map((option) => option.textContent)).toEqual([
      ...examples.map((item) => resources[language].examples[item.key].label),
      resources[language].examples.custom,
    ])
    expect(screen.getByTestId('example-hint')).toHaveTextContent(resources[language].examples.prefix.hint)
    expect(screen.getByText(resources[language].results.empty)).toBeInTheDocument()
  })

  it('Run tokenizes, compares the rows of the preselected tokens and runs the layers in one click', async () => {
    const fetchMock = mockFetch(jsonResponse(tokenizeResponse()), jsonResponse(compareResponse), jsonResponse(layersResponse()))
    const { user } = renderPage('en-US')
    await run(user)

    const selection = { textA: 'The river bank', textB: 'The savings bank', positionA: 2, positionB: 2 }
    expect([sent(fetchMock, 0), sent(fetchMock, 1), sent(fetchMock, 2)]).toEqual([
      { url: endpoints.tokenize, body: { textA: 'The river bank', textB: 'The savings bank' } },
      { url: endpoints.compareRows, body: selection },
      { url: endpoints.runLayers, body: selection },
    ])
    expect(screen.getByTestId('model-identity')).toHaveTextContent('Model: Qwen3-0.6B-Base (file version da87bfb) · Tokenizer: Qwen')
    expect([checked('a'), checked('b')]).toEqual([2, 2])
    expect(screen.getByTestId('counts-a')).toHaveTextContent('Tokens: 3 of 32')
    expect(radios('a')[2]).toHaveTextContent('·bank')
    expect(radios('a')[2]).toHaveAccessibleName(/ID 6073 · position 2/)
    // Rows: the first 8 and the last 3 numbers, the cosine and exact identity (no special symbol).
    expect(screen.getByTestId('row-numbers-a')).toHaveTextContent('0.0123; -0.5000; 0.2500; 0.0000; 1.0000; 2.0000; 3.0000; 4.0000; …; 0.1000; -0.2000; 0.3000')
    expect(screen.getByTestId('row-comparison')).toHaveTextContent('First 8 and last 3 of 1,024 numbers')
    expect(screen.getByTestId('row-cosine')).toHaveTextContent('1.0000')
    expect(screen.getByTestId('row-identical')).toHaveTextContent(/^Exactly identical$/)
    // Layers.
    expect(screen.getByTestId('partial-run')).toHaveTextContent(enUS.layers.partial)
    expect(screen.queryByTestId('select-both')).toBeNull()
  })

  it('draws both lines with the same marker for every point and keeps the label of the top of the axis inside the scroll area', async () => {
    mockFetch(jsonResponse(tokenizeResponse()), jsonResponse(compareResponse), jsonResponse(layersResponse()))
    const { user } = renderPage('en-US')
    await run(user)

    const chart = screen.getByTestId('layer-chart')
    expect(chart.querySelectorAll('[data-series="same"]')).toHaveLength(9)
    expect(chart.querySelectorAll('[data-series="reference"]')).toHaveLength(9)
    // Identity is in the tooltip and the accessible name, not in a different marker or a legend entry.
    const markers = [...chart.querySelectorAll('[data-series] > span')].map((marker) => marker.className)
    expect(new Set(markers).size).toBe(1)
    expect(chart).not.toHaveTextContent('■')
    expect(within(chart).getAllByRole('listitem')).toHaveLength(2)
    expect(within(chart).getByTestId('reference-legend')).toHaveTextContent('Reference: different token in sentence A (“ river”, position 1)')
    const first = chart.querySelector<HTMLElement>('[data-series="same"][data-state="0"]')!
    expect(first).toHaveAccessibleName('Table row: cosine similarity 1, exactly identical')
    expect(chart.querySelector('[data-series="same"][data-state="3"]')).toHaveAccessibleName('Layer 3: cosine similarity 0.97, largest difference 1.5')
    // The scroll area clips in both directions, so it needs room above the top of the plot.
    expect(chart.querySelector('.overflow-x-auto')!.className).toMatch(/\bpt-4\b/)
    // One Tab stop per line; the arrows move between points.
    first.focus()
    await user.keyboard('{ArrowRight}')
    expect(chart.querySelector('[data-series="same"][data-state="1"]')).toHaveFocus()
    expect(chart).toHaveTextContent('Cosine similarity (shown range 0.2 to 1)')
  })

  it('explains a missing reference instead of drawing it', async () => {
    mockFetch(jsonResponse(tokenizeResponse()), jsonResponse(compareResponse), jsonResponse(layersResponse(null)))
    const { user } = renderPage('en-US')
    await run(user)

    expect(screen.getByTestId('no-reference')).toHaveTextContent(enUS.layers.noReference)
    expect(screen.getByTestId('layer-chart').querySelectorAll('[data-series="reference"]')).toHaveLength(0)
  })

  it('loads an example with the selector and preselects its tokens on Run', async () => {
    const position = aboutExamples['en-US'].experiments.find((item) => item.key === 'position')!
    const tokenizeB = tokens([50277, 'Yesterday'], [279, ' the'], [18986, ' savings'], [6073, ' bank'])
    const fetchMock = mockFetch(
      jsonResponse(tokenizeResponse({ a: { text: 'The bank', tokens: tokens([785, 'The'], [6073, ' bank']) }, b: { text: position.sentences[1], tokens: tokenizeB } })),
      jsonResponse({ ...compareResponse, tokenA: { position: 1, id: 6073, value: ' bank' }, tokenB: { position: 3, id: 6073, value: ' bank' } }),
      jsonResponse({ ...layersResponse(), tokenA: { position: 1, id: 6073, value: ' bank' }, tokenB: { position: 3, id: 6073, value: ' bank' } }),
    )
    const { user } = renderPage('en-US')
    await user.selectOptions(exampleSelect(), 'position')

    expect([textA().value, textB().value]).toEqual(position.sentences)
    expect(screen.getByTestId('example-hint')).toHaveTextContent(enUS.examples.position.hint)
    await run(user)

    expect(sent(fetchMock, 1).body).toMatchObject({ positionA: 1, positionB: 3 })
    expect([checked('a'), checked('b')]).toEqual([1, 3])
    expect(screen.getByTestId('positions-warning')).toHaveTextContent('The token is at position 1 in sentence A and 3 in sentence B, so the tokens before it differ too.')
  })

  it('compares only the table rows of two different tokens and says why the layers are not compared', async () => {
    const different = aboutExamples['en-US'].experiments.find((item) => item.key === 'different')!
    const fetchMock = mockFetch(
      jsonResponse(tokenizeResponse({
        a: { text: different.sentences[0], tokens: tokens([785, 'The'], [18986, ' savings'], [6073, ' bank']) },
        b: { text: different.sentences[1], tokens: tokens([785, 'The'], [18986, ' savings'], [5163, ' office']) },
      })),
      jsonResponse({ ...compareResponse, tokenB: { position: 2, id: 5163, value: ' office' }, cosine: 0.1, exactlyIdentical: false, maxAbsDifference: 0.2 }),
    )
    const { user } = renderPage('en-US')
    await user.selectOptions(exampleSelect(), 'different')
    await run(user)

    expect(fetchMock).toHaveBeenCalledTimes(2)
    expect(screen.getByTestId('row-identical')).toHaveTextContent(enUS.compare.notIdentical)
    expect(screen.getByTestId('layers-blocker')).toHaveTextContent(enUS.warning.idsDiffer)
    expect(screen.queryByTestId('layer-chart')).toBeNull()
  })

  it('starts with no selection for other sentences, then runs the selected tokens on the next Run', async () => {
    const fetchMock = mockFetch(jsonResponse(tokenizeResponse()), jsonResponse(tokenizeResponse()), jsonResponse(compareResponse), jsonResponse(layersResponse()))
    const { user } = renderPage('en-US')
    await user.type(textA(), '!')
    expect(exampleSelect().value).toBe('custom')
    expect(screen.getByTestId('example-hint')).toHaveTextContent(enUS.examples.customHint)
    await run(user)

    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect([checked('a'), checked('b')]).toEqual([-1, -1])
    expect(screen.getByTestId('select-both')).toHaveTextContent(enUS.warning.selectBoth)

    await user.click(radios('a')[2]!)
    await user.click(radios('b')[2]!)
    await run(user)

    expect(fetchMock).toHaveBeenCalledTimes(4)
    expect(sent(fetchMock, 2).body).toMatchObject({ textA: 'The river bank!', positionA: 2, positionB: 2 })
    expect([checked('a'), checked('b')]).toEqual([2, 2])
  })

  it('keeps a new selection on the same text, says the results are for the previous tokens and updates them on Run', async () => {
    const fetchMock = mockFetch(
      jsonResponse(tokenizeResponse()),
      jsonResponse(compareResponse),
      jsonResponse(layersResponse()),
      jsonResponse(tokenizeResponse()),
      jsonResponse({ ...compareResponse, tokenA: { position: 1, id: 14796, value: ' river' }, tokenB: { position: 1, id: 18986, value: ' savings' } }),
    )
    const { user } = renderPage('en-US')
    await run(user)
    await user.click(radios('a')[1]!)
    await user.click(radios('b')[1]!)

    expect(screen.getByTestId('selection-changed')).toHaveTextContent(enUS.results.selectionChanged)
    await run(user)

    expect(fetchMock).toHaveBeenCalledTimes(5)
    expect(sent(fetchMock, 4).body).toMatchObject({ positionA: 1, positionB: 1 })
    expect(screen.queryByTestId('selection-changed')).toBeNull()
    expect(screen.getByTestId('layers-blocker')).toHaveTextContent(enUS.warning.idsDiffer)
  })

  it('selects tokens with the keyboard, as a radio group', async () => {
    mockFetch(jsonResponse(tokenizeResponse()), jsonResponse(compareResponse), jsonResponse(layersResponse()))
    const { user } = renderPage('en-US')
    await run(user)

    radios('a')[2]!.focus()
    await user.keyboard('{ArrowLeft}')
    expect(checked('a')).toBe(1)
    expect(radios('a')[1]).toHaveFocus()
    await user.keyboard('{Home}')
    expect(checked('a')).toBe(0)
    await user.keyboard('{End}')
    expect(checked('a')).toBe(2)
  })

  it('marks results as out of date when a sentence changes', async () => {
    mockFetch(jsonResponse(tokenizeResponse()), jsonResponse(compareResponse), jsonResponse(layersResponse()))
    const { user } = renderPage('en-US')
    await run(user)

    await user.type(textA(), ' x')
    expect(screen.getByTestId('stale-note')).toHaveTextContent(enUS.results.stale)
    expect(screen.getByTestId('counts-a')).toHaveTextContent('Tokens: — of 32')
    expect(screen.getByTestId('layer-chart')).toBeInTheDocument()
  })

  it('checks the length before sending', async () => {
    const fetchMock = mockFetch()
    const { user } = renderPage('en-US')
    await user.clear(textA())
    await user.click(textA())
    await user.paste('a'.repeat(401))
    await user.click(runButton())

    expect(errorCodes()).toEqual(['TEXT_TOO_LONG'])
    expect(screen.getByRole('alert')).toHaveTextContent('Sentence A: The sentence has 401 characters; this lab accepts up to 400.')
    expect(fetchMock).not.toHaveBeenCalled()
  })
})

describe('TokenEmbeddingsLabPage — the Run chain', () => {
  /** A fetch answer that the test releases when it wants, to look at the page while a step is running. */
  function deferred() {
    let release!: (response: Response) => void
    const promise = new Promise<Response>((resolve) => {
      release = resolve
    })
    return { promise, release }
  }

  it('shows the step in progress, ignores a second click and keeps the tokens read-only while tokenizing', async () => {
    const tokenizeAgain = deferred()
    const layers = deferred()
    const fetchMock = vi.fn<typeof fetch>()
    fetchMock
      .mockResolvedValueOnce(jsonResponse(tokenizeResponse()))
      .mockResolvedValueOnce(jsonResponse(compareResponse))
      .mockResolvedValueOnce(jsonResponse(layersResponse()))
      .mockReturnValueOnce(tokenizeAgain.promise)
      .mockResolvedValueOnce(jsonResponse(compareResponse))
      .mockReturnValueOnce(layers.promise)
    vi.stubGlobal('fetch', fetchMock)
    const { user } = renderPage('en-US')
    await run(user)

    await user.click(runButton())
    expect(screen.getByTestId('run-step')).toHaveTextContent(enUS.run.stepTokenize)
    expect(runButton()).toHaveAttribute('aria-disabled', 'true')
    await user.click(runButton())
    expect(fetchMock).toHaveBeenCalledTimes(4)
    // A click on a token now would be overwritten by the run's selection, so it is ignored.
    expect(within(screen.getByTestId('tokens-a')).getByRole('radiogroup')).toHaveAttribute('aria-disabled', 'true')
    await user.click(radios('a')[0]!)
    expect(checked('a')).toBe(2)

    tokenizeAgain.release(jsonResponse(tokenizeResponse()))
    await waitFor(() => expect(screen.getByTestId('run-step')).toHaveTextContent(enUS.layers.running))
    expect(within(screen.getByTestId('tokens-a')).getByRole('radiogroup')).not.toHaveAttribute('aria-disabled')
    layers.release(jsonResponse(layersResponse()))
    await waitFor(() => expect(screen.queryByTestId('run-step')).toBeNull())
    expect(fetchMock).toHaveBeenCalledTimes(6)
  })

  it('stops after a failed row comparison: the new tokens stay, with no rows, no layers request and no "previous run" note', async () => {
    const fetchMock = mockFetch(jsonResponse(tokenizeResponse()), problem([{ code: 'TOKEN_EMBEDDINGS_FAILED' }], 500))
    const { user } = renderPage('en-US')
    await run(user)

    expect(fetchMock).toHaveBeenCalledTimes(2)
    expect(errorCodes()).toEqual(['TOKEN_EMBEDDINGS_FAILED'])
    expect(screen.getByRole('alert')).not.toHaveTextContent(enUS.results.keptPrevious)
    expect(radios('a')).toHaveLength(3)
    expect(screen.queryByTestId('row-comparison')).toBeNull()
    expect(screen.queryByTestId('layer-chart')).toBeNull()
  })

  it('compares only the table rows at position 0 and says why the layers are not compared', async () => {
    const atZero = { ...compareResponse, tokenA: { position: 0, id: 785, value: 'The' }, tokenB: { position: 0, id: 785, value: 'The' } }
    const fetchMock = mockFetch(
      jsonResponse(tokenizeResponse()),
      jsonResponse(compareResponse),
      jsonResponse(layersResponse()),
      jsonResponse(tokenizeResponse()),
      jsonResponse(atZero),
    )
    const { user } = renderPage('en-US')
    await run(user)
    await user.click(radios('a')[0]!)
    await user.click(radios('b')[0]!)
    await run(user)

    expect(fetchMock).toHaveBeenCalledTimes(5)
    expect(sent(fetchMock, 4)).toEqual({ url: endpoints.compareRows, body: { textA: 'The river bank', textB: 'The savings bank', positionA: 0, positionB: 0 } })
    expect(screen.getByTestId('layers-blocker')).toHaveTextContent(enUS.warning.positionZero)
  })

  it('reports an unexpected error instead of ending the run silently', async () => {
    mockFetch({} as Response) // not a Response: reading it throws
    const { user } = renderPage('en-US')
    await run(user)

    expect(errorCodes()).toEqual(['UNKNOWN_ERROR'])
  })

  it('aborts the request in flight when the page closes', async () => {
    const pending = deferred()
    const fetchMock = vi.fn<typeof fetch>().mockReturnValueOnce(pending.promise)
    vi.stubGlobal('fetch', fetchMock)
    const { user, unmount } = renderPage('en-US')
    await user.click(runButton())

    unmount()
    expect(fetchMock.mock.calls[0]![1]!.signal!.aborted).toBe(true)
  })

  it('names the reference token in the tooltip of each reference point, and the largest-difference button by what it explains', async () => {
    mockFetch(jsonResponse(tokenizeResponse()), jsonResponse({ ...compareResponse, exactlyIdentical: false, maxAbsDifference: 0.000123 }), jsonResponse(layersResponse()))
    const { user } = renderPage('en-US')
    await run(user)

    expect(screen.getByTestId('layer-chart').querySelector('[data-series="reference"][data-state="2"]')).toHaveAccessibleName(
      'Layer 2, reference: cosine similarity 0.22, reference token “ river”, position 1',
    )
    expect(within(screen.getByTestId('row-comparison')).getByRole('button', { name: enUS.compare.maxDiff })).toBeInTheDocument()
  })

  it('shows the ✓ sentence only when a token is selected in each sentence', async () => {
    mockFetch(jsonResponse(tokenizeResponse()))
    const { user } = renderPage('en-US')
    await user.type(textA(), '!')
    await run(user)

    expect(screen.queryByTestId('tokens-select')).toBeNull()
    expect(screen.getByTestId('select-both')).toHaveTextContent(enUS.warning.selectBoth)
    await user.click(radios('a')[2]!)
    await user.click(radios('b')[2]!)
    expect(screen.getByTestId('tokens-select')).toHaveTextContent(enUS.tokens.select)
  })

  it('recognises an example of the other language after a switch, so its hint matches what Run does', async () => {
    const { i18n } = renderPage('en-US')
    await act(() => changeAppLanguage(i18n, 'pt-BR'))

    expect(exampleSelect().value).toBe('prefix')
    expect(screen.getByTestId('example-hint')).toHaveTextContent(ptBR.examples.prefix.hint)
  })
})

describe('TokenEmbeddingsLabPage — errors', () => {
  it.each([
    ['MODEL_FILES_MISSING', 409, { files: ['model.safetensors'] }, enUS.errors.modelFilesMissing, ptBR.errors.modelFilesMissing],
    ['MODEL_FILES_INVALID', 409, { reason: 'size' }, 'The model files are invalid (size).', 'Os arquivos do modelo são inválidos (size).'],
    ['OPERATION_BUSY', 409, {}, enUS.errors.operationBusy, ptBR.errors.operationBusy],
    ['COMPUTATION_TIMEOUT', 504, { seconds: 50 }, 'The calculation took longer than 50 s and was stopped.', 'O cálculo levou mais de 50 s e foi interrompido.'],
    ['TOKEN_EMBEDDINGS_FAILED', 500, {}, enUS.errors.failed, ptBR.errors.failed],
  ] as const)('shows %s from the layers step in both languages and keeps the tokens and the row comparison of the run', async (code, status, parameters, english, portuguese) => {
    mockFetch(jsonResponse(tokenizeResponse()), jsonResponse(compareResponse), problem([{ code, parameters }], status))
    const { user, i18n } = renderPage('en-US')
    await run(user)

    expect(errorCodes()).toEqual([code])
    expect(screen.getByRole('alert')).toHaveTextContent(english)
    expect(screen.getByTestId('row-comparison')).toBeInTheDocument()
    expect(screen.queryByTestId('layer-chart')).toBeNull()
    await act(() => changeAppLanguage(i18n, 'pt-BR'))
    expect(screen.getByRole('alert')).toHaveTextContent(portuguese)
  })

  it('keeps the previous results, marked as such, when tokenizing fails', async () => {
    mockFetch(
      jsonResponse(tokenizeResponse()),
      jsonResponse(compareResponse),
      jsonResponse(layersResponse()),
      problem([{ code: 'MODEL_FILES_MISSING', parameters: { files: ['model.safetensors'] } }], 409),
    )
    const { user } = renderPage('en-US')
    await run(user)
    await run(user)

    expect(errorCodes()).toEqual(['MODEL_FILES_MISSING'])
    expect(screen.getByRole('alert')).toHaveTextContent(enUS.results.keptPrevious)
    expect(screen.getByTestId('layer-chart')).toBeInTheDocument()
  })

  it('reports a field error with the sentence it belongs to', async () => {
    mockFetch(problem([{ code: 'TOO_MANY_TOKENS', field: 'textB', parameters: { max: 32, actual: 40 } }], 400))
    const { user } = renderPage('en-US')
    await run(user)

    expect(screen.getByRole('alert')).toHaveTextContent('Sentence B: The sentence has 40 tokens; this lab accepts up to 32.')
  })

  it('treats a proxy error without a problem body as a network error', async () => {
    mockFetch(new Response('Bad gateway', { status: 502 }))
    const { user } = renderPage('en-US')
    await run(user)

    expect(errorCodes()).toEqual(['NETWORK_ERROR'])
  })
})

describe('TokenEmbeddingsLabPage — language switch', () => {
  it('keeps the texts, selections and results, sends no request and formats numbers for the new language', async () => {
    const fetchMock = mockFetch(jsonResponse(tokenizeResponse()), jsonResponse(compareResponse), jsonResponse(layersResponse()))
    const { user, i18n } = renderPage('en-US')
    await run(user)

    await act(() => changeAppLanguage(i18n, 'pt-BR'))

    expect(fetchMock).toHaveBeenCalledTimes(3)
    expect([textA().value, textB().value]).toEqual(aboutExamples['en-US'].sentences)
    // The English sentences are still an example; the selector names it in Portuguese.
    expect(exampleSelect().value).toBe('prefix')
    expect([checked('a'), checked('b')]).toEqual([2, 2])
    expect(screen.getByTestId('row-comparison')).toHaveTextContent('8 primeiros e 3 últimos de 1.024 números')
    expect(screen.getByTestId('row-numbers-a')).toHaveTextContent('0,0123; -0,5000')
    expect(screen.getByTestId('partial-run')).toHaveTextContent(ptBR.layers.partial)
    expect(screen.getByTestId('layer-chart').querySelector('[data-series="same"][data-state="3"]')).toHaveAccessibleName(
      'Camada 3: similaridade de cosseno 0,97, maior diferença 1,5',
    )
    expect(radios('a')[2]).toHaveAccessibleName(/ID 6073 · posição 2/)
    expect(document.documentElement.lang).toBe('pt-BR')
  })
})

describe('chartMinimum', () => {
  it('rounds the lowest value down to 0.1, stays below 1 and never goes under −1', () => {
    expect(chartMinimum([1, 0.97, 0.21])).toBe(0.2)
    expect(chartMinimum([1, 1])).toBe(0.9)
    expect(chartMinimum([-1, 0.5])).toBe(-1)
    expect(chartMinimum([0.3])).toBe(0.3)
    expect(chartMinimum([])).toBe(0.9)
  })
})
