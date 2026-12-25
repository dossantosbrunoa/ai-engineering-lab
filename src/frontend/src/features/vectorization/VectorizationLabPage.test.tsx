import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { act, fireEvent, screen, waitFor, within } from '@testing-library/react'
import userEvent, { type UserEvent } from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { App } from '@/app/App'
import { changeAppLanguage } from '@/i18n'
import enUSCommon from '@/i18n/locales/en-US/common.json'
import enUSVectorization from '@/i18n/locales/en-US/vectorization.json'
import ptBRCommon from '@/i18n/locales/pt-BR/common.json'
import ptBRVectorization from '@/i18n/locales/pt-BR/vectorization.json'
import { languageStorageKey } from '@/i18n/languages'
import { renderWithProviders, stubBrowserLanguages } from '@/test/render'
import { aboutExamples } from './aboutExamples'
import { samples } from './samples'
import { fixtures, type FixtureName } from './testFixtures'
import { limits, type ApiError, type VectorizationRequest, type VectorizationResponse } from './types'
import { VectorizationLabPage } from './VectorizationLabPage'

// Fetch is mocked in these tests only. The successful responses were recorded from the real API (testFixtures.ts).

type Language = 'en-US' | 'pt-BR'

const repositoryFile = (path: string) => readFileSync(resolve(process.cwd(), '../..', path), 'utf8')

const jsonResponse = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

const success = (name: FixtureName) => jsonResponse(fixtures[name].response)

const problem = (errors: ApiError[], status = 400) =>
  jsonResponse({ type: 'about:blank', title: 'Server title that is never shown', status, errors }, status)

