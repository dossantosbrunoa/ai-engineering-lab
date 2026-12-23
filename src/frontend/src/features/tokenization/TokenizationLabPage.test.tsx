import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { act, fireEvent, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { changeAppLanguage } from '@/i18n'
import { renderWithProviders, stubBrowserLanguages } from '@/test/render'
import { TokenizationLabPage } from './TokenizationLabPage'
import enUSCommon from '@/i18n/locales/en-US/common.json'
import enUSTokenization from '@/i18n/locales/en-US/tokenization.json'
import ptBRCommon from '@/i18n/locales/pt-BR/common.json'
import ptBRTokenization from '@/i18n/locales/pt-BR/tokenization.json'
import type { ApiError, TokenizationResponse } from './types'

// Frontend test fixtures. Fetch is mocked in these tests only; they are not experiment evidence.
// The IDs and values of the Portuguese and emoji fixtures were produced by the real backend
// (Microsoft.ML.Tokenizers 3.0.0, o200k_base); TokenizationRunnerTests asserts the same IDs
// (Samples_ProduceTheRecordedIds and Emoji_PartialCharacterTokensHaveNoValue_ButKeepTheirIds).
const readDataset = (name: string) => readFileSync(resolve(process.cwd(), '../../datasets/tokenization', name), 'utf8')
const portugueseText = readDataset('portuguese.txt')

const tokens = (...items: Array<[number, string | null]>) => items.map(([id, value], index) => ({ index, id, value }))

const portugueseResponse: TokenizationResponse = {
  tokenizer: 'Tiktoken (Microsoft.ML.Tokenizers 3.0.0)',
  encoding: 'o200k_base',
  countingUnit: 'utf16-code-unit',
  tokens: tokens(
    [46, 'O'],
    [2193, ' program'],
    [3723, 'ador'],
    [50420, ' utiliza'],
    [3030, ' uma'],
    [108504, ' linguagem'],
    [334, ' de'],
    [98358, ' programação'],
    [1209, ' para'],
    [2193, ' program'],
    [277, 'ar'],
    [1713, ' um'],
    [17957, ' programa'],
    [13, '.'],
  ),
  metrics: { textLength: 78, tokenCount: 14 },
}

// "Hi 👋🏽": the emoji and its skin-tone modifier are split into byte pieces with no text of their own.
const emojiResponse: TokenizationResponse = {
  ...portugueseResponse,
  tokens: tokens([12194, 'Hi'], [61138, null], [233, null], [52622, null], [121, null]),
  metrics: { textLength: 7, tokenCount: 5 },
}

const jsonResponse = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

const problem = (errors: ApiError[], status = 400) =>
  jsonResponse({ type: 'about:blank', title: 'Invalid tokenization request', status, errors }, status)

function mockFetch(...responses: Array<Response | Error>) {
  const fetchMock = vi.fn<typeof fetch>()
  for (const response of responses) {
    if (response instanceof Error) fetchMock.mockRejectedValueOnce(response)
    else fetchMock.mockResolvedValueOnce(response)
  }
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

const sentBody = (fetchMock: ReturnType<typeof mockFetch>, call = 0) => JSON.parse(String(fetchMock.mock.calls[call]?.[1]?.body)) as unknown

const runButton = () => screen.getByRole('button', { name: /^(Run|Executar)$/ })
const resultsRegion = () => screen.getByRole('region', { name: /^(Results|Resultados)$/ })
const tokenBoxes = () => [...resultsRegion().querySelectorAll<HTMLElement>('li[data-token-index]')]
const highlighted = () => tokenBoxes().filter((box) => box.dataset.highlighted === 'true')
const dimmed = () => tokenBoxes().filter((box) => box.dataset.dimmed === 'true')
const visibleTooltip = () => document.querySelector<HTMLElement>('[data-token-tooltip]')
/** Waits for the visible tooltip of a token (its role="tooltip" twin only holds the announced details). */
const findTooltip = () =>
  waitFor(() => {
    const element = visibleTooltip()
    expect(element).not.toBeNull()
    return element!
  })

async function runWith(response: TokenizationResponse, language: 'en-US' | 'pt-BR' = 'pt-BR', text?: string) {
  stubBrowserLanguages(language)
  const fetchMock = mockFetch(jsonResponse(response))
  const user = userEvent.setup()
  const view = renderWithProviders(<TokenizationLabPage />)
  if (text !== undefined) {
    const textarea = screen.getByRole('textbox')
    await user.clear(textarea)
    await user.click(textarea)
    await user.paste(text)
  }
  await user.click(runButton())
  await waitFor(() => expect(tokenBoxes()).toHaveLength(response.tokens.length))
  return { ...view, user, fetchMock }
}

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('TokenizationLabPage — education', () => {
  type Language = 'en-US' | 'pt-BR'
  const rawSpec = () => readFileSync(resolve(process.cwd(), '../../docs/labs/LAB-006-tokenization.md'), 'utf8').replace(/\r\n/g, '\n')
  // The UI renders the spec's **bold** and *italic* as <strong> and <em>; textContent has no markers.
  const withoutMarkers = (text: string) => text.replace(/\*\*|\*/g, '')

  /** The About lines of one language in the spec ("### en-US" or "### pt-BR"), without the part labels. */
  const specAboutLines = (language: Language) => {
    const text = rawSpec()
    const start = text.indexOf(`### ${language}\n`, text.indexOf('## About this lab'))
    const end = text.indexOf(language === 'en-US' ? '### pt-BR\n' : '\n## ', start)
    expect(start).toBeGreaterThan(-1)
    return text
      .slice(start, end)
      .split('\n')
      .slice(1)
      .filter((line) => line.trim() !== '' && !/^\*\*Part \d — .*\(internal label, not rendered\)\*\*$/.test(line))
  }
  const specAboutParagraphs = (language: Language) => specAboutLines(language).map(withoutMarkers)
  /** The **bold** and *italic* words of the About text in the spec, in order. */
  const specEmphasis = (language: Language) =>
    specAboutLines(language).flatMap((line) =>
      [...line.matchAll(/\*\*(.+?)\*\*|\*(.+?)\*/g)].map((match) => (match[1] !== undefined ? `strong:${match[1]}` : `em:${match[2]}`)),
    )
  /** The subtitle line of one language in the spec's "Subtitle" section. */
  const specSubtitle = (language: Language) => {
    const text = rawSpec()
    const section = text.slice(text.indexOf('## Subtitle'), text.indexOf('## About this lab'))
    const line = section.split('\n').find((candidate) => candidate.startsWith(`- ${language}: `))
    expect(line).toBeDefined()
    return line!.slice(`- ${language}: `.length)
  }

  it('keeps the spec UI copy table equal to the shipped strings in both languages', () => {
    const resources = {
      'en-US': { tokenization: enUSTokenization, common: enUSCommon },
      'pt-BR': { tokenization: ptBRTokenization, common: ptBRCommon },
    }
    const lookup = (language: 'en-US' | 'pt-BR', key: string) => {
      const [namespace, path] = key.startsWith('common:') ? (['common', key.slice(7)] as const) : (['tokenization', key] as const)
      // Walks the JSON resource by the dotted key, for example "about.introduction.p1".
      return path.split('.').reduce<unknown>((node, part) => (node as Record<string, unknown> | undefined)?.[part], resources[language][namespace])
    }
    const raw = rawSpec()
    const table = raw.slice(raw.indexOf('### Required additional UI copy'), raw.indexOf('\n## API and architecture'))
    const rows = [...table.matchAll(/^\| `([^`]+)`[^|]*\| (.*) \| (.*) \|$/gm)]
    // Every table line except the header and the separator is a row the pattern read: none is skipped.
    expect(rows).toHaveLength(table.split('\n').filter((line) => line.startsWith('|')).length - 2)
    for (const [, key, en, pt] of rows) {
      expect({ key, value: lookup('en-US', key!) }).toEqual({ key, value: en })
      expect({ key, value: lookup('pt-BR', key!) }).toEqual({ key, value: pt })
    }

    // And the other way round: every string of the lab namespace is in the table, except the title, the
    // subtitle and the About text, which have their own sections (checked by the next test).
    const leaves = (node: unknown, prefix = ''): string[] =>
      typeof node === 'string'
        ? [prefix]
        : Object.entries(node as Record<string, unknown>).flatMap(([key, value]) => leaves(value, prefix ? `${prefix}.${key}` : key))
    const tableKeys = new Set(rows.map(([, key]) => key))
    const missing = leaves(enUSTokenization).filter(
      (key) => key !== 'title' && key !== 'subtitle' && !key.startsWith('about.') && !tableKeys.has(key),
    )
    expect(missing).toEqual([])
  })

  it.each([
    ['en-US', 'About this lab', ['Experiment', 'Under the hood'], 'LAB-006 — Tokenization', 'How is text turned into the sequence of numbers that a language model receives?'],
    ['pt-BR', 'Sobre este lab', ['Experimento', 'Por dentro do código'], 'LAB-006 — Tokenização', 'Como um texto é transformado na sequência de números que um modelo de linguagem recebe?'],
  ] as const)('shows the subtitle and the three-part About text verbatim from the spec in %s', (language, aboutName, headings, title, subtitle) => {
    stubBrowserLanguages(language)

    renderWithProviders(<TokenizationLabPage />)

    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent(title)
    expect(screen.getAllByRole('heading', { level: 2 }).map((heading) => heading.textContent)).toEqual(headings)

    const subtitleElement = screen.getByTestId('lab-subtitle')
    expect(subtitleElement).toHaveTextContent(subtitle)
    expect(subtitleElement.textContent).toBe(specSubtitle(language))

    // No visible heading and no card: one region named "About this lab", in three parts.
    const about = screen.getByTestId('lab-about-text')
    expect(about).toBe(screen.getByRole('region', { name: aboutName }))
    expect(within(about).queryAllByRole('heading')).toHaveLength(0)
    expect(subtitleElement.compareDocumentPosition(about) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    const paragraphsOf = (part: string) => [...about.querySelectorAll(`[data-about-part="${part}"] p`)].map((p) => p.textContent ?? '')
    expect(paragraphsOf('introduction')).toHaveLength(4)
    expect(paragraphsOf('usage')).toHaveLength(2)
    expect(paragraphsOf('conclusion')).toHaveLength(3)

    // The paragraphs are the spec's approved copy, word for word, all of them and in order.
    expect([...paragraphsOf('introduction'), ...paragraphsOf('usage'), ...paragraphsOf('conclusion')]).toEqual(
      specAboutParagraphs(language),
    )
    // The same words are emphasized as in the spec, in the same order and with the same element.
    const shownEmphasis = [...about.querySelectorAll('strong, em')].map((element) => `${element.tagName.toLowerCase()}:${element.textContent}`)
    expect(shownEmphasis.length).toBeGreaterThan(0)
    expect(shownEmphasis).toEqual(specEmphasis(language))

    // The About text comes before every control, and there is no optional extra block.
    expect(about.compareDocumentPosition(screen.getByRole('textbox')) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    expect(document.querySelector('details')).toBeNull()
  })

  // The conclusion names texts to try, and says what this tokenizer does with them. Those results are checked by
  // TokenizationRunnerTests (SameLength_CanProduceDifferentTokenCounts, WordOrder_SameIds_DifferentSequence,
  // SameWord_DifferentMeanings_SameId) with these exact texts: change the text, this list and those tests together.
  const backendTests = () =>
    readFileSync(resolve(process.cwd(), '../backend/AiEngineeringLab.Tests/Features/Tokenization/TokenizationRunnerTests.cs'), 'utf8')
  it.each([
    [
      'en-US',
      enUSTokenization,
      ['“house”', '“xqzpt”', '“The dog bit the man.”', '“The man bit the dog.”', '“I sat by the river bank.”', '“I deposited money at the bank.”', '“bank”'],
    ],
    [
      'pt-BR',
      ptBRTokenization,
      ['“tempo”', '“xqzpt”', '“O cachorro mordeu o homem.”', '“O homem mordeu o cachorro.”', '“Sentei no banco da praça.”', '“Depositei dinheiro no banco.”', '“banco”'],
    ],
  ] as const)('names in the %s conclusion exactly the example texts checked by the backend tests', (_language, resources, examples) => {
    const conclusion = resources.about.conclusion.p1
    for (const example of examples) expect(conclusion).toContain(example)
    // No other quoted text to try: a new example needs a backend test first.
    expect(conclusion.match(/“[^”]+”/g)).toEqual(examples)
    // And each one is a string literal of the backend tests; the single words as the token, with the space before it.
    const source = backendTests()
    for (const example of examples) {
      const text = example.slice(1, -1)
      expect(source.includes(`"${text}"`) || source.includes(`" ${text}"`), example).toBe(true)
    }
  })

  it('lists only backend files under the hood', () => {
    stubBrowserLanguages('en-US')

    renderWithProviders(<TokenizationLabPage />)

    const underTheHood = screen.getByRole('region', { name: 'Under the hood' })
    const paths = within(underTheHood)
      .getAllByRole('listitem')
      .map((item) => item.querySelector('code')?.textContent)
    expect(paths).toEqual([
      'src/backend/AiEngineeringLab.Api/Features/Tokenization/Domain/TextTokenizer.cs',
      'src/backend/AiEngineeringLab.Api/Features/Tokenization/Application/TokenizationRunner.cs',
      'src/backend/AiEngineeringLab.Api/Features/Tokenization/Application/TokenizationValidator.cs',
      'src/backend/AiEngineeringLab.Api/Features/Tokenization/Endpoints/TokenizationEndpoints.cs',
    ])
    for (const path of paths) expect(readFileSync(resolve(process.cwd(), '../..', path!), 'utf8')).toBeTruthy()
  })

  it('puts each box right after its one-line title and the help texts below the boxes', async () => {
    await runWith(portugueseResponse, 'en-US')

    // Same three rows on both sides (title, box, footer): no help line above either box.
    const textarea = screen.getByRole('textbox')
    expect(textarea.previousElementSibling).toHaveTextContent(/^Input text$/)
    expect(resultsRegion().previousElementSibling).toHaveTextContent(/^Results$/)
    const legend = screen.getByText(/^Each box represents a token, in order\./)
    expect(resultsRegion().compareDocumentPosition(legend) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    expect(textarea.parentElement?.children).toHaveLength(3)
    expect(resultsRegion().parentElement?.children).toHaveLength(3)
  })

  it('uses only the body text size inside the lab (no text-xs, text-sm or text-lg)', async () => {
    await runWith(portugueseResponse, 'en-US')

    const article = document.querySelector('article')!
    expect(article.querySelectorAll('.text-xs, .text-sm, .text-lg')).toHaveLength(0)
  })
})

describe('TokenizationLabPage — samples', () => {
  it.each([
    ['pt-BR', 'portuguese.txt'],
    ['en-US', 'english.txt'],
  ] as const)('starts with the sample for the initial language (%s) without calling the API', (language, file) => {
    stubBrowserLanguages(language)
    const fetchMock = mockFetch()

    renderWithProviders(<TokenizationLabPage />)

    expect(screen.getByRole('textbox')).toHaveValue(readDataset(file))
    expect(screen.getByTestId('sample-info')).toHaveTextContent(`datasets/tokenization/${file}`)
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it.each([
    ['Portuguese', 'portuguese.txt'],
    ['English', 'english.txt'],
    ['Japanese (日本語)', 'japanese.txt'],
    ['JSON', 'sample.json'],
    ['C#', 'csharp.txt'],
  ])('loads the %s sample exactly as the dataset file, without a request', async (name, file) => {
    stubBrowserLanguages('en-US')
    const fetchMock = mockFetch()
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)

    await user.click(screen.getByRole('button', { name }))

    const content = readDataset(file)
    expect(content).not.toContain('\r')
    expect(screen.getByRole('textbox')).toHaveValue(content)
    expect(screen.getByRole('button', { name })).toHaveAttribute('aria-pressed', 'true')
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('shows the same raw samples with translated button names in pt-BR', async () => {
    stubBrowserLanguages('pt-BR')
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)

    await user.click(screen.getByRole('button', { name: 'Inglês' }))

    expect(screen.getByRole('textbox')).toHaveValue(readDataset('english.txt'))
    expect(screen.getByTestId('sample-info')).toHaveTextContent('Procure partes compartilhadas por palavras diferentes.')
  })
})

describe('TokenizationLabPage — running', () => {
  it('sends the exact text and shows the real response in order, with the tokenizer identity and two metrics', async () => {
    const { fetchMock } = await runWith(portugueseResponse)

    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(fetchMock.mock.calls[0]?.[0]).toBe('/api/labs/tokenization/run')
    expect(sentBody(fetchMock)).toEqual({ text: portugueseText })

    expect(tokenBoxes().map((box) => box.dataset.tokenId)).toEqual(portugueseResponse.tokens.map((token) => String(token.id)))
    expect(screen.getByTestId('tokenizer-identity')).toHaveTextContent('Tokenizer: Tiktoken (Microsoft.ML.Tokenizers 3.0.0) · Encoding (nome do vocabulário e das regras): o200k_base')
    expect([...document.querySelectorAll('[data-metric]')].map((el) => [el.getAttribute('data-metric'), el.textContent])).toEqual([
      ['characters', '78'],
      ['tokens', '14'],
    ])
    expect(screen.queryByText(/Medição real/)).not.toBeInTheDocument() // Only simulations have a label.
  })

  it('shows a leading space with a visible marker without changing the token value', async () => {
    await runWith(portugueseResponse)

    const program = tokenBoxes()[1]!
    expect(program.querySelector('[aria-hidden="true"]')).toHaveTextContent('·program')
    // Screen readers usually skip a leading space inside quotes, so the space is named.
    expect(within(program).getByText(/espaço, “program”/)).toHaveClass('sr-only')
  })

  it('shows every box the same way at rest, so color never suggests that two tokens are equal', async () => {
    await runWith(portugueseResponse)

    const classes = new Set(tokenBoxes().map((box) => box.className))
    expect(classes.size).toBe(1)
    expect(highlighted()).toHaveLength(0)
    expect(dimmed()).toHaveLength(0)
    // No per-ID color note: there are no per-ID colors to warn about.
    expect(screen.queryByText(/mesma cor|same color/)).not.toBeInTheDocument()
  })

  it('highlights all and only the occurrences of the hovered ID, fades the others, and restores them when the pointer leaves', async () => {
    const { user } = await runWith(portugueseResponse)

    await user.hover(tokenBoxes()[1]!)
    // The highlight follows the hover tooltip, which opens after the 150 ms tooltip delay.
    await waitFor(() => expect(highlighted().map((box) => box.dataset.tokenIndex)).toEqual(['1', '9']))
    expect(dimmed()).toHaveLength(12)
    expect(dimmed()).not.toContain(tokenBoxes()[9])

    await user.unhover(resultsRegion().querySelector('ol')!)
    expect(highlighted()).toHaveLength(0)
    expect(dimmed()).toHaveLength(0)
  })

  it('shows the token data in a tooltip; the ID is never formatted for the language', async () => {
    const { user } = await runWith(portugueseResponse, 'en-US')

    await user.hover(tokenBoxes()[5]!)
    const tooltip = await findTooltip()

    expect(tooltip).toHaveTextContent('Token 6 of 14')
    expect(tooltip).toHaveTextContent('Token value·linguagem')
    expect(tooltip).toHaveTextContent('Token ID108504')
    expect(tooltip).not.toHaveTextContent('108,504')
    expect(tooltip).toHaveTextContent('Position: 6 of 14')
    expect(tooltip).toHaveTextContent('Occurrences: 1')
  })

  it('makes the token list a single Tab stop; arrows, Home and End move between tokens and highlight on focus', async () => {
    const { user } = await runWith(portugueseResponse, 'en-US')

    expect(tokenBoxes().filter((box) => box.tabIndex === 0)).toHaveLength(1)
    tokenBoxes()[0]!.focus()
    await user.keyboard('{ArrowRight}')
    expect(document.activeElement).toBe(tokenBoxes()[1])
    expect(highlighted().map((box) => box.dataset.tokenIndex)).toEqual(['1', '9'])
    expect(dimmed()).toHaveLength(12)
    expect(await findTooltip()).toHaveTextContent('Occurrences: 2')
    // The roving Tab stop follows the focus.
    expect(tokenBoxes()[1]!.tabIndex).toBe(0)
    expect(tokenBoxes()[0]!.tabIndex).toBe(-1)

    await user.keyboard('{End}')
    expect(document.activeElement).toBe(tokenBoxes()[13])
    await user.keyboard('{Home}')
    expect(document.activeElement).toBe(tokenBoxes()[0])
    await user.keyboard('{ArrowLeft}')
    expect(document.activeElement).toBe(tokenBoxes()[0])

    // Tab leaves the list; the highlight from focus goes away.
    await user.tab()
    expect(tokenBoxes()).not.toContain(document.activeElement)
    expect(highlighted()).toHaveLength(0)
    expect(dimmed()).toHaveLength(0)
    await waitFor(() => expect(visibleTooltip()).toBeNull())
  })

  it('marks the highlight with an outline and an underline, and fades the others with gray text instead of transparency', async () => {
    const { user } = await runWith(portugueseResponse)

    await user.hover(tokenBoxes()[1]!)
    await waitFor(() => expect(highlighted()).toHaveLength(2))

    for (const box of highlighted()) {
      expect(box).toHaveClass('underline', 'outline-2', 'bg-indigo-100')
      // The classes are joined without tailwind-merge: a second background class would win in the CSS.
      expect(box).not.toHaveClass('bg-slate-50')
    }
    for (const box of dimmed()) {
      expect(box).toHaveClass('text-slate-500')
      expect(box.className).not.toMatch(/opacity-/)
    }
  })

  it('selects a token with a click: the tooltip opens, the highlight stays after the pointer leaves, and Esc clears it', async () => {
    const { user } = await runWith(portugueseResponse, 'en-US')

    await user.click(tokenBoxes()[9]!)
    expect(document.activeElement).toBe(tokenBoxes()[9])
    expect(await findTooltip()).toHaveTextContent('Token 10 of 14')

    await user.unhover(resultsRegion().querySelector('ol')!)
    expect(highlighted().map((box) => box.dataset.tokenIndex)).toEqual(['1', '9'])
    expect(visibleTooltip()).toHaveTextContent('Token 10 of 14')

    await user.keyboard('{Escape}')
    expect(highlighted()).toHaveLength(0)
    expect(dimmed()).toHaveLength(0)
    await waitFor(() => expect(visibleTooltip()).toBeNull())
  })

  it('opens the token data with a tap on a touch screen', async () => {
    const { user } = await runWith(portugueseResponse, 'en-US')

    await user.pointer({ keys: '[TouchA]', target: tokenBoxes()[2]! })

    expect(await findTooltip()).toHaveTextContent('Token 3 of 14')
    expect(visibleTooltip()).toHaveTextContent('Token ID3723')
    expect(document.activeElement).toBe(tokenBoxes()[2])
    expect(highlighted()).toEqual([tokenBoxes()[2]])
  })

  it('clears the selection on a tap outside the results box, even when the browser keeps the focus on the token', async () => {
    const { user } = await runWith(portugueseResponse, 'en-US')
    await user.click(tokenBoxes()[1]!)
    expect(highlighted()).toHaveLength(2)

    // Touch browsers often keep the focus when an empty area is tapped: fireEvent changes no focus, so only
    // the document click listener can end the selection here.
    fireEvent.click(screen.getByTestId('lab-subtitle'))

    expect(highlighted()).toHaveLength(0)
    expect(tokenBoxes()).not.toContain(document.activeElement)
    await waitFor(() => expect(visibleTooltip()).toBeNull())
  })

  it('keeps the selection after a press inside the results box that does not move the focus (scrollbar, touch)', async () => {
    const { user } = await runWith(portugueseResponse, 'en-US')
    await user.click(tokenBoxes()[1]!)

    // fireEvent moves no focus, like a press on the scrollbar or a touch tap. (On desktop, a mouse press on
    // the box padding moves the focus to the page, and the list's blur handler ends the selection.)
    fireEvent.click(resultsRegion())

    expect(highlighted().map((box) => box.dataset.tokenIndex)).toEqual(['1', '9'])
    expect(visibleTooltip()).toHaveTextContent('Token 2 of 14')
  })

  it('keeps the selection and the tooltip when the learner clicks inside the tooltip to copy the ID', async () => {
    const { user } = await runWith(portugueseResponse, 'en-US')
    await user.click(tokenBoxes()[1]!)
    await user.unhover(resultsRegion().querySelector('ol')!)
    const tooltip = await findTooltip()

    // pointerEventsCheck off: jsdom gives every element a 0x0 box, so hideWhenDetached marks the tooltip as
    // detached and sets pointer-events: none. In a browser the token is on screen and the tooltip is clickable.
    await userEvent.setup({ pointerEventsCheck: 0 }).click(tooltip)

    expect(document.activeElement).toBe(tooltip)
    expect(highlighted().map((box) => box.dataset.tokenIndex)).toEqual(['1', '9'])
    expect(visibleTooltip()).toHaveTextContent('Token ID2193')

    // Clicking elsewhere afterwards ends the selection.
    await user.click(screen.getByTestId('lab-subtitle'))
    expect(highlighted()).toHaveLength(0)
    await waitFor(() => expect(visibleTooltip()).toBeNull())
  })

  /** Selects " program" (index 1) with a click and moves the focus into its tooltip, as a learner copying the ID. */
  async function focusTooltipOfSecondToken() {
    const view = await runWith(portugueseResponse, 'en-US')
    await view.user.click(tokenBoxes()[1]!)
    await view.user.unhover(resultsRegion().querySelector('ol')!)
    const tooltip = await findTooltip()
    // pointerEventsCheck off: see the previous test (jsdom treats the tooltip as detached).
    await userEvent.setup({ pointerEventsCheck: 0 }).click(tooltip)
    expect(document.activeElement).toBe(tooltip)
    return { ...view, tooltip }
  }

  it('keeps the selection when a drag starts inside the tooltip and ends outside it', async () => {
    const { tooltip } = await focusTooltipOfSecondToken()

    // The browser sends such a click to a common ancestor, here <body>.
    fireEvent.pointerDown(tooltip)
    fireEvent.click(document.body)

    expect(highlighted().map((box) => box.dataset.tokenIndex)).toEqual(['1', '9'])
    expect(visibleTooltip()).toHaveTextContent('Token 2 of 14')

    // A press that starts outside still ends the selection.
    fireEvent.pointerDown(screen.getByTestId('lab-subtitle'))
    fireEvent.click(screen.getByTestId('lab-subtitle'))
    expect(highlighted()).toHaveLength(0)
  })

  it('keeps the selection when a press starts on a token and ends outside the results box', async () => {
    const { user } = await runWith(portugueseResponse, 'en-US')

    // No selection yet: the press selects the token (it takes the focus), and the click goes to <body>.
    fireEvent.pointerDown(tokenBoxes()[1]!)
    act(() => tokenBoxes()[1]!.focus())
    fireEvent.click(document.body)
    expect(highlighted().map((box) => box.dataset.tokenIndex)).toEqual(['1', '9'])

    // With a selection: a press on another token moves it there, and releasing outside keeps it.
    fireEvent.pointerDown(tokenBoxes()[3]!)
    act(() => tokenBoxes()[3]!.focus())
    fireEvent.click(document.body)
    expect(highlighted().map((box) => box.dataset.tokenIndex)).toEqual(['3'])
    expect(document.activeElement).toBe(tokenBoxes()[3])

    // A press that starts outside still ends the selection.
    await user.click(screen.getByTestId('lab-subtitle'))
    expect(highlighted()).toHaveLength(0)
  })

  it('forgets a press that cannot become a click: right button or a gesture the browser cancelled', async () => {
    const { user } = await runWith(portugueseResponse, 'en-US')

    // A right-click inside the results box, then a click without a press (a button activated from the keyboard).
    await user.click(tokenBoxes()[1]!)
    fireEvent.pointerDown(resultsRegion(), { button: 2 })
    fireEvent.click(document.body)
    expect(highlighted()).toHaveLength(0)

    // A touch gesture inside the results box that the browser cancelled (it became a scroll), then such a click.
    await user.click(tokenBoxes()[1]!)
    fireEvent.pointerDown(resultsRegion())
    fireEvent.pointerCancel(resultsRegion())
    fireEvent.click(document.body)
    expect(highlighted()).toHaveLength(0)
  })

  it('keeps the focus on a token after Esc when a click outside does not take it (Safari buttons)', async () => {
    stubBrowserLanguages('en-US')
    mockFetch(jsonResponse(portugueseResponse), jsonResponse(emojiResponse))
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)
    await user.click(runButton())
    await waitFor(() => expect(tokenBoxes()).toHaveLength(14))

    act(() => tokenBoxes()[3]!.focus())
    await user.keyboard('{Escape}')
    expect(highlighted()).toHaveLength(0)
    expect(document.activeElement).toBe(tokenBoxes()[3])

    // In Safari a click on a button does not move the focus to it: the token keeps it, so the new result
    // moves it to its first token.
    fireEvent.pointerDown(runButton())
    fireEvent.click(runButton())
    expect(document.activeElement).toBe(tokenBoxes()[3])
    await waitFor(() => expect(tokenBoxes()).toHaveLength(5))
    await waitFor(() => expect(document.activeElement).toBe(tokenBoxes()[0]))
  })

  it('returns the focus to the token when the learner presses Esc inside the tooltip', async () => {
    const { user } = await focusTooltipOfSecondToken()

    await user.keyboard('{Escape}')

    expect(document.activeElement).toBe(tokenBoxes()[1])
    expect(highlighted()).toHaveLength(0)
    await waitFor(() => expect(visibleTooltip()).toBeNull())
  })

  it('selects another token when it is clicked while the focus is in the tooltip', async () => {
    const { user } = await focusTooltipOfSecondToken()

    await user.click(tokenBoxes()[3]!)

    expect(document.activeElement).toBe(tokenBoxes()[3])
    expect(highlighted().map((box) => box.dataset.tokenIndex)).toEqual(['3'])
    await waitFor(() => expect(visibleTooltip()).toHaveTextContent('Token 4 of 14'))
  })

  it('lets the keyboard take over from a resting pointer: highlight and tooltip show the same token', async () => {
    const { user } = await runWith(portugueseResponse, 'en-US')
    tokenBoxes()[0]!.focus()
    await user.hover(tokenBoxes()[5]!)
    expect(await findTooltip()).toHaveTextContent('Token 6 of 14')

    await user.keyboard('{ArrowRight}')

    expect(document.activeElement).toBe(tokenBoxes()[1])
    await waitFor(() => expect(visibleTooltip()).toHaveTextContent('Token 2 of 14'))
    expect(highlighted().map((box) => box.dataset.tokenIndex)).toEqual(['1', '9'])
  })

  it('selects again after Esc, with the arrow keys or a click on the same token', async () => {
    const { user } = await runWith(portugueseResponse, 'en-US')
    await user.click(tokenBoxes()[1]!)
    await user.keyboard('{Escape}')
    expect(highlighted()).toHaveLength(0)

    await user.click(tokenBoxes()[1]!)
    expect(highlighted().map((box) => box.dataset.tokenIndex)).toEqual(['1', '9'])
    await user.unhover(resultsRegion().querySelector('ol')!)
    expect(await findTooltip()).toHaveTextContent('Token 2 of 14')

    await user.keyboard('{Escape}')
    await user.keyboard('{ArrowRight}')
    expect(highlighted().map((box) => box.dataset.tokenIndex)).toEqual(['2'])
    expect(await findTooltip()).toHaveTextContent('Token 3 of 14')
  })

  it('announces the token once: the box names it and its value, the tooltip adds only ID and occurrences', async () => {
    const { user } = await runWith(portugueseResponse)
    tokenBoxes()[0]!.focus()
    await user.keyboard('{ArrowRight}')

    const box = tokenBoxes()[1]!
    const name = box.querySelector('.sr-only')!.textContent
    expect(name).toBe('Token 2 de 14: espaço, “program”')
    // { hidden: true }: jsdom gives every element a 0x0 box, so hideWhenDetached marks the tooltip as
    // detached (visibility: hidden). In a browser the token is on screen and the tooltip is visible.
    const announced = await screen.findByRole('tooltip', { hidden: true })
    expect(announced).toHaveTextContent(/^ID 2193, ocorrências: 2$/)
    expect(box).toHaveAccessibleDescription('ID 2193, ocorrências: 2')
  })

  it('shows a whitespace-only token in the tooltip and to screen readers when it gets the focus', async () => {
    const whitespaceResponse: TokenizationResponse = {
      ...portugueseResponse,
      tokens: tokens([12194, 'Hi'], [220, ' '], [1137, 'line']),
      metrics: { textLength: 7, tokenCount: 3 },
    }
    const { user } = await runWith(whitespaceResponse, 'en-US', 'Hi line')

    tokenBoxes()[0]!.focus()
    await user.keyboard('{ArrowRight}')

    const tooltip = await findTooltip()
    expect(tooltip).toHaveTextContent('Token valueWhitespace:·')
    expect(tooltip).toHaveTextContent('Token ID220')
    expect(within(tokenBoxes()[1]!).getByText(/Whitespace: space/)).toHaveClass('sr-only')
  })

  it('shows part-of-a-character tokens honestly, with their IDs and the submitted text as reference', async () => {
    const { user } = await runWith(emojiResponse, 'en-US', 'Hi 👋🏽')

    const boxes = tokenBoxes()
    expect(boxes).toHaveLength(5)
    expect(boxes[1]!.querySelector('[aria-hidden="true"]')).toHaveTextContent('⋯')
    expect(screen.getByText(/^Some characters, such as many emoji, take several bytes in UTF-8, the format the tokenizer works with/)).toHaveTextContent('they appear as ⋯ in a box with a dashed border')
    expect(screen.getByTestId('submitted-text')).toHaveTextContent('Hi 👋🏽')

    await user.hover(boxes[3]!)
    const tooltip = await findTooltip()
    expect(tooltip).toHaveTextContent('Token valueContains part of a character')
    expect(tooltip).toHaveTextContent('Token ID52622')
  })

  it('marks the results as belonging to the previous input after the text is edited', async () => {
    const { user } = await runWith(portugueseResponse)
    expect(screen.queryByTestId('stale-note')).not.toBeInTheDocument()

    await user.type(screen.getByRole('textbox'), '!')

    expect(screen.getByTestId('stale-note')).toHaveTextContent('Exibindo os resultados da última execução.')
    expect(screen.getByTestId('submitted-text').textContent).toBe(portugueseText)
    expect(tokenBoxes()).toHaveLength(14)
  })

  it('clears the input and the result without a request, and ignores a late response after Clear', async () => {
    stubBrowserLanguages('en-US')
    let resolveFetch: (response: Response) => void = () => {}
    const fetchMock = vi.fn<typeof fetch>(() => new Promise<Response>((resolvePromise) => (resolveFetch = resolvePromise)))
    vi.stubGlobal('fetch', fetchMock)
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)

    await user.click(runButton())
    expect(screen.getByRole('status')).toHaveTextContent('Loading…')
    await user.click(screen.getByRole('button', { name: 'Clear' }))
    await act(async () => resolveFetch(jsonResponse(portugueseResponse)))

    expect(screen.getByRole('textbox')).toHaveValue('')
    expect(tokenBoxes()).toHaveLength(0)
    expect(screen.getByText('Run the experiment to see the tokens.')).toBeInTheDocument()
    expect(fetchMock).toHaveBeenCalledTimes(1)
  })

  it('moves the focus to the first new token when a result arrives while a token has the focus', async () => {
    stubBrowserLanguages('en-US')
    let resolveSecond: (response: Response) => void = () => {}
    const fetchMock = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(jsonResponse(portugueseResponse))
      .mockImplementationOnce(() => new Promise<Response>((resolvePromise) => (resolveSecond = resolvePromise)))
    vi.stubGlobal('fetch', fetchMock)
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)
    await user.click(runButton())
    await waitFor(() => expect(tokenBoxes()).toHaveLength(14))

    // The learner starts a second run, then moves the focus back to a token of the previous result (still shown
    // while the request runs) before the answer arrives.
    await user.click(runButton())
    act(() => tokenBoxes()[3]!.focus())
    await act(async () => resolveSecond(jsonResponse(emojiResponse)))

    await waitFor(() => expect(tokenBoxes()).toHaveLength(5))
    await waitFor(() => expect(document.activeElement).toBe(tokenBoxes()[0]))
  })
})

describe('TokenizationLabPage — language switch', () => {
  it('keeps text, result, stale note and errors without a new request, and formats counts for the language', async () => {
    stubBrowserLanguages('en-US')
    const longResponse: TokenizationResponse = { ...portugueseResponse, metrics: { textLength: 5000, tokenCount: 14 } }
    const fetchMock = mockFetch(jsonResponse(longResponse), problem([{ code: 'TEXT_TOO_LONG', field: 'text', parameters: { max: 5000, actual: 6001 } }]))
    const user = userEvent.setup()
    const { i18n } = renderWithProviders(<TokenizationLabPage />)

    await user.click(runButton())
    await waitFor(() => expect(tokenBoxes()).toHaveLength(14))
    await user.type(screen.getByRole('textbox'), '?')
    await user.click(runButton())
    await screen.findByRole('alert')
    const textBefore = (screen.getByRole('textbox') as HTMLTextAreaElement).value
    expect(screen.getByRole('alert')).toHaveTextContent('This lab accepts at most 5,000 characters (received 6,001).')
    expect(document.querySelector('[data-metric="characters"]')).toHaveTextContent('5,000')

    await act(() => changeAppLanguage(i18n, 'pt-BR'))

    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('LAB-006 — Tokenização')
    expect(screen.getByRole('textbox')).toHaveValue(textBefore)
    expect(tokenBoxes()).toHaveLength(14)
    expect(screen.getByTestId('stale-note')).toHaveTextContent('Exibindo os resultados da última execução.')
    expect(screen.getByRole('alert')).toHaveTextContent('Este lab aceita no máximo 5.000 caracteres (recebido: 6.001).')
    expect(document.querySelector('[data-metric="characters"]')).toHaveTextContent('5.000')
    expect(document.documentElement.lang).toBe('pt-BR')
    expect(fetchMock).toHaveBeenCalledTimes(2)
  })

  it('does not replace the text with the other language sample after a switch', async () => {
    stubBrowserLanguages('en-US')
    const { i18n } = renderWithProviders(<TokenizationLabPage />)

    await act(() => changeAppLanguage(i18n, 'pt-BR'))

    expect(screen.getByRole('textbox')).toHaveValue(readDataset('english.txt'))
  })
})

describe('TokenizationLabPage — errors', () => {
  it.each([
    ['en-US', 'TEXT_REQUIRED', 'Enter text before running the experiment.'],
    ['pt-BR', 'TEXT_REQUIRED', 'Insira um texto antes de executar o experimento.'],
    ['en-US', 'INVALID_UNICODE', 'The text contains an invalid character sequence.'],
    ['pt-BR', 'INVALID_UNICODE', 'O texto contém uma sequência de caracteres inválida.'],
  ] as const)('shows %s %s next to the text box and in the results', async (language, code, message) => {
    stubBrowserLanguages(language)
    mockFetch(problem([{ code, field: 'text' }]))
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)

    await user.click(runButton())

    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent(message)
    expect(alert.querySelector(`[data-error-code="${code}"]`)).not.toBeNull()
    expect(screen.getByRole('textbox')).toHaveAttribute('aria-invalid', 'true')
    expect(screen.getByRole('textbox')).toHaveAccessibleDescription(new RegExp(message.replace(/[.]/g, '\\.')))
  })

  it.each([
    ['en-US', problem([{ code: 'TOKENIZATION_FAILED' }], 500), 'Tokenization could not be completed.'],
    ['pt-BR', problem([{ code: 'TOKENIZATION_FAILED' }], 500), 'Não foi possível concluir a tokenização.'],
    ['en-US', problem([{ code: 'INVALID_REQUEST' }]), 'Invalid request.'],
    ['pt-BR', new TypeError('Failed to fetch'), 'Não foi possível acessar a API local. Tente novamente.'],
    ['en-US', jsonResponse({}, 502), 'Could not reach the local API. Try again.'],
    ['en-US', problem([{ code: 'SOMETHING_NEW' } as unknown as ApiError], 418), 'Unexpected response from the API (HTTP status 418).'],
  ] as const)('localizes failures (%s)', async (language, response, message) => {
    stubBrowserLanguages(language)
    mockFetch(response)
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)

    await user.click(runButton())

    expect(await screen.findByRole('alert')).toHaveTextContent(message)
  })

  it('never shows raw server text and keeps the previous result after a failed run', async () => {
    stubBrowserLanguages('en-US')
    mockFetch(jsonResponse(portugueseResponse), jsonResponse({ detail: 'System.Exception: secret stack trace' }, 500))
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)

    await user.click(runButton())
    await waitFor(() => expect(tokenBoxes()).toHaveLength(14))
    await user.click(runButton())

    const alert = await screen.findByRole('alert')
    expect(alert).not.toHaveTextContent('secret')
    expect(alert).toHaveTextContent('The results below are from your last successful run.')
    expect(tokenBoxes()).toHaveLength(14)
  })

  it('rejects a text above the maximum before any request, with the same message as the API', async () => {
    stubBrowserLanguages('en-US')
    const fetchMock = mockFetch()
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)
    const textarea = screen.getByRole('textbox')
    await user.clear(textarea)
    await user.click(textarea)
    await user.paste('a'.repeat(5001))

    await user.click(runButton())

    expect(await screen.findByRole('alert')).toHaveTextContent('This lab accepts at most 5,000 characters (received 5,001).')
    expect(screen.getByRole('textbox')).toHaveValue('a'.repeat(5001)) // Never cut.
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('rejects a lone surrogate before any request, with the validator message', async () => {
    stubBrowserLanguages('pt-BR')
    const fetchMock = mockFetch()
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)
    const textarea = screen.getByRole('textbox')
    await user.clear(textarea)
    await user.click(textarea)
    await user.paste('a\uD800b')

    await user.click(runButton())

    expect(await screen.findByRole('alert')).toHaveTextContent('O texto contém uma sequência de caracteres inválida.')
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it.each([
    ['a token count that differs from the tokens', { ...portugueseResponse, metrics: { textLength: 78, tokenCount: 15 } }],
    ['indexes that do not run 0, 1, 2, …', { ...portugueseResponse, tokens: portugueseResponse.tokens.map((token) => ({ ...token, index: 0 })) }],
  ])('shows UNKNOWN_ERROR for %s', async (_case, body) => {
    stubBrowserLanguages('en-US')
    mockFetch(jsonResponse(body))
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)

    await user.click(runButton())

    expect(await screen.findByRole('alert')).toHaveTextContent('Unexpected response from the API (HTTP status 200).')
  })

  it('removes an error about the text when the text is edited, and the next run works', async () => {
    stubBrowserLanguages('en-US')
    const fetchMock = mockFetch(jsonResponse(portugueseResponse))
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)
    const textarea = screen.getByRole('textbox')
    await user.clear(textarea)
    await user.click(textarea)
    await user.paste('a'.repeat(5001))
    await user.click(runButton())
    await screen.findByRole('alert')
    expect(textarea).toHaveAttribute('aria-invalid', 'true')
    expect(textarea).toHaveAccessibleDescription(/received 5,001/)

    await user.clear(textarea)
    await user.type(textarea, 'ok')

    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    expect(screen.queryByText(/received 5,001/)).not.toBeInTheDocument()
    expect(textarea).toHaveAttribute('aria-invalid', 'false')
    expect(textarea).not.toHaveAccessibleDescription(/received/)
    expect(fetchMock).not.toHaveBeenCalled()

    await user.click(runButton())
    await waitFor(() => expect(tokenBoxes()).toHaveLength(14))
    expect(JSON.parse(String(fetchMock.mock.calls[0]![1]!.body))).toEqual({ text: 'ok' })
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('removes an error about the text when a sample is loaded, without a request', async () => {
    stubBrowserLanguages('pt-BR')
    const fetchMock = mockFetch()
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)
    const textarea = screen.getByRole('textbox')
    await user.clear(textarea)
    await user.click(textarea)
    await user.paste('a'.repeat(5001))
    await user.click(runButton())
    await screen.findByRole('alert')
    expect(textarea).toHaveAccessibleDescription(/recebido: 5.001/)

    await user.click(screen.getByRole('button', { name: 'Inglês' }))

    expect(textarea).toHaveValue(readDataset('english.txt'))
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    expect(textarea).toHaveAttribute('aria-invalid', 'false')
    expect(textarea).not.toHaveAccessibleDescription(/recebido/)
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('shows the error about the text again when the same text is restored', async () => {
    stubBrowserLanguages('en-US')
    mockFetch()
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)
    const textarea = screen.getByRole('textbox')
    await user.clear(textarea)
    await user.click(textarea)
    await user.paste('a'.repeat(5001))
    await user.click(runButton())
    await screen.findByRole('alert')

    await user.type(textarea, 'b')
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    await user.type(textarea, '{Backspace}')

    expect(textarea).toHaveValue('a'.repeat(5001))
    expect(screen.getByRole('alert')).toHaveTextContent('received 5,001')
    expect(textarea).toHaveAttribute('aria-invalid', 'true')
  })

  it('does not show an error about the submitted text when the text was edited before the answer', async () => {
    stubBrowserLanguages('en-US')
    let resolveRun: (response: Response) => void = () => {}
    const fetchMock = vi
      .fn<typeof fetch>()
      .mockImplementationOnce(() => new Promise<Response>((resolvePromise) => (resolveRun = resolvePromise)))
    vi.stubGlobal('fetch', fetchMock)
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)
    const textarea = screen.getByRole('textbox')
    await user.clear(textarea)
    await user.click(runButton())
    expect(screen.getByRole('status')).toHaveTextContent('Loading…')
    await user.type(textarea, 'new text')

    await act(async () => resolveRun(problem([{ code: 'TEXT_REQUIRED', field: 'text' }])))

    // The run has ended (the answer was processed), so the missing error is not just a late one.
    await waitFor(() => expect(screen.queryByText('Loading…')).not.toBeInTheDocument())
    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    expect(textarea).toHaveAttribute('aria-invalid', 'false')
    expect(textarea).not.toHaveAccessibleDescription(/Enter text/)
  })

  it('keeps an error that is not about the text after the text is edited', async () => {
    stubBrowserLanguages('en-US')
    mockFetch(new TypeError('Failed to fetch'))
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)
    await user.click(runButton())
    await screen.findByRole('alert')

    await user.type(screen.getByRole('textbox'), '!')

    expect(screen.getByRole('alert')).toHaveTextContent('Could not reach the local API. Try again.')
    expect(screen.getByRole('textbox')).toHaveAttribute('aria-invalid', 'false')
  })

  it('removes the previous errors as soon as a new run starts', async () => {
    stubBrowserLanguages('en-US')
    let resolveSecond: (response: Response) => void = () => {}
    const fetchMock = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(problem([{ code: 'TEXT_REQUIRED', field: 'text' }]))
      .mockImplementationOnce(() => new Promise<Response>((resolvePromise) => (resolveSecond = resolvePromise)))
    vi.stubGlobal('fetch', fetchMock)
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)

    await user.click(runButton())
    await screen.findByRole('alert')
    await user.click(runButton())

    expect(screen.getByRole('status')).toHaveTextContent('Loading…')
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    expect(screen.getByRole('textbox')).toHaveAttribute('aria-invalid', 'false')
    await act(async () => resolveSecond(jsonResponse(portugueseResponse)))
    await waitFor(() => expect(tokenBoxes()).toHaveLength(14))
  })

  it('shows an unexpected answer as UNKNOWN_ERROR instead of breaking the page', async () => {
    stubBrowserLanguages('en-US')
    mockFetch(jsonResponse({ ...portugueseResponse, tokens: [{ index: 0, id: '46', value: 'O' }] }))
    const user = userEvent.setup()
    renderWithProviders(<TokenizationLabPage />)

    await user.click(runButton())

    expect(await screen.findByRole('alert')).toHaveTextContent('Unexpected response from the API (HTTP status 200).')
    expect(tokenBoxes()).toHaveLength(0)
  })

  it('aborts the request when the learner leaves the page', async () => {
    stubBrowserLanguages('en-US')
    let signal: AbortSignal | undefined
    vi.stubGlobal(
      'fetch',
      vi.fn<typeof fetch>((_input, init) => {
        signal = init?.signal ?? undefined
        return new Promise<Response>(() => {})
      }),
    )
    const user = userEvent.setup()
    const { unmount } = renderWithProviders(<TokenizationLabPage />)

    await user.click(runButton())
    unmount()

    expect(signal?.aborted).toBe(true)
  })

  it('shows the maximum length as a hint without cutting a longer text', async () => {
    stubBrowserLanguages('pt-BR')
    renderWithProviders(<TokenizationLabPage />)

    expect(screen.getByText('Caracteres: 78 · Máximo deste lab: 5.000')).toBeInTheDocument()
    expect(screen.getByRole('textbox')).toHaveAccessibleDescription(/Caracteres: 78 · Máximo deste lab: 5\.000/)
    expect(screen.getByRole('textbox')).not.toHaveAttribute('maxLength')
  })
})