function mockFetch(...responses: Array<Response | Error>) {
  const fetchMock = vi.fn<typeof fetch>()
  for (const response of responses) {
    if (response instanceof Error) fetchMock.mockRejectedValueOnce(response)
    else fetchMock.mockResolvedValueOnce(response)
  }
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

/** Requests that stay pending until the test answers them. Like the browser, an abort rejects the request. */
function mockPendingFetch() {
  const pending: Array<{ signal: AbortSignal; answer: (response: Response) => Promise<void> }> = []
  const fetchMock = vi.fn<typeof fetch>((_url, init) => {
    const signal = init!.signal!
    return new Promise<Response>((resolveResponse, reject) => {
      signal.addEventListener('abort', () => reject(new DOMException('Aborted', 'AbortError')))
      pending.push({
        signal,
        answer: async (response) => {
          await act(async () => {
            resolveResponse(response)
            await Promise.resolve()
          })
        },
      })
    })
  })
  vi.stubGlobal('fetch', fetchMock)
  return { fetchMock, pending }
}

const sentBody = (fetchMock: { mock: { calls: Array<Parameters<typeof fetch>> } }, call = 0) =>
  JSON.parse(String(fetchMock.mock.calls[call]?.[1]?.body)) as VectorizationRequest

const button = (name: string | RegExp) => screen.getByRole('button', { name })
const runButton = () => button(/^(Run|Executar|Running…|Executando…)$/)
const textareas = () => [...document.querySelectorAll('textarea')]
const texts = () => textareas().map((textarea) => textarea.value)
const region = () => {
  const elements = document.querySelectorAll<HTMLElement>('[data-table-region]')
  expect(elements).toHaveLength(1)
  return elements[0]!
}
const termButtons = () => [...region().querySelectorAll<HTMLButtonElement>('[data-term-button]')]
const term = (name: string) => {
  const found = termButtons().find((element) => element.textContent === name)
  expect(found).toBeDefined()
  return found!
}
/** The table as text: one line per term, for example "gato | 1 | 1 | 1". */
const tableRows = () =>
  [...region().querySelectorAll('tbody tr')].map((row) => [...row.children].map((cell) => cell.textContent).join(' | '))
/** The frame that shows where the result will appear, or null. */
const placeholder = () => document.querySelector<HTMLElement>('[data-result-placeholder]')
/** The visible details; Radix also renders a hidden copy for screen readers inside each one. */
const openDetails = () => [...document.querySelectorAll<HTMLElement>('[data-term-tooltip]')]
const detailLines = () => {
  expect(openDetails()).toHaveLength(1)
  const details = openDetails()[0]!.cloneNode(true) as HTMLElement
  details.querySelectorAll('[role="tooltip"]').forEach((copy) => copy.remove())
  return [...details.querySelectorAll('p, li')].map((line) => line.textContent)
}
const errorCodes = () => [...document.querySelectorAll<HTMLElement>('[data-error-code]')].map((item) => item.dataset.errorCode)

function renderPage(language: Language = 'en-US') {
  stubBrowserLanguages(language)
  return { user: userEvent.setup(), ...renderWithProviders(<VectorizationLabPage />) }
}

async function runAndWait(user: UserEvent) {
  await user.click(runButton())
  await waitFor(() => expect(screen.queryByText(/^(Loading…|Carregando…)$/)).not.toBeInTheDocument())
}

async function selectStrategy(user: UserEvent, name: string, size?: string) {
  await user.click(screen.getByRole('radio', { name }))
  if (size !== undefined) await user.click(screen.getByRole('radio', { name: size }))
}

async function replaceText(user: UserEvent, index: number, text: string) {
  await user.clear(textareas()[index]!)
  if (text !== '') {
    await user.click(textareas()[index]!)
    await user.paste(text)
  }
}

// jsdom has no layout, so it does not have scrollIntoView. A browser checks what becomes visible.
const scrollIntoView = vi.fn<Element['scrollIntoView']>()

beforeEach(() => {
  scrollIntoView.mockClear()
  Element.prototype.scrollIntoView = scrollIntoView
})

afterEach(() => {
  vi.unstubAllGlobals()
})

/** A formula as one line of text. A fraction becomes "(top)/(bottom)". */
function formulaText(node: Element): string {
  if (node.localName === 'mfrac') {
    expect(node.children).toHaveLength(2)
    return [...node.children].map((part) => `(${formulaText(part)})`).join('/')
  }
  return node.children.length > 0 ? [...node.children].map(formulaText).join('') : node.textContent!
}

describe('VectorizationLabPage — education', () => {
  const spec = () => repositoryFile('docs/labs/LAB-002-text-vectorization.md').replace(/\r\n/g, '\n')

  /** The About lines of one language in the spec, without the internal part labels. */
  function specAboutLines(language: Language) {
    const text = spec()
    const start = text.indexOf(`### ${language}\n`, text.indexOf('## About this lab'))
    const end = text.indexOf(language === 'en-US' ? '### pt-BR\n' : '\n## Scope', start)
    expect(start).toBeGreaterThan(-1)
    expect(end).toBeGreaterThan(start)
    return text
      .slice(start, end)
      .split('\n')
      .slice(1)
      .filter((line) => line.trim() !== '' && !/^\*\*Part \d — .*\(internal label, not rendered\)\*\*$/.test(line))
  }

  it('keeps the spec UI copy table equal to the shipped strings in both languages, in both directions', () => {
    const resources = {
      'en-US': { vectorization: enUSVectorization, common: enUSCommon },
      'pt-BR': { vectorization: ptBRVectorization, common: ptBRCommon },
    }
    const lookup = (language: Language, key: string) => {
      const [namespace, path] = key.startsWith('common:') ? (['common', key.slice(7)] as const) : (['vectorization', key] as const)
      return path.split('.').reduce<unknown>((node, part) => (node as Record<string, unknown> | undefined)?.[part], resources[language][namespace])
    }
    const text = spec()
    const table = text.slice(text.indexOf('### Required additional UI copy'), text.indexOf('\n## API and architecture'))
    const rows = [...table.matchAll(/^\| `([^`]+)`[^|]*\| (.*) \| (.*) \|$/gm)]
    expect(rows).toHaveLength(78)
    // Every table line except the header and the separator is a row the pattern read: none is skipped.
    expect(rows).toHaveLength(table.split('\n').filter((line) => line.startsWith('|')).length - 2)
    for (const [, key, en, pt] of rows) {
      expect({ key, value: lookup('en-US', key!) }).toEqual({ key, value: en })
      expect({ key, value: lookup('pt-BR', key!) }).toEqual({ key, value: pt })
    }

    const leaves = (node: unknown, prefix = ''): string[] =>
      typeof node === 'string'
        ? [prefix]
        : Object.entries(node as Record<string, unknown>).flatMap(([key, value]) => leaves(value, prefix ? `${prefix}.${key}` : key))
    const tableKeys = new Set(rows.map(([, key]) => key))
    expect(leaves(enUSVectorization).filter((key) => key !== 'subtitle' && !key.startsWith('about.') && !tableKeys.has(key))).toEqual([])
  })

  it.each([
    ['en-US', 'About this lab', ['Experiment', 'Under the hood'], 'LAB-002 — Text Vectorization'],
    ['pt-BR', 'Sobre este lab', ['Experimento', 'Por dentro do código'], 'LAB-002 — Text Vectorization'],
  ] as const)('shows the title, subtitle and three-part About text of the spec in %s', (language, aboutName, headings, title) => {
    renderPage(language)

    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent(title)
    // Exactly two cards.
    expect(screen.getAllByRole('heading', { level: 2 }).map((heading) => heading.textContent)).toEqual(headings)
    const subtitle = screen.getByTestId('lab-subtitle')
    expect(spec()).toContain(`\n- ${language}: ${subtitle.textContent}\n`)

    const about = screen.getByRole('region', { name: aboutName })
    expect(about).toBe(screen.getByTestId('lab-about-text'))
    expect(within(about).queryAllByRole('heading')).toHaveLength(0)
    // Direct paragraphs and list items; each item has a description, a figure, advantages and disadvantages.
    // TF-IDF also has two formulas, with an explanation between them, before its figure and outside the card.
    const shape = ['introduction', 'usage', 'conclusion'].map((part) => [
      about.querySelectorAll(`[data-about-part="${part}"] > p`).length,
      about.querySelectorAll(`[data-about-part="${part}"] > ul > li`).length,
    ])
    expect(shape).toEqual([[4, 3], [1, 0], [4, 0]])
    for (const item of about.querySelectorAll('li[data-strategy]')) {
      const isTfidf = item.getAttribute('data-strategy') === 'tfidf'
      expect([...item.children].map((child) => child.tagName)).toEqual([
        'P', ...(isTfidf ? ['DIV', 'P', 'DIV'] : []), 'FIGURE', 'P', 'P',
      ])
      expect(item.querySelector('figure')?.lastElementChild?.tagName).toBe('FIGCAPTION')
    }

    // Word for word, in the same order, with the same bold names and code.
    const lines = specAboutLines(language)
    const textElements = [...about.querySelectorAll('p, figcaption, [data-about-formula]')].filter(
      (element) => element.tagName === 'FIGCAPTION' || element.closest('figure') === null,
    )
    const shownText = (element: Element) =>
      element.hasAttribute('data-about-formula') ? `[Formula] ${formulaText(element.querySelector('math')!)}` : element.textContent
    const specText = (line: string) =>
      line.includes('- [Formula] ')
        ? `[Formula] ${line.split('- [Formula] ')[1]!.replaceAll(' ', '')}`
        : line.replace(/^ *- (\[(Figure|Text)\] )?/, '').replace(/\*\*|`/g, '')
    expect(textElements.map(shownText)).toEqual(lines.map(specText))
    const formulas = [...about.querySelectorAll('[data-about-formula]')]
    expect(formulas).toHaveLength(2)
    for (const formula of formulas) {
      expect(formula).toHaveClass('text-center')
      expect(formula.querySelector('math')!.namespaceURI).toBe('http://www.w3.org/1998/Math/MathML')
    }
    expect([...about.querySelectorAll('strong, code')].map((element) => `${element.tagName.toLowerCase()}:${element.textContent}`)).toEqual(
      lines.flatMap((line) => [...line.matchAll(/\*\*(.+?)\*\*|`([^`]+)`/g)].map((m) => (m[1] ? `strong:${m[1]}` : `code:${m[2]}`))),
    )

    // The bold names are the names of the controls, and the text comes before every control.
    expect([...about.querySelectorAll('strong')].map((name) => name.textContent)).toEqual(
      screen.getAllByRole('radio').map((radio) => document.querySelector(`label[for="${radio.id}"]`)?.textContent),
    )
    expect(about.compareDocumentPosition(textareas()[0]!) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    expect(document.querySelector('details')).toBeNull()
  })

  it('lists only existing backend files and symbols under the hood', () => {
    renderPage()

    const items = within(screen.getByRole('region', { name: 'Under the hood' })).getAllByRole('listitem')
    const folder = 'src/backend/AiEngineeringLab.'
    const listed = items.map((item) => [...item.querySelectorAll('code')].map((code) => code.textContent))
    expect(listed.map(([path]) => path)).toEqual(
      [
        'Domain/Vectorization/TextVectorizer.cs',
        'Application/UseCases/Vectorization/VectorizationUseCase.cs',
        'Application/UseCases/Vectorization/VectorizationValidator.cs',
        'Api/Features/Vectorization/VectorizationEndpoints.cs',
      ].map((file) => folder + file),
    )
    for (const [path, symbols] of listed) {
      const source = repositoryFile(path!)
      for (const symbol of symbols!.split(', ')) {
        expect(source).toMatch(new RegExp(`(public|private|internal) [^=;\\n]*\\b${symbol.split('.').at(-1)}(<[^>]+>)?\\(`))
      }
    }
  })

  it('uses the body text size inside both cards, and shows no JSON or similarity', async () => {
    mockFetch(success('enBagOfWords'), success('enTfidf'))
    const { user } = renderPage()
    await runAndWait(user)
    await selectStrategy(user, 'TF-IDF')
    await runAndWait(user)
    await user.click(term('the'))

    const areas = [screen.getByRole('region', { name: 'Experiment' }), screen.getByRole('region', { name: 'Under the hood' }), ...openDetails()]
    for (const area of areas) {
      for (const element of [area, ...area.querySelectorAll('*')]) {
        // Buttons have text-sm by default; text-base comes later in the merged class list and replaces it.
        expect(element.getAttribute('class') ?? '').not.toMatch(/(^|\s)text-(xs|sm|lg)(\s|$)/)
      }
      expect(area).not.toHaveTextContent(/similarity|cosine|"vectors"/i)
    }
  })

  it('opens from its route, home card and menu entry', async () => {
    mockFetch(jsonResponse({ status: 'ok' }), jsonResponse({ status: 'ok' }))
    stubBrowserLanguages('pt-BR')
    const user = userEvent.setup()
    const { unmount } = renderWithProviders(<App />, { route: '/labs/vectorization' })
    expect(screen.getByRole('heading', { level: 1, name: 'LAB-002 — Text Vectorization' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Text Vectorization' })).toHaveAttribute('aria-current', 'page')
    unmount()

    renderWithProviders(<App />)
    await user.click(within(screen.getByRole('main')).getByRole('link', { name: 'LAB-002 — Text Vectorization' }))
    expect(screen.getByRole('region', { name: 'Sobre este lab' })).toBeInTheDocument()
  })
})

describe('VectorizationLabPage — example figures', () => {
  // Written by hand instead of read from aboutExamples.json, which the page displays.
  // VectorizationAboutExamplesTests checks that file against the real algorithm.
  const expected = {
    'en-US': {
      texts: ['cat chases dog', 'dog chases cat', 'cat sees cat'],
      words: [['cat', 'chases', 'dog'], ['dog', 'chases', 'cat'], ['cat', 'sees', 'cat']],
      pairs: [['cat chases', 'chases dog'], ['dog chases', 'chases cat'], ['cat sees', 'sees cat']],
      bagOfWords: ['cat | 1 | 1 | 2', 'chases | 1 | 1 | 0', 'dog | 1 | 1 | 0', 'sees | 0 | 0 | 1'],
      ngrams: [
        'cat chases | 1 | 0 | 0', 'cat sees | 0 | 0 | 1', 'chases cat | 0 | 1 | 0',
        'chases dog | 1 | 0 | 0', 'dog chases | 0 | 1 | 0', 'sees cat | 0 | 0 | 1',
      ],
      // For TF-IDF, the first number is the IDF.
      tfidf: [
        'cat | 1.000 | 1.000 | 1.000 | 2.000', 'chases | 1.288 | 1.288 | 1.288 | 0',
        'dog | 1.288 | 1.288 | 1.288 | 0', 'sees | 1.693 | 0 | 0 | 1.693',
      ],
      examples: [
        [
          '“cat” in C',
          ['TF = 2', 'count in the document'], ['DF = 3', 'documents that contain the word'], ['total = 3', 'documents in the corpus'],
          'IDF=ln((1+3)/(1+3))+1=1.000', 'weight=2×1.000=2.000',
        ],
        [
          '“sees” in C',
          ['TF = 1', 'count in the document'], ['DF = 1', 'documents that contain the word'], ['total = 3', 'documents in the corpus'],
          'IDF=ln((1+3)/(1+1))+1≈1.693', 'weight=1×1.693=1.693',
        ],
      ],
      copy: enUSVectorization,
    },
    'pt-BR': {
      texts: ['gato persegue cachorro', 'cachorro persegue gato', 'gato vê gato'],
      words: [['gato', 'persegue', 'cachorro'], ['cachorro', 'persegue', 'gato'], ['gato', 'vê', 'gato']],
      pairs: [['gato persegue', 'persegue cachorro'], ['cachorro persegue', 'persegue gato'], ['gato vê', 'vê gato']],
      bagOfWords: ['cachorro | 1 | 1 | 0', 'gato | 1 | 1 | 2', 'persegue | 1 | 1 | 0', 'vê | 0 | 0 | 1'],
      ngrams: [
        'cachorro persegue | 0 | 1 | 0', 'gato persegue | 1 | 0 | 0', 'gato vê | 0 | 0 | 1',
        'persegue cachorro | 1 | 0 | 0', 'persegue gato | 0 | 1 | 0', 'vê gato | 0 | 0 | 1',
      ],
      tfidf: [
        'cachorro | 1,288 | 1,288 | 1,288 | 0', 'gato | 1,000 | 1,000 | 1,000 | 2,000',
        'persegue | 1,288 | 1,288 | 1,288 | 0', 'vê | 1,693 | 0 | 0 | 1,693',
      ],
      examples: [
        [
          '“gato” em C',
          ['TF = 2', 'contagem no documento'], ['DF = 3', 'documentos que contêm a palavra'], ['total = 3', 'documentos do corpus'],
          'IDF=ln((1+3)/(1+3))+1=1,000', 'peso=2×1,000=2,000',
        ],
        [
          '“vê” em C',
          ['TF = 1', 'contagem no documento'], ['DF = 1', 'documentos que contêm a palavra'], ['total = 3', 'documentos do corpus'],
          'IDF=ln((1+3)/(1+1))+1≈1,693', 'peso=1×1,693=1,693',
        ],
      ],
      copy: ptBRVectorization,
    },
  } as const

  const strategyNames = { bagOfWords: 'Bag of Words', ngrams: 'N-grams', tfidf: 'TF-IDF' } as const
  const bodyRows = (table: HTMLElement) =>
    [...table.querySelectorAll('tbody tr')].map((row) => [...row.children].map((cell) => cell.textContent).join(' | '))

  function expectFigures(language: Language) {
    const { copy, ...values } = expected[language]
    const { figure: labels } = copy
    expect(document.querySelectorAll('figure')).toHaveLength(3)

    for (const strategy of ['bagOfWords', 'ngrams', 'tfidf'] as const) {
      const name = strategyNames[strategy]
      // The label names the figure and says that its values are fixed.
      const figure = screen.getByRole('figure', { name: labels.label.replace('{{strategy}}', name) })
      expect(figure).toHaveAttribute('data-figure', strategy)
      expect(figure.closest('li')).toHaveAttribute('data-strategy', strategy)
      expect(figure.querySelector('figcaption')).toHaveTextContent(copy.about.strategies[strategy].caption)

      // Only the label, the two titles and the caption surround the documents and the table. TF-IDF also has
      // the title and the names of its calculation examples.
      const isTfidf = strategy === 'tfidf'
      expect([...figure.querySelectorAll('p')].map((text) => text.textContent)).toEqual([
        labels.label.replace('{{strategy}}', name), labels.documents, labels.vectors,
        ...(isTfidf ? [labels.formula.title, ...values.examples.map(([exampleName]) => exampleName)] : []),
      ])
      const examples = [...figure.querySelectorAll('[data-figure-examples] > li')]
      expect(
        examples.map((item) => [
          item.querySelector('p')?.textContent,
          ...[...item.querySelectorAll('dl > div')].map((row) => [...row.children].map((cell) => cell.textContent)),
          ...[...item.querySelectorAll('math')].map(formulaText),
        ]),
      ).toEqual(isTfidf ? values.examples : [])
      if (isTfidf) {
        // Each value is a term (dt) with its meaning (dd) on one line, and comes from the recorded response.
        const { vocabulary, termCounts, documentFrequencies, metrics } = aboutExamples[language].tfidf.response
        const recorded = vocabulary.flatMap((_term, position) => {
          const count = termCounts![2]![position]!
          return count === 0 ? [] : [[count, documentFrequencies![position]!, metrics.documentCount]]
        })
        expect(examples.map((item) => [...item.querySelectorAll('dt')].map((cell) => Number(cell.textContent!.split('=')[1])))).toEqual(recorded)
        expect(within(figure).getByRole('list', { name: labels.formula.title }).children).toHaveLength(examples.length)
        for (const row of figure.querySelectorAll('dl > div')) {
          expect([...row.children].map((cell) => cell.localName)).toEqual(['dt', 'dd'])
        }
      }
      // Two formulas in each example, and no general formula: its symbols are only in the text outside the card.
      expect(figure.querySelectorAll('math')).toHaveLength(isTfidf ? 4 : 0)
      for (const math of figure.querySelectorAll('math')) expect(formulaText(math)).not.toMatch(/DF\)|TF|total|×IDF/)
      for (const element of figure.querySelectorAll('math, math *')) {
        expect(element.namespaceURI).toBe('http://www.w3.org/1998/Math/MathML') // Not unknown HTML elements.
      }
      // Not toHaveAttribute, which accepts only HTML and SVG elements.
      for (const math of figure.querySelectorAll('math')) expect(math.getAttribute('displaystyle')).toBe('true')
      expect(figure.querySelector('ol')).toBeNull()

      // Each document appears once, already split into its terms, in order. Its full text is not shown.
      const list = within(figure).getByRole('list', { name: labels.documents })
      const documents = [...list.children]
      expect(documents.map((item) => [...item.querySelectorAll('li')].map((term) => term.textContent))).toEqual(
        strategy === 'ngrams' ? values.pairs : values.words,
      )
      for (const text of values.texts) expect(figure).not.toHaveTextContent(text)

      // Then the table: one row per term and one column per document. IDF comes before the vectors, only for TF-IDF.
      const vectors = within(figure).getByRole('table', { name: labels.vectorsTable.replace('{{strategy}}', name) })
      expect(within(figure).getAllByRole('table')).toEqual([vectors])
      expect(list.compareDocumentPosition(vectors) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
      if (isTfidf) expect(vectors.compareDocumentPosition(examples[0]!) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
      expect(bodyRows(vectors)).toEqual(values[strategy])
      expect(vectors.querySelectorAll('tbody th[scope="row"]')).toHaveLength(values[strategy].length)

      // Only the letters are visible, but screen readers get the full name of each document.
      const documentNames = ['A', 'B', 'C'].map((letter) => labels.document.replace('{{letter}}', letter))
      expect(within(vectors).getAllByRole('columnheader').map((header) => header.textContent)).toEqual([
        labels.headers.term,
        ...(strategy === 'tfidf' ? [labels.headers.idf] : []),
        ...documentNames.map((documentName, i) => 'ABC'[i]! + documentName),
      ])
      for (const documentName of documentNames) {
        expect(within(vectors).getByRole('columnheader', { name: documentName })).toHaveAttribute('scope', 'col')
      }
      for (const element of [...documents, ...vectors.querySelectorAll('thead th')]) {
        const letter = element.querySelector('[aria-hidden="true"]')
        if (letter) expect(letter.nextElementSibling).toHaveTextContent(labels.document.replace('{{letter}}', letter.textContent!))
      }
      expect(documents.map((item) => item.querySelector('[aria-hidden="true"]')?.textContent)).toEqual(['A', 'B', 'C'])

      // Every vector cell has a side border and no IDF cell does, so IDF does not look like part of a vector.
      const hasSideBorder = (cell: Element) => cell.classList.contains('border-x-2')
      const idfCells = [...vectors.querySelectorAll('[data-figure-idf]')]
      expect(idfCells).toHaveLength(strategy === 'tfidf' ? 4 : 0)
      expect(idfCells.some(hasSideBorder)).toBe(false)
      const valueCells = [...vectors.querySelectorAll('[data-figure-value]')]
      expect(valueCells).toHaveLength(values[strategy].length * 3)
      expect(valueCells.every(hasSideBorder)).toBe(true)

      // Fixed widths: the same for every strategy in a wide figure, and one for counts and one for weights in a
      // narrow figure. jsdom has no layout, so this checks the classes; the real sizes are checked in a browser.
      const widthClasses = (cell: Element) => [...cell.firstElementChild!.classList].filter((name) => /(^|:)(min-|max-)?w-/.test(name))
      const vectorHeaders = [...vectors.querySelectorAll('thead th')].slice(-3)
      for (const cell of [...vectorHeaders, ...valueCells]) {
        expect(widthClasses(cell)).toEqual(['@lg:w-16', isTfidf ? 'w-11.5' : 'w-9'])
      }
      expect(vectors).not.toHaveClass('w-full') // The table does not stretch.

      // One box with two equal halves. jsdom has no layout, so this checks the classes; a browser checks the sizes.
      // TF-IDF has another row of halves for its examples. The label and the caption are outside the box.
      const box = figure.querySelector('[data-figure-box]')!
      expect(box).toHaveClass('border')
      expect([...figure.children].map((child) => child.tagName)).toEqual(['P', 'DIV', 'FIGCAPTION'])
      const rows = [...box.querySelectorAll('[data-figure-halves]')]
      expect(rows).toHaveLength(isTfidf ? 2 : 1)
      for (const row of rows) {
        expect([...row.classList].filter((name) => /grid/.test(name))).toEqual(['grid', '@min-[52rem]:grid-cols-2'])
        expect(row.children).toHaveLength(2)
        for (const half of row.children) {
          expect(half).toHaveClass('flex', 'justify-center', 'not-first:border-t', '@min-[52rem]:not-first:border-l')
        }
      }
      expect(rows[0]!.children[0]).toContainElement(list)
      expect(rows[0]!.children[1]).toContainElement(vectors)

      // The titles, the terms of each document and the Term column are centered; the letters stay in a column.
      for (const text of [labels.documents, labels.vectors]) expect(within(box as HTMLElement).getByText(text)).toHaveClass('text-center')
      for (const header of vectors.querySelectorAll('th:first-child')) expect(header).toHaveClass('text-center')
      // The documents are in the middle of the space below their title, which stays at the top.
      expect(list).toHaveClass('grow', 'flex-col', 'justify-center')
      expect(list.parentElement).toHaveClass('flex', 'flex-col')
      expect(list.parentElement!.parentElement).toBe(rows[0]!.children[0])
      expect([...rows[0]!.children[0]!.classList].filter((name) => name.startsWith('items-'))).toEqual([])
      for (const item of documents) {
        expect(item).toHaveClass('flex')
        expect([...item.classList].filter((name) => /justify|text-center/.test(name))).toEqual([])
        expect(item.firstElementChild).toHaveClass('w-3', 'shrink-0')
        expect(item.querySelector('ul')).toHaveClass('grow', 'justify-center')
      }

      // Real content, not an image with an alternative text, and nothing to focus before the controls.
      expect(figure.querySelector('img, svg, [role="img"], a, button, input, [tabindex]')).toBeNull()
      expect(figure.querySelector('strong, h1, h2, h3, h4')).toBeNull()
    }
  }

  it.each(['en-US', 'pt-BR'] as const)('shows the terms, values and structure of every figure (%s)', (language) => {
    const fetchMock = mockFetch()
    renderPage(language)

    expectFigures(language)
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it.each(['en-US', 'pt-BR'] as const)('shows formulas that give the recorded IDF and weight of every word (%s)', (language) => {
    renderPage(language)

    // Uses the formulas in the page's text, not a copy of them, with the unrounded values that the backend test checks.
    const [idfText, weightText] = [...document.querySelectorAll('[data-about-formula] math')].map(formulaText)
    const rightSide = (formula: string) => formula.split('=')[1]!.replace('ln', 'Math.log').replace('×', '*')
    const calculateIdf = new Function('total', 'DF', `return ${rightSide(idfText!)}`) as (total: number, df: number) => number
    const calculateWeight = new Function('TF', 'IDF', `return ${rightSide(weightText!)}`) as (tf: number, idf: number) => number

    const { vocabulary, vectors, termCounts, documentFrequencies, inverseDocumentFrequencies, metrics } =
      aboutExamples[language].tfidf.response
    expect(vocabulary).toHaveLength(4)
    for (const position of vocabulary.keys()) {
      const idf = calculateIdf(metrics.documentCount, documentFrequencies![position]!)
      expect(idf).toBeCloseTo(inverseDocumentFrequencies![position]!, 10)
      for (const [document, vector] of vectors.entries()) {
        expect(calculateWeight(termCounts![document]![position]!, idf)).toBeCloseTo(vector[position]!, 10)
      }
    }
  })

  it('changes the figures with the language, but not the documents, settings or result of the experiment', async () => {
    const fetchMock = mockFetch(success('enTfidf'))
    const { user, i18n } = renderPage('en-US')
    await selectStrategy(user, 'TF-IDF')
    await runAndWait(user)
    await user.type(textareas()[0]!, ' edited')
    const documents = texts()

    await act(() => changeAppLanguage(i18n, 'pt-BR'))

    expectFigures('pt-BR')
    expect(texts()).toEqual(documents)
    expect(screen.getByRole('radio', { name: 'TF-IDF' })).toBeChecked()
    expect(tableRows()).toContain('sleeps | 0 | 0 | 1,693')
    expect(fetchMock).toHaveBeenCalledTimes(1)
  })

  it('keeps the figures fixed when the experiment changes', async () => {
    mockFetch(success('ptBagOfWords'))
    const { user } = renderPage('en-US')
    await user.click(button('Portuguese'))
    await runAndWait(user)

    expectFigures('en-US')
  })
})

describe('VectorizationLabPage — documents and settings', () => {
  it.each([
    ['portuguese', 'datasets/vectorization/portuguese.json'],
    ['english', 'datasets/vectorization/english.json'],
  ] as const)('bundles the exact %s sample file', (id, path) => {
    const sample = samples.find((candidate) => candidate.id === id)!
    expect(sample.path).toBe(path)
    expect(sample.file).toBe(repositoryFile(path))
    expect(sample.documents).toEqual(JSON.parse(repositoryFile(path)))
  })

  it.each([
    ['en-US', 'english', 'English', 'Portuguese', 'Sample file: datasets/vectorization/english.json'],
    ['pt-BR', 'portuguese', 'Português', 'Inglês', 'Arquivo do exemplo: datasets/vectorization/portuguese.json'],
  ] as const)('starts with the sample of the language (%s) and loads the other without a request', async (language, id, loaded, other, info) => {
    const fetchMock = mockFetch()
    const { user } = renderPage(language)

    expect(texts()).toEqual(samples.find((sample) => sample.id === id)!.documents)
    expect(button(loaded)).toHaveAttribute('aria-pressed', 'true')
    expect(button(other)).toHaveAttribute('aria-pressed', 'false')
    expect(screen.getByTestId('sample-info')).toHaveTextContent(info)

    // Any change means the sample is no longer loaded.
    await user.type(textareas()[0]!, '!')
    expect(button(loaded)).toHaveAttribute('aria-pressed', 'false')
    expect(screen.queryByTestId('sample-info')).not.toBeInTheDocument()

    await user.click(button(other))
    expect(texts()).toEqual(samples.find((sample) => sample.id !== id)!.documents)
    expect(button(other)).toHaveAttribute('aria-pressed', 'true')
    expect(button(other)).toHaveFocus()
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('shows the size only for N-grams, keeps it, and sends it only for N-grams', async () => {
    const fetchMock = mockFetch(success('enBagOfWords'), success('enPairs'), success('enTfidf'))
    const { user } = renderPage()
    expect(screen.getAllByRole('radio').map((radio) => (radio as HTMLInputElement).checked)).toEqual([true, false, false])
    expect(screen.queryByRole('group', { name: 'Size (words per sequence)' })).not.toBeInTheDocument()
    await runAndWait(user)

    await selectStrategy(user, 'N-grams')
    const size = screen.getByRole('group', { name: 'Size (words per sequence)' })
    expect(size).not.toHaveAccessibleDescription() // Its label says what the number means.
    expect(within(size).getByRole('radio', { name: '2' })).toBeChecked()
    await runAndWait(user)
    await user.click(within(size).getByRole('radio', { name: '3' }))

    await selectStrategy(user, 'TF-IDF')
    expect(screen.queryByText('Size (words per sequence)')).not.toBeInTheDocument()
    await runAndWait(user)
    await selectStrategy(user, 'N-grams')
    expect(screen.getByRole('radio', { name: '3' })).toBeChecked()

    const documents = samples[1].documents
    expect([0, 1, 2].map((call) => sentBody(fetchMock, call))).toEqual([
      { documents, strategy: 'bagOfWords', ngramSize: null },
      { documents, strategy: 'ngrams', ngramSize: 2 },
      { documents, strategy: 'tfidf', ngramSize: null },
    ])
  })

  it('adds up to six documents, moves the focus and announces each one', async () => {
    const fetchMock = mockFetch()
    const { user } = renderPage()
    const add = button('Add document')

    for (const number of [4, 5, 6]) {
      await user.click(add)
      expect(textareas()).toHaveLength(number)
      expect(screen.getByRole('textbox', { name: `Document ${number}` })).toHaveFocus()
      expect(screen.getByTestId('document-announcement')).toHaveTextContent(`Document ${number} added. Total: ${number}.`)
    }

    expect(add).toHaveAttribute('aria-disabled', 'true')
    expect(add).toBeEnabled() // Not `disabled`, so it keeps the focus.
    await user.click(add)
    expect(textareas()).toHaveLength(6)
    expect(add).toHaveFocus()
    expect(texts().slice(3)).toEqual(['', '', ''])
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('removes the first, middle and last document, keeps the other text boxes, and moves the focus', async () => {
    const { user } = renderPage()
    await user.click(button('Add document'))
    await user.paste('fourth')
    const [first, second, third, fourth] = textareas()

    await user.click(button('Remove document 2'))
    expect(textareas()).toEqual([first, third, fourth]) // The same elements, so nothing moved between text boxes.
    expect(third).toHaveFocus() // It took the removed position.
    expect(second).not.toBeInTheDocument()
    expect(screen.getByRole('textbox', { name: 'Document 2' })).toBe(third)
    expect(screen.getByTestId('document-announcement')).toHaveTextContent('Document 2 removed. Total: 3.')

    await user.click(button('Remove document 3'))
    expect(textareas()).toEqual([first, third])
    expect(third).toHaveFocus() // There is none after it, so the previous one.

    await user.click(button('Remove document 1'))
    expect(textareas()).toEqual([third])
    expect(third).toHaveFocus()

    const remove = button('Remove document 1')
    expect(remove).toHaveAttribute('aria-disabled', 'true')
    await user.click(remove)
    expect(textareas()).toEqual([third])
    expect(remove).toHaveFocus()
  })

  it('clears to one empty document, keeping the settings, the results and the focus', async () => {
    mockFetch(success('enPairs'))
    const { user } = renderPage()
    await selectStrategy(user, 'N-grams')
    await runAndWait(user)

    await user.click(button('Clear'))

    expect(texts()).toEqual([''])
    expect(button('Clear')).toHaveFocus()
    expect(screen.getByRole('radio', { name: 'N-grams' })).toBeChecked()
    expect(termButtons()).toHaveLength(6)
    expect(screen.getByTestId('stale-note')).toBeInTheDocument()
  })

  it('shows the length and limit of each document, and never cuts the text', async () => {
    const { user } = renderPage('pt-BR')
    const visibleLength = () => textareas()[2]!.closest('li')!.querySelector('p [aria-hidden="true"]')!.textContent
    expect(textareas()[2]).toHaveAccessibleDescription('12 de 60 caracteres')
    expect(visibleLength()).toBe('12/60')

    await replaceText(user, 2, 'x'.repeat(1_234))

    expect(texts()[2]).toHaveLength(1_234)
    expect(textareas()[2]).not.toHaveAttribute('maxlength')
    expect(textareas()[2]).toHaveAccessibleDescription('1.234 de 60 caracteres')
    expect(visibleLength()).toBe('1.234/60')
  })

  it.each([
    ['en-US', 'Documents', 'Add', 'Add document', /up to 60 characters|1 to 6/i],
    ['pt-BR', 'Documentos', 'Adicionar', 'Adicionar documento', /até 60 caracteres|de 1 a 6/i],
  ] as const)('shows no heading or help for the documents, but keeps the names for screen readers (%s)', (language, group, text, name, help) => {
    renderPage(language)
    const documents = screen.getByRole('group', { name: group })
    expect(documents).not.toHaveAccessibleDescription()
    expect(within(documents).queryByRole('heading')).not.toBeInTheDocument()
    expect(within(documents).queryByText(group)).not.toBeInTheDocument()
    expect(screen.getByRole('region', { name: /^(Experiment|Experimento)$/ })).not.toHaveTextContent(help)

    expect(button(name).textContent).toBe(text)
    // The visible text is the start of the full name, so voice control can use it.
    expect(name.startsWith(text)).toBe(true)
  })

  it('uses the same limits as the API', () => {
    const backendLimits = repositoryFile('src/backend/AiEngineeringLab.Application/UseCases/Vectorization/VectorizationValidator.cs')
    const backendLimit = (name: string) => Number(new RegExp(`const int ${name} = (\\d+);`).exec(backendLimits)?.[1])
    expect(limits.maxDocuments).toBe(backendLimit('MaxDocuments'))
    expect(limits.maxDocumentLength).toBe(backendLimit('MaxDocumentLength'))
  })
})

describe('VectorizationLabPage — experiment layout', () => {
  // jsdom has no layout, so these tests check the structure and the classes; a browser checks the sizes and positions.
  const grid = () => document.querySelector('[data-experiment-grid]')!
  const cells = () => [...grid().children].map((cell) => (cell as HTMLElement).dataset.experimentCell)
  const cell = (name: string) => grid().querySelector<HTMLElement>(`[data-experiment-cell="${name}"]`)!
  const wideClasses = (element: Element) => [...element.classList].filter((name) => name.startsWith('@min-[52rem]:'))

  it('puts the settings, documents, buttons, states and result in the grid, in this order', async () => {
    const { pending } = mockPendingFetch()
    const { user } = renderPage()
    await selectStrategy(user, 'N-grams')
    expect(cells()).toEqual(['settings', 'documents', 'actions', 'result'])
    expect(grid().parentElement).toHaveClass('@container')
    expect(grid()).toHaveClass('grid')
    expect(wideClasses(grid())).toEqual([
      '@min-[52rem]:grid-cols-[20rem_minmax(0,1fr)]', '@min-[52rem]:grid-rows-[auto_1fr_auto]',
    ])

    expect([...cell('settings').children]).toEqual([
      screen.getByRole('group', { name: 'Strategy' }),
      screen.getByRole('group', { name: 'Size (words per sequence)' }),
    ])
    expect(cell('documents')).toBe(screen.getByRole('group', { name: 'Documents' }))
    expect(within(cell('actions')).getAllByRole('button')).toEqual([button('Add document'), button('Clear'), runButton()])
    // The invisible announcement after the buttons must not add a margin below them.
    expect(cell('actions')).toHaveClass('flex', 'flex-col', 'gap-3')
    expect(cell('actions').className).not.toMatch(/space-y/)
    expect(cell('actions').lastElementChild).toHaveClass('sr-only')

    // The result is beside the settings, the documents and the buttons. Loading is below both columns, so it does
    // not move the frame. Only three rows are defined, so there is no empty row below the buttons.
    expect(wideClasses(cell('result'))).toEqual([
      '@min-[52rem]:col-start-2', '@min-[52rem]:row-span-3', '@min-[52rem]:row-start-1',
    ])
    await user.click(runButton())
    expect(cells()).toEqual(['settings', 'documents', 'actions', 'states', 'result'])
    expect(wideClasses(cell('states'))).toEqual(['@min-[52rem]:col-span-2', '@min-[52rem]:row-start-4'])
    expect(cell('states')).toContainElement(screen.getByText('Loading…'))
    await pending[0]!.answer(success('enPairs'))
    expect(cells()).toEqual(['settings', 'documents', 'actions', 'result'])
    expect(cell('result')).toContainElement(region())

    await user.click(runButton())
    await pending[1]!.answer(new Response('', { status: 503 }))
    expect(cell('states')).toContainElement(screen.getByRole('alert'))
    expect(cell('result')).toContainElement(region())
  })

  it('has one-line text boxes in a list with a fixed height, and a named “×” button for each document', () => {
    renderPage('pt-BR')
    const list = document.querySelector('[data-document-list]')!
    expect([...list.children]).toEqual(textareas().map((textarea) => textarea.closest('li')))
    // The list is the last element of its cell, so the cell ends where the list ends.
    expect(cell('documents').lastElementChild).toBe(list)
    const sizes = (element: Element) =>
      [...element.classList].filter((name) => /^(.+:)?(h-|min-h|max-h|size-|resize|overflow|field-sizing|grow)/.test(name))
    expect(sizes(list)).toEqual(['h-63.5', 'overflow-y-auto'])
    expect(list).toHaveClass('scroll-py-3') // Space around a document that is scrolled into view.

    for (const [index, textarea] of textareas().entries()) {
      expect(sizes(textarea)).toEqual(['h-9', 'resize-none', 'overflow-x-auto', 'overflow-y-hidden'])
      expect(textarea).toHaveClass('whitespace-pre', 'w-full')
      // The document's name, its length and its “×” button are on one line, above its text box.
      const [line, box] = textarea.closest('li')!.children
      expect([...line!.children].map((child) => child.tagName)).toEqual(['LABEL', 'P', 'BUTTON'])
      expect(box).toBe(textarea)
      const remove = line!.children[2]!
      expect(remove).toBe(button(`Remover documento ${index + 1}`))
      expect(remove.textContent).toBe('')
      expect(remove.querySelector('svg.lucide-x')).toHaveAttribute('aria-hidden', 'true')
    }
  })

  it('scrolls the whole document into view when its text box gets the focus, not only the text box', async () => {
    const { user } = renderPage()
    const expectShown = (index: number) => {
      expect(scrollIntoView.mock.contexts.at(-1)).toBe(textareas()[index]!.closest('li'))
      expect(scrollIntoView).toHaveBeenLastCalledWith({ block: 'nearest' })
    }
    await user.click(textareas()[1]!)
    expect(scrollIntoView).toHaveBeenCalledTimes(1)
    expectShown(1)
    await user.tab({ shift: true }) // The “×” of Document 2.
    expect(scrollIntoView).toHaveBeenCalledTimes(1)
    await user.tab({ shift: true })
    expectShown(0)
    await user.click(button('Add document'))
    expectShown(3)
    await user.click(button('Remove document 4'))
    expectShown(2)
  })

  it('shows where the result will appear until the first success, in the same place as the result', async () => {
    const { pending } = mockPendingFetch()
    const { user } = renderPage()
    const expectPlaceholder = () => {
      expect([...cell('result').children]).toEqual([placeholder()])
      expect(placeholder()).toHaveTextContent(enUSVectorization.results.empty)
      expect(placeholder()).toHaveClass('grow', 'border-dashed')
      expect(document.querySelector('[data-table-region]')).toBeNull()
    }
    expect(cell('result')).toHaveClass('flex', 'flex-col')
    expectPlaceholder()

    await user.click(runButton())
    expectPlaceholder() // While loading.
    await pending[0]!.answer(new Response('', { status: 503 }))
    expect(screen.getByRole('alert')).not.toHaveTextContent(enUSVectorization.results.keptPrevious)
    expectPlaceholder() // After an error, with no result to keep.

    await user.click(runButton())
    await pending[1]!.answer(success('enBagOfWords'))
    expect(placeholder()).toBeNull()
    // The result fills the cell, and the frame is its last element and fills the rest of its height.
    const result = document.querySelector('[data-result]')!
    expect([...cell('result').children]).toEqual([result])
    expect(result).toHaveClass('flex', 'grow', 'flex-col')
    expect(result.lastElementChild).toBe(region())
    expect(wideClasses(region())).toEqual([
      '@min-[52rem]:h-0', '@min-[52rem]:max-h-none', '@min-[52rem]:min-h-24', '@min-[52rem]:grow',
    ])
  })

  it.each([
    ['en-US', /submitted|summary|previous|comparison|difference|vocabulary size|extracted terms/i],
    ['pt-BR', /enviados|resumo|anterior|comparação|diferença|tamanho do vocabulário|termos extraídos/i],
  ] as const)('shows no submitted documents, summary, metrics, comparison or previous result (%s)', async (language, removed) => {
    mockFetch(success('enBagOfWords'), success('enPairs'))
    const { user } = renderPage(language)
    await user.click(button(/^(English|Inglês)$/))
    await runAndWait(user)
    await selectStrategy(user, 'N-grams')
    await runAndWait(user)
    await replaceText(user, 0, 'changed')

    expect(screen.getByTestId('stale-note')).toBeInTheDocument()
    expect(tableRows()).toHaveLength(6) // Only the last result.
    expect(document.querySelectorAll('[data-result]')).toHaveLength(1)
    expect(grid().parentElement!.children).toHaveLength(1)
    expect(screen.getByRole('region', { name: /^(Experiment|Experimento)$/ })).not.toHaveTextContent(removed)
    expect(document.querySelectorAll('[data-experiment-grid] pre, [data-metric]')).toHaveLength(0)
  })
})

describe('VectorizationLabPage — results', () => {
  it('shows every count and the instructions, which describe the table', async () => {
    mockFetch(success('ptBagOfWords'))
    const { user } = renderPage('pt-BR')
    await runAndWait(user)

    expect(screen.getByRole('heading', { level: 3, name: 'Resultado' })).toBeInTheDocument()
    const table = screen.getByRole('table', { name: 'Resultado' })
    // Short headers, with the full names for screen readers.
    const headers = within(table).getAllByRole('columnheader')
    expect(headers).toEqual(['Termo', 'Documento 1', 'Documento 2', 'Documento 3'].map((name) => within(table).getByRole('columnheader', { name })))
    expect(headers.map((header) => (header.querySelector('[aria-hidden="true"]') ?? header).textContent)).toEqual([
      'Termo', 'Doc. 1', 'Doc. 2', 'Doc. 3',
    ])
    expect(tableRows()).toEqual(['cachorro | 1 | 1 | 0', 'dorme | 0 | 0 | 1', 'gato | 1 | 1 | 1', 'o | 2 | 2 | 1', 'persegue | 1 | 1 | 0'])
    expect(within(table).getByRole('rowheader', { name: 'gato' })).toBeInTheDocument()
    expect(table).toHaveAccessibleDescription(ptBRVectorization.results.table.instructions)
    expect(screen.getByText(ptBRVectorization.results.table.instructions)).toBeInTheDocument()
    // The order of the terms is in their details.
    expect(screen.queryByText(ptBRVectorization.results.table.order)).not.toBeInTheDocument()

    const tableRegion = screen.getByRole('region', { name: 'Tabela do resultado' })
    expect(tableRegion).toBe(region())
    expect(tableRegion).toHaveAttribute('tabindex', '0')
  })

  it.each([
    ['en-US', 'enTfidf', ['cat | 1.000 | 1.000 | 1.000', 'chases | 1.288 | 1.288 | 0', 'dog | 1.288 | 1.288 | 0', 'sleeps | 0 | 0 | 1.693', 'the | 2.000 | 2.000 | 1.000']],
    ['pt-BR', 'ptTfidf', ['cachorro | 1,288 | 1,288 | 0', 'dorme | 0 | 0 | 1,693', 'gato | 1,000 | 1,000 | 1,000', 'o | 2,000 | 2,000 | 1,000', 'persegue | 1,288 | 1,288 | 0']],
  ] as const)('shows weights with three decimals and plain zeros (%s)', async (language, fixture, rows) => {
    mockFetch(success(fixture))
    const { user } = renderPage(language)
    await selectStrategy(user, 'TF-IDF')
    await runAndWait(user)

    expect(tableRows()).toEqual(rows)
    const copy = language === 'en-US' ? enUSVectorization : ptBRVectorization
    expect(screen.getByRole('table', { name: copy.results.title })).toHaveAccessibleDescription(copy.results.table.instructions)
    // The instructions are the only text between the heading and the table.
    const notes = [...document.querySelectorAll('[data-result] p')].map((note) => note.textContent)
    expect(notes).toEqual([copy.results.table.instructions])
  })

  it.each([
    ['noWords', 'TF-IDF', enUSVectorization.results.emptyVocabulary.words],
    ['noPairs', 'N-grams', 'No document has at least 2 words, so there are no sequences to count, and the vocabulary and all vectors are empty.'],
  ] as const)('explains an empty vocabulary as a result, not as an error (%s)', async (fixture, strategy, message) => {
    mockFetch(success(fixture))
    const { user } = renderPage()
    await user.click(button('Remove document 3'))
    const { documents } = fixtures[fixture].request
    await replaceText(user, 0, documents[0]!)
    await replaceText(user, 1, documents[1]!)
    await selectStrategy(user, strategy)
    await runAndWait(user)

    expect(within(region()).getByTestId('empty-vocabulary')).toHaveTextContent(message)
    expect(within(region()).queryByRole('table')).not.toBeInTheDocument()
    expect(placeholder()).toBeNull() // It is a result.
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    expect(screen.queryByTestId('no-terms-note')).not.toBeInTheDocument()
  })

  it('names each document that has no terms', async () => {
    mockFetch(success('oneWithoutTerms'))
    const { user } = renderPage()
    await user.click(button('Remove document 3'))
    await replaceText(user, 0, 'one two')
    await replaceText(user, 1, 'three')
    await selectStrategy(user, 'N-grams')
    await runAndWait(user)

    expect(tableRows()).toEqual(['one two | 1 | 0'])
    expect(screen.getAllByTestId('no-terms-note').map((note) => note.textContent)).toEqual([
      'Document 2 has no terms with this strategy, so all the values in its vector are 0.',
    ])
    // Inside the frame, after the table, so the note does not move the frame.
    expect([...region().children].map((child) => child.tagName)).toEqual(['TABLE', 'P'])
  })

  it('says that the result is out of date while the form has other documents or settings', async () => {
    mockFetch(success('enBagOfWords'))
    const { user } = renderPage()
    await runAndWait(user)
    expect(screen.queryByTestId('stale-note')).not.toBeInTheDocument()

    await selectStrategy(user, 'TF-IDF')
    expect(screen.getByTestId('stale-note')).toHaveTextContent(
      'This result is from the last successful run: Bag of Words. Run again to use your changes.',
    )
    await selectStrategy(user, 'Bag of Words')
    expect(screen.queryByTestId('stale-note')).not.toBeInTheDocument()

    const before = tableRows()
    await replaceText(user, 0, 'other\n  text')
    expect(texts()[0]).toBe('other\n  text') // The line break and the spaces are kept.
    expect(screen.getByTestId('stale-note')).toBeInTheDocument()
    expect(tableRows()).toEqual(before)
    await replaceText(user, 0, samples[1].documents[0]!)
    expect(screen.queryByTestId('stale-note')).not.toBeInTheDocument()

    // A different order of the same documents is also a change.
    await replaceText(user, 0, samples[1].documents[1]!)
    await replaceText(user, 1, samples[1].documents[0]!)
    expect(screen.getByTestId('stale-note')).toBeInTheDocument()
  })

  it.each([
    ['en-US', [
      ['enBagOfWords', 'Bag of Words', 'TF-IDF', 'This result is from the last successful run: Bag of Words. Run again to use your changes.'],
      ['enPairs', 'N-grams', 'Bag of Words', 'This result is from the last successful run: N-grams (size 2). Run again to use your changes.'],
      ['enTfidf', 'TF-IDF', 'N-grams', 'This result is from the last successful run: TF-IDF. Run again to use your changes.'],
    ]],
    ['pt-BR', [
      ['ptBagOfWords', 'Bag of Words', 'TF-IDF', 'Este resultado é da última execução bem-sucedida: Bag of Words. Execute novamente para usar suas alterações.'],
      ['ptPairs', 'N-grams', 'Bag of Words', 'Este resultado é da última execução bem-sucedida: N-grams (tamanho 2). Execute novamente para usar suas alterações.'],
      ['ptTfidf', 'TF-IDF', 'N-grams', 'Este resultado é da última execução bem-sucedida: TF-IDF. Execute novamente para usar suas alterações.'],
    ]],
  ] as const)('shows the strategy of the result only when it is out of date, and never a caption (%s)', async (language, cases) => {
    mockFetch(...cases.map(([fixture]) => success(fixture)))
    const { user } = renderPage(language)
    const copy = (language === 'en-US' ? enUSVectorization : ptBRVectorization).results
    const resultText = () => [...document.querySelectorAll('[data-result] > h3, [data-result] > p')].map((element) => element.textContent)

    for (const [, strategy, other, note] of cases) {
      await selectStrategy(user, strategy)
      await runAndWait(user)
      expect(resultText()).toEqual([copy.title, copy.table.instructions])
      await selectStrategy(user, other)
      expect(resultText()).toEqual([copy.title, note, copy.table.instructions])
    }

    // Also when only the documents change.
    await selectStrategy(user, 'TF-IDF')
    expect(resultText()).toEqual([copy.title, copy.table.instructions])
    await replaceText(user, 0, 'changed')
    expect(resultText()).toEqual([copy.title, cases[2][3], copy.table.instructions])
  })

  it('does not count a hidden size as a change', async () => {
    mockFetch(success('enPairs'), success('enBagOfWords'))
    const { user } = renderPage()
    await selectStrategy(user, 'N-grams')
    await runAndWait(user)
    await user.click(screen.getByRole('radio', { name: '3' }))
    expect(screen.getByTestId('stale-note')).toBeInTheDocument()

    await selectStrategy(user, 'Bag of Words')
    await runAndWait(user)
    expect(screen.queryByTestId('stale-note')).not.toBeInTheDocument()
  })
})

describe('VectorizationLabPage — term details', () => {
  async function runTfidf(language: Language = 'en-US') {
    mockFetch(success(language === 'en-US' ? 'enTfidf' : 'ptTfidf'))
    const view = renderPage(language)
    await selectStrategy(view.user, 'TF-IDF')
    await runAndWait(view.user)
    return view
  }

  it('explains every weight with the values of the response (en-US)', async () => {
    const { user } = await runTfidf()
    await user.click(term('sleeps'))

    expect(detailLines()).toEqual([
      'Details of “sleeps”',
      'Position in the vector: 4 of 5',
      enUSVectorization.results.table.order,
      'Document frequency (DF), the number of documents that contain this term: 1 of 3',
      'Inverse document frequency (IDF), larger when fewer documents contain the term: ln((1 + 3) ÷ (1 + 1)) + 1 ≈ 1.693. ln is the natural logarithm.',
      'Document 1: weight = count (TF) 0 × IDF = 0',
      'Document 2: weight = count (TF) 0 × IDF = 0',
      'Document 3: weight = count (TF) 1 × IDF ≈ 1.693',
    ])
    expect(term('sleeps')).toHaveAccessibleName('sleeps')
    // The details are the term's description. jsdom has no layout (every box is 0x0), so Radix treats the term
    // as scrolled out of view and hides them; the described element is therefore checked directly.
    const description = document.getElementById(term('sleeps').getAttribute('aria-describedby')!)
    expect(description).toHaveAttribute('role', 'tooltip')
    expect(description).toHaveTextContent('Document 3: weight = count (TF) 1 × IDF ≈ 1.693')

    // A whole number is exact, so it has "=", as in the figure.
    await user.click(term('the'))
    expect(detailLines()).toContain('Inverse document frequency (IDF), larger when fewer documents contain the term: ln((1 + 3) ÷ (1 + 3)) + 1 = 1.000. ln is the natural logarithm.')
    expect(detailLines()).toContain('Document 1: weight = count (TF) 2 × IDF = 2.000')
  })

  it('explains every weight with the values of the response (pt-BR)', async () => {
    const { user } = await runTfidf('pt-BR')
    await user.click(term('o'))

    expect(detailLines()).toEqual([
      'Detalhes de “o”',
      'Posição no vetor: 4 de 5',
      ptBRVectorization.results.table.order,
      'Frequência nos documentos (DF), a quantidade de documentos que contêm este termo: 3 de 3',
      'Frequência inversa nos documentos (IDF), maior quando menos documentos contêm o termo: ln((1 + 3) ÷ (1 + 3)) + 1 = 1,000. ln é o logaritmo natural.',
      'Documento 1: peso = contagem (TF) 2 × IDF = 2,000',
      'Documento 2: peso = contagem (TF) 2 × IDF = 2,000',
      'Documento 3: peso = contagem (TF) 1 × IDF = 1,000',
    ])
    // A rounded value has "≈", in pt-BR too.
    await user.click(term('dorme'))
    expect(detailLines()).toContain('Documento 3: peso = contagem (TF) 1 × IDF ≈ 1,693')
  })

  it('shows only the position and the order of the terms for counts', async () => {
    mockFetch(success('enBagOfWords'))
    const { user } = renderPage()
    await runAndWait(user)
    await user.click(term('cat'))

    expect(detailLines()).toEqual(['Details of “cat”', 'Position in the vector: 1 of 5', enUSVectorization.results.table.order])
  })

  it('opens on hover and closes when the pointer leaves the table', async () => {
    const { user } = await runTfidf()

    await user.hover(term('dog'))
    await waitFor(() => expect(detailLines()[0]).toBe('Details of “dog”'))

    await user.unhover(term('dog'))
    await user.hover(textareas()[0]!)
    await waitFor(() => expect(openDetails()).toHaveLength(0))
  })

  it('opens on a tap, and closes on a tap outside but not inside the details', async () => {
    await runTfidf()
    // Same jsdom limitation as above: the details are hidden, so they would not accept the tap.
    const user = userEvent.setup({ pointerEventsCheck: 0 })

    await user.pointer({ keys: '[TouchA]', target: term('cat') })
    expect(detailLines()[0]).toBe('Details of “cat”')
    await user.pointer({ keys: '[TouchA]', target: openDetails()[0]! })
    expect(detailLines()[0]).toBe('Details of “cat”')

    await user.pointer({ keys: '[TouchA]', target: term('dog') })
    expect(detailLines()[0]).toBe('Details of “dog”')

    await user.pointer({ keys: '[TouchA]', target: screen.getByRole('heading', { level: 1 }) })
    expect(openDetails()).toHaveLength(0)
  })

  it('closes on a click outside even when the focus stays on the term, but not inside the details', async () => {
    const { user } = await runTfidf()
    await user.click(term('cat'))

    // Touch browsers can keep the focus when an empty area is tapped. fireEvent.click does not move the focus.
    fireEvent.click(openDetails()[0]!)
    expect(detailLines()[0]).toBe('Details of “cat”')
    fireEvent.click(screen.getByRole('heading', { level: 1 }))
    expect(term('cat')).toHaveFocus()
    expect(openDetails()).toHaveLength(0)
  })

  it('opens with the keyboard, closes with Esc and opens again with Enter', async () => {
    const { user } = await runTfidf()
    act(() => region().focus())

    await user.tab()
    expect(term('cat')).toHaveFocus()
    expect(detailLines()[0]).toBe('Details of “cat”')

    await user.keyboard('{Escape}')
    expect(openDetails()).toHaveLength(0)
    expect(term('cat')).toHaveFocus()

    await user.keyboard('{Enter}')
    expect(detailLines()[0]).toBe('Details of “cat”')

    await user.tab() // The focus leaves the table.
    expect(termButtons()).not.toContain(document.activeElement)
    await waitFor(() => expect(openDetails().filter((details) => details.textContent?.includes('“cat”'))).toHaveLength(0))
  })

  it('has one Tab stop for the terms; Up, Down, Home and End move between them without scrolling', async () => {
    const { user } = await runTfidf()
    const tabStops = () => termButtons().filter((element) => element.tabIndex === 0).map((element) => element.textContent)
    expect(tabStops()).toEqual(['cat'])
    act(() => term('cat').focus())

    const steps = [
      ['{ArrowDown}', 'chases'], ['{End}', 'the'], ['{ArrowDown}', 'the'],
      ['{ArrowUp}', 'sleeps'], ['{Home}', 'cat'], ['{ArrowUp}', 'cat'],
    ] as const
    for (const [key, expected] of steps) {
      await user.keyboard(key)
      expect(term(expected)).toHaveFocus()
      expect(tabStops()).toEqual([expected])
      expect(detailLines()[0]).toBe(`Details of “${expected}”`)
    }

    // Keys that would scroll are stopped on a term, even at the first one, but not on the scroll region.
    const isStopped = (target: HTMLElement) => {
      const event = new KeyboardEvent('keydown', { key: 'ArrowUp', bubbles: true, cancelable: true })
      act(() => void target.dispatchEvent(event))
      return event.defaultPrevented
    }
    expect(isStopped(term('cat'))).toBe(true)
    expect(isStopped(region())).toBe(false)
  })

  it('shows the details of the new result, one term at a time and with unique IDs', async () => {
    mockFetch(success('enTfidf'), success('enTfidfWithFourth'))
    const { user } = renderPage()
    await selectStrategy(user, 'TF-IDF')
    await runAndWait(user)
    await user.click(term('sleeps'))
    expect(detailLines().at(-1)).toBe('Document 3: weight = count (TF) 1 × IDF ≈ 1.693')

    await user.click(button('Add document'))
    await user.paste('sleeps')
    await runAndWait(user)
    expect(openDetails()).toHaveLength(0)

    // With the focus and not a click: a pointer leaving open details uses its position, which jsdom does not have.
    act(() => term('sleeps').focus())
    expect(detailLines().at(-2)).toBe('Document 3: weight = count (TF) 1 × IDF ≈ 1.511')
    await user.hover(term('cat'))
    await waitFor(() => expect(detailLines()[0]).toBe('Details of “cat”'))
    const elementIds = [...document.querySelectorAll('[id]')].map((element) => element.id)
    expect(new Set(elementIds).size).toBe(elementIds.length)
    expect(termButtons().filter((element) => element.tabIndex === 0)).toHaveLength(1)
  })
})

describe('VectorizationLabPage — About steps', () => {
  // The weights of Document 3 before and after the last step (spec, "Expected sample results").
  const english = ['sleeps', ['cat 1.000', 'sleeps 1.693', 'the 1.000'], ['cat 1.223', 'sleeps 1.511', 'the 1.223']] as const
  const portuguese = ['dorme', ['dorme 1.693', 'gato 1.000', 'o 1.000'], ['dorme 1.511', 'gato 1.223', 'o 1.223']] as const

  it.each([
    ['en-US', 'en', ...english],
    ['pt-BR', 'pt', ...portuguese],
    // The sample of the other language: the added word is the one of the sample, as both About texts say.
    ['en-US', 'pt', ...portuguese],
    ['pt-BR', 'en', ...english],
  ] as const)('can be followed, with the expected results (interface in %s, sample in %s)', async (language, sample, word, before, after) => {
    const names = [`${sample}BagOfWords`, `${sample}Pairs`, `${sample}Tfidf`, `${sample}TfidfWithFourth`] as const
    const fetchMock = mockFetch(...names.map(success))
    const { user } = renderPage(language)
    await user.click(button(sample === 'en' ? /^(English|Inglês)$/ : /^(Portuguese|Português)$/))
    const values = () => tableRows().map((row) => row.split(' | '))
    const inLanguage = (weights: readonly string[]) =>
      weights.map((weight) => (language === 'pt-BR' ? weight.replace('.', ',') : weight))
    const document3 = () => values().filter((row) => row[3] !== '0').map((row) => `${row[0]} ${row[3]}`)

    // 1. Bag of Words: the vectors of Documents 1 and 2 are equal.
    await runAndWait(user)
    expect(values()).toHaveLength(5)
    expect(values().every(([, first, second]) => first === second)).toBe(true)

    // 2. N-grams with size 2 and the same texts: now they are different, because some sequences are different.
    await selectStrategy(user, 'N-grams', '2')
    await runAndWait(user)
    expect(sentBody(fetchMock, 1).documents).toEqual(sentBody(fetchMock, 0).documents)
    expect(values()).toHaveLength(6)
    expect(values().filter(([, first, second]) => first !== second)).toHaveLength(2)

    // 3. TF-IDF: the details show how each count in Document 3 becomes its weight.
    await selectStrategy(user, 'TF-IDF')
    await runAndWait(user)
    const notes = document3()
    expect(notes).toEqual(inLanguage(before))
    for (const note of notes) {
      const [name, weight] = note.split(' ')
      await user.click(term(name!))
      // Exact whole numbers have "="; rounded values have "≈".
      const sign = /^\d+[.,]000$/.test(weight!) ? '=' : '≈'
      expect(detailLines().at(-1)).toMatch(new RegExp(`3: .+ 1 × IDF ${sign} ${weight!.replace(/[.,]/, '[.,]')}$`))
    }

    // 4. Another document: the text of Document 3 is the same, but all its weights are different.
    await user.click(button(/^(Add document|Adicionar documento)$/))
    await user.paste(word)
    await runAndWait(user)
    expect(sentBody(fetchMock, 3)).toEqual(fixtures[names[3]].request)
    expect(sentBody(fetchMock, 3).documents[2]).toBe(sentBody(fetchMock, 2).documents[2])
    expect(document3()).toEqual(inLanguage(after))
    for (const [index, weight] of document3().entries()) expect(weight).not.toBe(notes[index])
  })
})

describe('VectorizationLabPage — requests and errors', () => {
  const highSurrogate = String.fromCharCode(0xd83d)

  it('reports the length and Unicode errors of all documents without a request, next to each text box', async () => {
    const fetchMock = mockFetch()
    const { user } = renderPage('pt-BR')
    await replaceText(user, 0, 'x'.repeat(1_501))
    await replaceText(user, 2, `a${highSurrogate}b`)
    await user.click(runButton())

    expect(fetchMock).not.toHaveBeenCalled()
    expect(errorCodes()).toEqual(['DOCUMENT_TOO_LONG', 'INVALID_UNICODE'])
    const long = 'Documento 1: este lab aceita no máximo 60 caracteres (recebidos: 1.501).'
    const invalid = 'Documento 3: o texto contém um caractere ou uma sequência de caracteres inválida.'
    expect(screen.getByRole('alert')).toHaveTextContent(long)
    expect(screen.getByRole('alert')).toHaveTextContent(invalid)
    expect(textareas()[0]).toBeInvalid()
    expect(textareas()[0]).toHaveAccessibleDescription(`1.501 de 60 caracteres ${long}`)
    expect(textareas()[1]).toBeValid()
    expect(textareas()[2]).toBeInvalid()
    expect(textareas()[2]).toHaveAccessibleDescription(expect.stringContaining(invalid))
  })

  it.each([
    ['en-US', enUSVectorization, '1,234'],
    ['pt-BR', ptBRVectorization, '1.234'],
  ] as const)('translates every error code and its parameters (%s)', async (language, resource, formatted) => {
    const codes: ApiError[] = [
      { code: 'INVALID_REQUEST', field: null, parameters: null },
      { code: 'DOCUMENTS_REQUIRED', field: 'documents', parameters: null },
      { code: 'TOO_MANY_DOCUMENTS', field: 'documents', parameters: { max: 6, actual: 1234 } },
      { code: 'DOCUMENT_REQUIRED', field: 'documents[1]', parameters: { index: 1 } },
      { code: 'DOCUMENT_TOO_LONG', field: 'documents[2]', parameters: { index: 2, max: 60, actual: 1234 } },
      { code: 'INVALID_UNICODE', field: 'documents[0]', parameters: { index: 0 } },
      { code: 'STRATEGY_REQUIRED', field: 'strategy', parameters: null },
      { code: 'STRATEGY_UNSUPPORTED', field: 'strategy', parameters: { actual: 'other', supported: ['bagOfWords', 'ngrams', 'tfidf'] } },
      { code: 'NGRAM_SIZE_REQUIRED', field: 'ngramSize', parameters: null },
      { code: 'NGRAM_SIZE_OUT_OF_RANGE', field: 'ngramSize', parameters: { min: 2, max: 3, actual: 4 } },
      { code: 'VECTORIZATION_FAILED', field: null, parameters: null },
    ]
    mockFetch(problem(codes))
    const { user } = renderPage(language)
    await selectStrategy(user, 'N-grams')
    await runAndWait(user)

    const { errors } = resource
    const fill = (text: string, values: Record<string, string>) => text.replace(/{{(\w+)}}/g, (_match, name: string) => values[name]!)
    const messages = [...document.querySelectorAll('[data-error-code]')].map((item) => item.textContent)
    expect(messages).toEqual([
      errors.invalidRequest,
      errors.documentsRequired,
      fill(errors.tooManyDocuments, { max: '6', actual: formatted }),
      fill(errors.documentRequired, { number: '2' }),
      fill(errors.documentTooLong, { number: '3', max: '60', actual: formatted }),
      fill(errors.invalidUnicode, { number: '1' }),
      errors.strategyRequired,
      fill(errors.strategyUnsupported, { actual: 'other', supported: 'bagOfWords, ngrams, tfidf' }),
      errors.ngramSizeRequired,
      fill(errors.ngramSizeOutOfRange, { min: '2', max: '3', actual: '4' }),
      errors.vectorizationFailed,
    ])
    expect(screen.queryByText(/Server title that is never shown/)).not.toBeInTheDocument()
    expect(screen.getByTestId('documents-error')).toHaveTextContent(errors.documentsRequired)
    expect(screen.getByRole('group', { name: resource.config.size.label })).toHaveAccessibleDescription(
      `${errors.ngramSizeRequired} ${messages[9]}`,
    )
    expect(screen.getByRole('group', { name: resource.config.strategy.legend })).toHaveAccessibleDescription(
      `${errors.strategyRequired} ${messages[7]}`,
    )
  })

  it('never shows a document error for a different text', async () => {
    mockFetch(problem([
      { code: 'DOCUMENT_REQUIRED', field: 'documents[1]', parameters: { index: 1 } },
      { code: 'DOCUMENT_REQUIRED', field: 'documents[2]', parameters: { index: 2 } },
    ]))
    const { user } = renderPage()
    await replaceText(user, 1, ' ')
    await replaceText(user, 2, '   ')
    await runAndWait(user)
    expect(errorCodes()).toHaveLength(2)
    const invalid = () => textareas().map((textarea) => textarea.getAttribute('aria-invalid') === 'true')
    expect(invalid()).toEqual([false, true, true])

    // Fixing one document hides only its error; restoring its text shows it again, because it is true again.
    await replaceText(user, 1, 'fixed')
    expect(invalid()).toEqual([false, false, true])
    expect(screen.getByRole('alert')).toHaveTextContent('Document 3: enter some text.')
    expect(screen.getByRole('alert')).not.toHaveTextContent('Document 2')
    await replaceText(user, 1, ' ')
    expect(invalid()).toEqual([false, true, true])

    // After removing Document 1, the positions have other texts, so no error points to them.
    await user.click(button('Remove document 1'))
    expect(texts()).toEqual([' ', '   '])
    expect(invalid()).toEqual([false, false])
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('sends a long blank document to the API, which reports that it is blank', async () => {
    const fetchMock = mockFetch(problem([{ code: 'DOCUMENT_REQUIRED', field: 'documents[0]', parameters: { index: 0 } }]))
    const { user } = renderPage()
    await replaceText(user, 0, ' '.repeat(61))
    await runAndWait(user)

    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(sentBody(fetchMock).documents[0]).toBe(' '.repeat(61))
    expect(errorCodes()).toEqual(['DOCUMENT_REQUIRED'])
    expect(screen.getByRole('alert')).not.toHaveTextContent('60')
  })

  it('shows the blank documents together with the other errors when it does not send the request', async () => {
    const fetchMock = mockFetch()
    const { user } = renderPage()
    await replaceText(user, 0, 'x'.repeat(61))
    await replaceText(user, 1, ' ')
    await user.click(runButton())

    expect(fetchMock).not.toHaveBeenCalled()
    expect(errorCodes()).toEqual(['DOCUMENT_TOO_LONG', 'DOCUMENT_REQUIRED'])
    expect(screen.getByRole('alert')).toHaveTextContent('Document 2: enter some text.')
  })

  it('hides a document error after a sample is loaded, but keeps a network error until the next run', async () => {
    const { fetchMock, pending } = mockPendingFetch()
    const { user } = renderPage()
    await replaceText(user, 0, '')
    await user.click(runButton())
    await pending[0]!.answer(problem([{ code: 'DOCUMENT_REQUIRED', field: 'documents[0]', parameters: { index: 0 } }]))
    expect(errorCodes()).toEqual(['DOCUMENT_REQUIRED'])
    await user.click(button('English'))
    expect(errorCodes()).toEqual([])

    await user.click(runButton())
    await pending[1]!.answer(new Response('', { status: 503 }))
    expect(screen.getByRole('alert')).toHaveTextContent('Could not reach the local API. Try again.')
    await user.click(button('Portuguese'))
    await selectStrategy(user, 'TF-IDF')
    expect(errorCodes()).toEqual(['NETWORK_ERROR'])

    // A new request clears the errors as soon as it starts.
    await user.click(runButton())
    expect(fetchMock).toHaveBeenCalledTimes(3)
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    expect(screen.getByText('Loading…')).toBeInTheDocument()
  })

  // Two tests instead of one: together they took more than 15 seconds on a slow computer.
  it('keeps the last result when a later run gets a malformed answer', async () => {
    const malformed = { ...fixtures.enTfidf.response, vocabulary: [] }
    mockFetch(success('enBagOfWords'), success('enPairs'), jsonResponse(malformed))
    const { user } = renderPage()
    await runAndWait(user)
    await selectStrategy(user, 'N-grams')
    await runAndWait(user)
    const before = tableRows()
    await selectStrategy(user, 'TF-IDF')

    await runAndWait(user)
    expect(screen.getByRole('alert')).toHaveTextContent('Unexpected response from the API (HTTP status 200). Check that the API is running.')
    expect(screen.getByRole('alert')).toHaveTextContent(enUSVectorization.results.keptPrevious)
    // Both notes say that the result is from the last successful run, not from the run that failed.
    expect(screen.getByTestId('stale-note')).toHaveTextContent(
      'This result is from the last successful run: N-grams (size 2). Run again to use your changes.',
    )
    expect(tableRows()).toEqual(before)
  })

  it('keeps the last result when a later run fails on the server', async () => {
    mockFetch(success('enBagOfWords'), success('enPairs'), problem([{ code: 'VECTORIZATION_FAILED' }], 500))
    const { user } = renderPage()
    await runAndWait(user)
    await selectStrategy(user, 'N-grams')
    await runAndWait(user)
    const before = tableRows()
    await selectStrategy(user, 'TF-IDF')

    await runAndWait(user)
    expect(errorCodes()).toEqual(['VECTORIZATION_FAILED'])
    expect(screen.getByRole('alert')).toHaveTextContent(enUSVectorization.results.keptPrevious)
    expect(tableRows()).toEqual(before)
    expect(screen.getByTestId('stale-note')).toHaveTextContent('N-grams (size 2)')
  })

  it('sends one request at a time, keeps the focus on Run, and accepts edits during the request', async () => {
    const { fetchMock, pending } = mockPendingFetch()
    const { user } = renderPage()
    await user.click(runButton())
    expect(runButton()).toHaveTextContent('Running…')
    expect(runButton()).toHaveAttribute('aria-disabled', 'true')
    expect(runButton()).toHaveFocus()
    await user.click(runButton())
    await user.dblClick(runButton())
    expect(fetchMock).toHaveBeenCalledTimes(1)

    // None of these changes aborts the request. The result is about what was sent, so it is out of date.
    await user.type(textareas()[0]!, ' edited')
    await user.click(button('Add document'))
    await user.click(button('Remove document 4'))
    await user.click(button('Portuguese'))
    expect(pending[0]!.signal.aborted).toBe(false)
    await pending[0]!.answer(success('enBagOfWords'))

    expect(termButtons()).toHaveLength(5)
    expect(screen.getByTestId('stale-note')).toBeInTheDocument()
    expect(sentBody(fetchMock).documents).toEqual(samples[1].documents)
    expect(texts()).toEqual(samples[0].documents)
    expect(runButton()).toHaveAttribute('aria-disabled', 'false')
  })

  it('aborts the request on Clear, keeps the result, and accepts a new run right away', async () => {
    const { fetchMock, pending } = mockPendingFetch()
    const { user } = renderPage()
    await user.click(runButton())
    await pending[0]!.answer(success('enBagOfWords'))
    const before = tableRows()

    await user.click(runButton())
    await user.click(button('Clear'))
    expect(pending[1]!.signal.aborted).toBe(true)
    expect(runButton()).toHaveTextContent('Run')
    expect(screen.queryByText('Loading…')).not.toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()

    await user.click(button('English'))
    await selectStrategy(user, 'TF-IDF')
    await user.click(runButton())
    expect(fetchMock).toHaveBeenCalledTimes(3)
    // The end of the aborted request must not end the new one.
    expect(runButton()).toHaveTextContent('Running…')
    expect(tableRows()).toEqual(before)
    await pending[2]!.answer(success('enTfidf'))
    expect(tableRows()).not.toEqual(before)
    expect(tableRows()).toContain('dog | 1.288 | 1.288 | 0') // Weights.
    expect(screen.queryByTestId('stale-note')).not.toBeInTheDocument()
  })

  it.each([
    ['Clear', (user: UserEvent) => user.click(button('Clear'))],
    ['leaving the page', (_user: UserEvent, unmount: () => void) => Promise.resolve(unmount())],
  ])('ignores an answer that %s aborts while it is being read', async (_case, abort) => {
    let signal: AbortSignal | undefined
    let readingEnded = false
    vi.stubGlobal('fetch', vi.fn((_url: string, init: RequestInit) => {
      signal = init.signal!
      // The answer has started, so fetch already succeeded; reading its body fails when the request is aborted.
      const json = () =>
        new Promise((_resolve, reject) => {
          signal!.addEventListener('abort', () => {
            readingEnded = true
            reject(new DOMException('Aborted', 'AbortError'))
          })
        })
      return Promise.resolve({ ok: true, status: 200, json } as unknown as Response)
    }))
    const { user, unmount } = renderPage()
    await user.click(runButton())
    expect(signal?.aborted).toBe(false)

    await abort(user, unmount)
    await act(async () => {
      await new Promise((done) => setTimeout(done, 20))
    })

    expect(signal?.aborted).toBe(true)
    expect(readingEnded).toBe(true)
    expect(errorCodes()).toEqual([])
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('removes the errors on Clear', async () => {
    mockFetch(new TypeError('Failed to fetch'))
    const { user } = renderPage()
    await runAndWait(user)
    expect(errorCodes()).toEqual(['NETWORK_ERROR'])

    await user.click(button('Clear'))

    expect(errorCodes()).toEqual([])
    expect(placeholder()).toHaveTextContent(enUSVectorization.results.empty)
  })
})

describe('VectorizationLabPage — focus after a result', () => {
  async function twoRunsThenPending() {
    const { pending } = mockPendingFetch()
    const { user } = renderPage()
    await user.click(runButton())
    await pending[0]!.answer(success('enBagOfWords'))
    await selectStrategy(user, 'N-grams')
    await user.click(runButton())
    await pending[1]!.answer(success('enPairs'))
    await selectStrategy(user, 'TF-IDF')
    await user.click(runButton())
    return { user, answer: pending[2]!.answer }
  }

  it('moves from a replaced row to the first row of the new table', async () => {
    const { answer } = await twoRunsThenPending()
    const replaced = termButtons()[3]!
    act(() => replaced.focus())

    await answer(success('enTfidf'))

    expect(replaced).not.toBeInTheDocument()
    expect(termButtons()[0]).toHaveFocus()
    expect(termButtons().filter((element) => element.tabIndex === 0)).toEqual([termButtons()[0]])
    expect(detailLines()[0]).toBe('Details of “cat”')
  })

  it('moves to the table area when the new table has no rows', async () => {
    const { pending } = mockPendingFetch()
    const { user } = renderPage()
    await user.click(runButton())
    await pending[0]!.answer(success('enBagOfWords'))
    await user.click(button('Remove document 3'))
    await replaceText(user, 0, '?!')
    await replaceText(user, 1, '…')
    await selectStrategy(user, 'TF-IDF')
    await user.click(runButton())
    act(() => term('dog').focus())

    await pending[1]!.answer(success('noWords'))

    expect(region()).toHaveFocus()
    expect(openDetails()).toHaveLength(0)
  })

  it('does not move the focus from other elements or after a failed run', async () => {
    const { user, answer } = await twoRunsThenPending()
    expect(runButton()).toHaveFocus()
    await answer(success('enTfidf'))
    expect(runButton()).toHaveFocus()
    expect(openDetails()).toHaveLength(0)

    vi.stubGlobal('fetch', vi.fn(() => new Promise((_resolve, reject) => setTimeout(() => reject(new TypeError('Failed')), 50))))
    await user.click(runButton())
    const focused = termButtons()[2]!
    act(() => focused.focus())
    await waitFor(() => expect(errorCodes()).toEqual(['NETWORK_ERROR']))
    expect(focused).toHaveFocus()
    expect(focused).toBeInTheDocument()
  })
})

describe('VectorizationLabPage — title', () => {
  it.each(['en-US', 'pt-BR'] as const)('is “Text Vectorization” on the page, in the menu and on the home card (%s)', (language) => {
    const common = language === 'en-US' ? enUSCommon : ptBRCommon
    renderPage(language)
    expect(screen.getByRole('heading', { level: 1 }).textContent).toBe('LAB-002 — Text Vectorization')
    expect(common.home.labs.items.vectorization.title).toBe('LAB-002 — Text Vectorization')
    expect(common.nav.vectorization).toBe('Text Vectorization')
  })
})

describe('VectorizationLabPage — language', () => {
  it('keeps the documents, settings, result and focus, and sends nothing', async () => {
    const fetchMock = mockFetch(success('enBagOfWords'), success('enTfidf'))
    const { user, i18n } = renderPage('en-US')
    await runAndWait(user)
    await selectStrategy(user, 'TF-IDF')
    await runAndWait(user)
    await selectStrategy(user, 'N-grams', '3')
    await user.click(button('Add document'))
    await user.paste('unsent edit')
    const documents = texts()
    expect(tableRows()).toContain('dog | 1.288 | 1.288 | 0')

    await act(() => changeAppLanguage(i18n, 'pt-BR'))

    expect(document.documentElement.lang).toBe('pt-BR')
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('LAB-002 — Text Vectorization')
    expect(texts()).toEqual(documents)
    expect(textareas()[3]).toHaveFocus()
    expect(screen.getByRole('radio', { name: 'N-grams' })).toBeChecked()
    expect(screen.getByRole('radio', { name: '3' })).toBeChecked()
    expect(tableRows()).toContain('dog | 1,288 | 1,288 | 0') // The terms are data; only the number format changes.
    expect(screen.getByRole('table', { name: 'Resultado' })).toBeInTheDocument()
    expect(screen.getByTestId('stale-note')).toHaveTextContent(
      'Este resultado é da última execução bem-sucedida: TF-IDF. Execute novamente para usar suas alterações.',
    )
    expect(screen.getByTestId('document-announcement')).toHaveTextContent('Documento 4 adicionado. Total: 4.')
    expect(fetchMock).toHaveBeenCalledTimes(2)
  })

  it('keeps the errors and translates them', async () => {
    mockFetch(problem([{ code: 'DOCUMENT_TOO_LONG', field: 'documents[0]', parameters: { index: 0, max: 60, actual: 1234 } }]))
    const { user, i18n } = renderPage('en-US')
    await runAndWait(user)
    expect(screen.getByRole('alert')).toHaveTextContent('Document 1: this lab accepts at most 60 characters (received 1,234).')

    await act(() => changeAppLanguage(i18n, 'pt-BR'))

    expect(screen.getByRole('alert')).toHaveTextContent('Documento 1: este lab aceita no máximo 60 caracteres (recebidos: 1.234).')
    expect(textareas()[0]).toBeInvalid()
  })

  it('does not stop or repeat a request in progress', async () => {
    const { fetchMock, pending } = mockPendingFetch()
    const { user, i18n } = renderPage('en-US')
    await user.click(runButton())

    await act(() => changeAppLanguage(i18n, 'pt-BR'))

    expect(pending[0]!.signal.aborted).toBe(false)
    expect(runButton()).toHaveTextContent('Executando…')
    await pending[0]!.answer(success('enBagOfWords'))
    expect(screen.getByRole('table', { name: 'Resultado' })).toBeInTheDocument()
    expect(screen.queryByTestId('stale-note')).not.toBeInTheDocument()
    expect(fetchMock).toHaveBeenCalledTimes(1)
  })

  it('uses the saved language, and English for a language that is not supported', () => {
    stubBrowserLanguages('fr-FR')
    const { unmount } = renderWithProviders(<VectorizationLabPage />)
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('LAB-002 — Text Vectorization')
    expect(texts()).toEqual(samples[1].documents)
    unmount()

    window.localStorage.setItem(languageStorageKey, 'pt-BR')
    renderWithProviders(<VectorizationLabPage />)
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('LAB-002 — Text Vectorization')
    expect(texts()).toEqual(samples[0].documents)
  })
})

describe('VectorizationLabPage — largest result', () => {
  it('shows all 180 terms with a single Tab stop', async () => {
    const documents = Array.from({ length: 6 }, (_, document) =>
      Array.from({ length: 30 }, (_unused, i) => String.fromCharCode(0x4e00 + document * 30 + i)).join(' '),
    )
    const vocabulary = documents.flatMap((text) => text.split(' '))
    const response: VectorizationResponse = {
      strategy: 'bagOfWords',
      ngramSize: null,
      vocabulary,
      vectors: documents.map((_, document) => vocabulary.map((_term, i) => (Math.floor(i / 30) === document ? 1 : 0))),
      termCounts: null,
      documentFrequencies: null,
      inverseDocumentFrequencies: null,
      metrics: { documentCount: 6, vocabularySize: 180, termCount: 180 },
    }
    mockFetch(jsonResponse(response))
    const { user } = renderPage()
    for (let i = 0; i < 3; i++) await user.click(button('Add document'))
    for (const [index, text] of documents.entries()) await replaceText(user, index, text)
    await runAndWait(user)

    expect(region().querySelectorAll('tbody tr')).toHaveLength(180)
    expect(region().querySelectorAll('tbody td')).toHaveLength(1_080)
    expect(termButtons().filter((element) => element.tabIndex === 0)).toHaveLength(1)

    act(() => termButtons()[0]!.focus())
    await user.keyboard('{End}')
    expect(termButtons()[179]).toHaveFocus()
    expect(detailLines()[1]).toBe('Position in the vector: 180 of 180')
  }, 60_000)
})
