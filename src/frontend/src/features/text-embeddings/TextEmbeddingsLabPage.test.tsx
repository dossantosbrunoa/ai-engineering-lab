import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { act, screen, waitFor, within } from '@testing-library/react'
import userEvent, { type UserEvent } from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { App } from '@/app/App'
import { changeAppLanguage } from '@/i18n'
import enUS from '@/i18n/locales/en-US/textEmbeddings.json'
import ptBR from '@/i18n/locales/pt-BR/textEmbeddings.json'
import { languageStorageKey } from '@/i18n/languages'
import { renderWithProviders, stubBrowserLanguages } from '@/test/render'
import { angleExamples, wordVectors } from './aboutExamples'
import { findTextErrors, isResponse } from './api'
import { anglePlane, planePosition, vectorSpacePlane } from './figureGeometry'
import { parseSamples, sampleIds, samplePaths, samplesFor } from './samples'
import { TextEmbeddingsLabPage } from './TextEmbeddingsLabPage'
import { limits, modelName, previewLength, type ApiError, type TextEmbeddingsRequest, type TextEmbeddingsResponse } from './types'

// Fetch is mocked in these tests: the vectors below are invented test values, not model outputs. Real runs are
// checked by the backend's opt-in Ollama smoke tests and by the manual review.

type Language = 'en-US' | 'pt-BR'
const resources = { 'en-US': enUS, 'pt-BR': ptBR }

// Git may check text files out with CRLF line endings on Windows (core.autocrlf).
const repositoryFile = (path: string) => readFileSync(resolve(process.cwd(), '../..', path), 'utf8').replaceAll('\r\n', '\n')

const invented = (seed: number) => Array.from({ length: 768 }, (_, i) => Math.sin(seed * (i + 1)) / 10)

const response = (overrides: Partial<TextEmbeddingsResponse> = {}): TextEmbeddingsResponse => ({
  model: modelName,
  dimensions: 768,
  embeddingA: invented(1),
  embeddingB: invented(2),
  cosineSimilarity: 0.123456789,
  ...overrides,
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

const sentBody = (fetchMock: { mock: { calls: Array<Parameters<typeof fetch>> } }, call = 0) =>
  JSON.parse(String(fetchMock.mock.calls[call]?.[1]?.body)) as TextEmbeddingsRequest

const runButton = () => screen.getByRole('button', { name: /^(Compare texts|Comparar textos|Comparing…|Comparando…)$/ })
const textA = () => screen.getByRole('textbox', { name: /^(Text A|Texto A)$/ }) as HTMLTextAreaElement
const textB = () => screen.getByRole('textbox', { name: /^(Text B|Texto B)$/ }) as HTMLTextAreaElement
const sampleSelect = () => screen.getByRole('combobox') as HTMLSelectElement
const similarity = () => screen.getByTestId('similarity').textContent
const errorCodes = () => [...document.querySelectorAll<HTMLElement>('[data-error-code]')].map((item) => item.dataset.errorCode)
const about = () => screen.getByRole('region', { name: /^(About this lab|Sobre este lab)$/ })

function renderPage(language: Language = 'en-US') {
  stubBrowserLanguages(language)
  return { user: userEvent.setup(), ...renderWithProviders(<TextEmbeddingsLabPage />) }
}

async function runAndWait(user: UserEvent) {
  await user.click(runButton())
  await waitFor(() => expect(screen.queryByText(/^(Loading…|Carregando…)$/)).not.toBeInTheDocument())
  await waitFor(() => expect(runButton()).not.toHaveAttribute('aria-disabled', 'true'))
}

afterEach(() => {
  vi.unstubAllGlobals()
  localStorage.clear()
})

describe('TextEmbeddingsLabPage — educational text', () => {
  /** The About text of one language in the specification, without part headings and figure markers. */
  function specAbout(language: Language) {
    const spec = repositoryFile('docs/labs/LAB-003-text-embeddings.md')
    const start = spec.indexOf(`### ${language}\n`)
    const end = spec.indexOf('\n### ', start + 1)
    return spec
      .slice(start, end)
      .split('\n')
      .slice(1)
      .filter((line) => line.trim() !== '' && !line.startsWith('**') && !line.startsWith('[Figure'))
  }

  it.each(['en-US', 'pt-BR'] as const)('shows the About text of the specification, word for word (%s)', (language) => {
    const { introduction, usage, conclusion } = resources[language].about
    expect([...Object.values(introduction), usage, conclusion]).toEqual(specAbout(language))
  })

  it.each(['en-US', 'pt-BR'] as const)(
    'names existing samples in the conclusion, and the pairs it suggests comparing share their first text (%s)',
    (language) => {
      const { about: copy, samples: labels } = resources[language]
      for (const id of ['related-word', 'animal', 'unrelated', 'antonym', 'negation', 'order'] as const) {
        expect(copy.conclusion).toContain(`“${labels[id]}”`)
      }
      // The guided comparison relies on a common text ("Dog" / "Cachorro"); a changed sample file must not break it silently.
      const anchors = (['related-word', 'animal', 'unrelated'] as const).map(
        (id) => samplesFor(language).find((sample) => sample.id === id)!.textA,
      )
      expect(new Set(anchors).size).toBe(1)
      expect(copy.conclusion).toContain(`“${anchors[0]}”`)
    },
  )

  it.each([
    ['en-US', 'How can a text be represented by a list of numbers that reflects its meaning?'],
    ['pt-BR', 'Como um texto pode ser representado por uma lista de números que reflete seu significado?'],
  ] as const)('shows the subtitle and the three parts in order, with the figures inside the introduction (%s)', (language, subtitle) => {
    renderPage(language)

    expect(screen.getByTestId('lab-subtitle')).toHaveTextContent(subtitle)
    const parts = [...about().querySelectorAll<HTMLElement>('[data-about-part]')]
    expect(parts.map((part) => part.dataset.aboutPart)).toEqual(['introduction', 'usage', 'conclusion'])
    const figures = [...parts[0]!.querySelectorAll<HTMLElement>('figure')].map((figure) => figure.dataset.figure)
    expect(figures).toEqual(['text-to-embeddings', 'vector-space', 'cosine-similarity'])
    expect(parts[1]!.querySelector('figure')).toBeNull()
    expect(parts[2]!.querySelector('figure')).toBeNull()
  })

  it.each(['en-US', 'pt-BR'] as const)('labels every figure as a fixed example and has nothing focusable in them (%s)', (language) => {
    renderPage(language)

    for (const figure of about().querySelectorAll('figure')) {
      expect(figure.querySelector('figcaption strong')).toHaveTextContent(resources[language].figures.fixedExample)
      expect(figure.querySelectorAll('a, button, input, select, textarea, [tabindex]')).toHaveLength(0)
      for (const svg of figure.querySelectorAll('svg')) expect(svg).toHaveAttribute('aria-hidden', 'true')
    }
  })

  it.each([
    ['en-US', [['Dog', '0.8', '0.6'], ['Hound', '0.78', '0.62'], ['Cat', '0.6', '0.8'], ['Computer', '0.87', '-0.5']]],
    ['pt-BR', [['Cachorro', '0,8', '0,6'], ['Cão', '0,78', '0,62'], ['Gato', '0,6', '0,8'], ['Computador', '0,87', '-0,5']]],
  ] as const)('shows the fixed vectors of figure 1 in the format of the language (%s)', (language, rows) => {
    renderPage(language)

    const figure = about().querySelector<HTMLElement>('[data-figure="text-to-embeddings"]')!
    const shown = [...figure.querySelectorAll('tbody tr')].map((row) => [
      row.querySelector('th')!.textContent,
      ...[...row.querySelectorAll('[data-vector] span')].map((cell) => cell.textContent),
    ])
    expect(shown).toEqual(rows)
  })

  it('draws every arrow of figure 2 at the coordinates of the fixture, with an equal scale on both axes', () => {
    renderPage()

    const figure = about().querySelector<HTMLElement>('[data-figure="vector-space"]')!
    const arrows = [...figure.querySelectorAll<SVGGElement>('[data-arrow]')]
    expect(arrows.map((arrow) => [arrow.dataset.arrow, Number(arrow.dataset.x), Number(arrow.dataset.y)])).toEqual(
      wordVectors.map(({ id, vector }) => [id, ...vector]),
    )
    for (const arrow of arrows) {
      const { x, y } = arrow.dataset
      const polygon = arrow.querySelector('polygon')!
      // The arrowhead's point is the tip, in SVG units: 100 per data unit, with the y axis inverted.
      expect(polygon.getAttribute('points')!.split(' ')[0]).toBe(`${Number(x) * 100},${-Number(y) * 100}`)
    }
    // The drawing area has the plane's proportions, so a unit is as long on both axes.
    const area = figure.querySelector<HTMLElement>('[data-plane]')!
    const { minX, maxX, minY, maxY } = vectorSpacePlane
    const [ratioWidth, ratioHeight] = area.style.aspectRatio.split('/').map(Number)
    expect(ratioWidth).toBeCloseTo(maxX - minX, 9)
    expect(ratioHeight).toBeCloseTo(maxY - minY, 9)
    expect(figure.querySelector('svg')!.getAttribute('viewBox')).toBe(
      `${minX * 100} ${-maxY * 100} ${(maxX - minX) * 100} ${(maxY - minY) * 100}`,
    )
  })

  it('places positions in percent with the y axis inverted', () => {
    expect(planePosition({ minX: 0, maxX: 2, minY: -1, maxY: 1 }, [1, 1])).toEqual({ left: 50, top: 0 })
    expect(planePosition({ minX: 0, maxX: 2, minY: -1, maxY: 1 }, [2, -1])).toEqual({ left: 100, top: 100 })
  })

  it.each([
    ['en-US', ['15°', '0.97'], ['90°', '0.00'], ['180°', '-1.00']],
    ['pt-BR', ['15°', '0,97'], ['90°', '0,00'], ['180°', '-1,00']],
  ] as const)('shows the angles and similarities of figure 3 from the fixture (%s)', (language, ...panels) => {
    renderPage(language)

    const figure = about().querySelector<HTMLElement>('[data-figure="cosine-similarity"]')!
    const shown = [...figure.querySelectorAll<HTMLElement>('[data-angle]')].map((panel) => [
      panel.querySelector('[data-value="angle"]')!.textContent,
      panel.querySelector('[data-value="similarity"]')!.textContent,
    ])
    expect(shown).toEqual(panels)
    const vectorB = [...figure.querySelectorAll<SVGGElement>('[data-vector="b"]')].map((group) => [Number(group.dataset.x), Number(group.dataset.y)])
    expect(vectorB).toEqual(angleExamples.map(({ b }) => b))
    expect(anglePlane.maxX).toBeGreaterThan(1)
  })

  it('lists only existing backend files and symbols under the hood', () => {
    renderPage()

    const card = screen.getByRole('region', { name: 'Under the hood' })
    const paths = [...card.querySelectorAll('code')].map((code) => code.textContent!).filter((text) => text.startsWith('src/'))
    expect(paths.length).toBeGreaterThan(0)
    for (const path of paths) {
      expect(path).toMatch(/^src\/backend\//)
      const source = repositoryFile(path)
      const symbols = card.querySelector(`li:nth-child(${paths.indexOf(path) + 1}) span code`)!.textContent!
      // "Class.Member" must name a class of that file and a member in it; a bare name must appear in it.
      for (const symbol of symbols.split(', ')) {
        const [owner, member] = symbol.includes('.') ? symbol.split('.') : [undefined, symbol]
        if (owner) expect(source).toMatch(new RegExp(`class ${owner}\\b`))
        expect(source).toMatch(new RegExp(`\\b${member}\\b`))
      }
    }
  })
})

describe('TextEmbeddingsLabPage — samples', () => {
  it('reads both sample files from datasets/, with every sample ID in order', () => {
    for (const path of Object.values(samplePaths)) {
      expect(parseSamples(repositoryFile(path)).map((sample) => sample.id)).toEqual([...sampleIds])
    }
  })

  it('has the sentences of the About text in the ambiguity sample', () => {
    expect(samplesFor('en-US').find((sample) => sample.id === 'ambiguity')).toMatchObject({
      textA: 'I sat by the river bank',
      textB: 'I deposited money at the bank',
    })
    expect(samplesFor('pt-BR').find((sample) => sample.id === 'ambiguity')).toMatchObject({
      textA: 'Sentei no banco da praça',
      textB: 'Depositei dinheiro no banco',
    })
  })

  it.each([
    ['en-US', 'The dog is sleeping', 'The hound is resting', 'Same idea, other words'],
    ['pt-BR', 'O cachorro está dormindo', 'O cão está descansando', 'Mesma ideia, outras palavras'],
  ] as const)('starts with the paraphrase sample of the language (%s)', (language, a, b, label) => {
    renderPage(language)

    expect([textA().value, textB().value]).toEqual([a, b])
    expect(sampleSelect().selectedOptions[0]).toHaveTextContent(label)
  })

  it('loads both texts of a sample in the current language without running', async () => {
    const fetchMock = mockFetch()
    const { user } = renderPage('pt-BR')

    await user.selectOptions(sampleSelect(), 'multilingual')

    expect([textA().value, textB().value]).toEqual(['Cachorro', 'Dog'])
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('shows the placeholder when the texts are no longer a sample', async () => {
    const { user } = renderPage()

    await user.type(textA(), '!')

    expect(sampleSelect().value).toBe('')
  })
})

describe('TextEmbeddingsLabPage — experiment', () => {
  it('sends the exact texts and shows the signed similarity with four decimal places', async () => {
    const fetchMock = mockFetch(jsonResponse(response({ cosineSimilarity: -0.0567891 })))
    const { user } = renderPage()
    await user.clear(textA())
    await user.type(textA(), '  Café  ')

    await runAndWait(user)

    expect(fetchMock.mock.calls[0]?.[0]).toBe('/api/labs/text-embeddings/run')
    expect(sentBody(fetchMock)).toEqual({ textA: '  Café  ', textB: 'The hound is resting' })
    expect(similarity()).toBe('-0.0568')
  })

  it('puts the inputs in the left column in order and the results in the right column', async () => {
    mockFetch(jsonResponse(response()))
    const { user } = renderPage()
    const inputs = document.querySelector<HTMLElement>('[data-experiment-column="inputs"]')!
    const results = document.querySelector<HTMLElement>('[data-experiment-column="results"]')!

    const expected = [textA(), textB(), sampleSelect(), within(inputs).getByText(modelName), runButton()]
    expect([...inputs.querySelectorAll('textarea, select, code, button')]).toEqual(expected)
    expect(results.querySelector('[data-result-placeholder]')).not.toBeNull()

    await runAndWait(user)

    const result = within(results).getByText('Result').closest<HTMLElement>('[data-result]')!
    const order = [...result.querySelectorAll('[data-embedding], [data-testid="similarity"]')].map(
      (element) => element.getAttribute('data-embedding') ?? 'similarity',
    )
    expect(order).toEqual(['textA', 'textB', 'similarity'])
    expect(inputs.querySelector('[data-result]')).toBeNull()
  })

  it('shows the dimensions, the first values and the last value of each vector, rounded only for display', async () => {
    const values = response()
    mockFetch(jsonResponse(values))
    const { user } = renderPage('pt-BR')
    const format = (value: number) =>
      new Intl.NumberFormat('pt-BR', { minimumFractionDigits: 4, maximumFractionDigits: 4 }).format(value).replace(/^-(0,0000)$/, '$1')

    await runAndWait(user)

    for (const [field, vector] of [['textA', values.embeddingA], ['textB', values.embeddingB]] as const) {
      const section = document.querySelector<HTMLElement>(`[data-embedding="${field}"]`)!
      expect(within(section).getByRole('heading')).toHaveTextContent(`Embedding do ${field === 'textA' ? 'Texto A' : 'Texto B'}: 768 dimensões`)
      expect(section).not.toHaveTextContent('Primeiros')
      const items = [...section.querySelectorAll('li')]
      const first = items.filter((item) => item.matches('[data-value]:not([data-last-value])')).map((item) => item.textContent)
      expect(previewLength).toBe(22)
      expect(first).toEqual(vector.slice(0, previewLength).map(format))
      expect(items.map((item) => (item.matches('[data-ellipsis]') ? '…' : 'value'))).toEqual([...Array(previewLength).fill('value'), '…', 'value'])
      expect(section.querySelector('ol')).toHaveAttribute('role', 'list')
      const last = section.querySelector<HTMLElement>('[data-last-value]')!
      expect(last).not.toHaveAttribute('value')
      expect(last.textContent).toBe(`valor 768: ${format(vector[767]!)}`)
      expect(within(last).getByText('valor 768:', { exact: false })).toHaveClass('sr-only')
    }
  })

  it('explains the similarity in a tooltip that opens on keyboard focus', async () => {
    mockFetch(jsonResponse(response()))
    const { user } = renderPage()
    await runAndWait(user)

    await user.tab()
    while (document.activeElement?.getAttribute('aria-label') !== 'What is cosine similarity?') await user.tab()

    expect(await screen.findByRole('tooltip')).toHaveTextContent(enUS.results.similarity.help)
  })

  it('says that the result is out of date when a text changes, and not when it changes back', async () => {
    mockFetch(jsonResponse(response()))
    const { user } = renderPage()
    await runAndWait(user)
    expect(screen.queryByTestId('stale-note')).not.toBeInTheDocument()

    await user.type(textB(), 'x')
    expect(screen.getByTestId('stale-note')).toHaveTextContent(enUS.results.stale)

    await user.type(textB(), '{Backspace}')
    expect(screen.queryByTestId('stale-note')).not.toBeInTheDocument()
  })

  it('hides an error about a text once that text changes, and keeps the other errors', async () => {
    mockFetch(problem([{ code: 'EMBEDDING_TIMEOUT' }], 504))
    const { user } = renderPage()
    await runAndWait(user)
    expect(errorCodes()).toEqual(['EMBEDDING_TIMEOUT'])

    await user.clear(textA())
    await user.clear(textB())
    await user.click(runButton())
    expect(textA()).toHaveAttribute('aria-invalid', 'true')
    expect(textB()).toHaveAttribute('aria-invalid', 'true')

    await user.type(textA(), 'Dog')
    expect(textA()).not.toHaveAttribute('aria-invalid')
    expect(textB()).toHaveAttribute('aria-invalid', 'true')

    // A general error stays until the next run, even after an edit.
    mockFetch(problem([{ code: 'EMBEDDING_TIMEOUT' }], 504))
    await user.type(textB(), 'Cat')
    await runAndWait(user)
    await user.type(textA(), '!')
    expect(errorCodes()).toEqual(['EMBEDDING_TIMEOUT'])
  })

  it('checks the texts before sending them, with the same codes as the API', async () => {
    const fetchMock = mockFetch()
    const { user } = renderPage()
    await user.clear(textA())
    await user.type(textA(), '   ')

    await user.click(runButton())

    expect(fetchMock).not.toHaveBeenCalled()
    expect(screen.getByText('Text A is empty. Write a word, a sentence or a short passage.')).toBeInTheDocument()
    expect(textA()).toHaveAttribute('aria-invalid', 'true')
  })

  it('finds the same errors as the backend validator', () => {
    const tooLong = 'x'.repeat(limits.maxTextLength + 1)
    expect(findTextErrors({ textA: ' 　', textB: tooLong })).toEqual([
      { code: 'TEXT_REQUIRED', field: 'textA' },
      { code: 'TEXT_TOO_LONG', field: 'textB', parameters: { maxLength: 600, actual: 601 } },
    ])
    expect(findTextErrors({ textA: `a${String.fromCharCode(0xd800)}`, textB: 'x'.repeat(limits.maxTextLength) })).toEqual([
      { code: 'INVALID_TEXT', field: 'textA' },
    ])
  })

  it('uses the same text limit as the API', () => {
    const backendLimits = repositoryFile('src/backend/AiEngineeringLab.Api/Features/TextEmbeddings/Application/TextEmbeddingsValidator.cs')
    expect(backendLimits).toContain(`MaxTextLength = ${limits.maxTextLength};`)
    const settings = repositoryFile('src/backend/AiEngineeringLab.Api/appsettings.json')
    expect(settings).toContain(`"Model": "${modelName}"`)
  })

  /** The translation with its {{name}} placeholders filled in, as i18next renders it. */
  const fill = (template: string, values: Record<string, string | number>) =>
    template.replace(/\{\{(\w+)\}\}/g, (_, name: string) => String(values[name]))

  const generalErrors = [
    ['INVALID_REQUEST', 400, {}, 'invalidRequest'],
    ['EMBEDDING_SERVICE_UNAVAILABLE', 503, {}, 'serviceUnavailable'],
    ['EMBEDDING_MODEL_NOT_AVAILABLE', 503, { model: modelName }, 'modelNotAvailable'],
    ['EMBEDDING_TIMEOUT', 504, {}, 'timeout'],
    ['INVALID_EMBEDDING_RESPONSE', 502, {}, 'invalidResponse'],
    ['EMBEDDING_FAILED', 502, {}, 'failed'],
    ['EMBEDDING_FAILED', 500, {}, 'failed'],
  ] as const
  it.each((['en-US', 'pt-BR'] as const).flatMap((language) => generalErrors.map((error) => [language, ...error] as const)))(
    'localizes %s %s (%s) from the API',
    async (language, code, status, parameters, key) => {
      mockFetch(problem([{ code, field: null, parameters }], status))
      const { user } = renderPage(language)

      await runAndWait(user)

      expect(errorCodes()).toEqual([code])
      expect(screen.getByRole('alert')).toHaveTextContent(fill(resources[language].errors[key], parameters))
    },
  )

  it.each(['en-US', 'pt-BR'] as const)('localizes an error code it does not know as an unexpected answer (%s)', async (language) => {
    mockFetch(problem([{ code: 'SOMETHING_NEW' as ApiError['code'] }], 500))
    const { user } = renderPage(language)

    await runAndWait(user)

    expect(errorCodes()).toEqual(['UNKNOWN_ERROR'])
    expect(screen.getByRole('alert')).toHaveTextContent(fill(resources[language].errors.unknownError, { status: 500 }))
  })

  const fieldErrors = [
    ['TEXT_REQUIRED', 'textA', {}, 'textRequired'],
    ['TEXT_TOO_LONG', 'textB', { maxLength: 600, actual: 700 }, 'textTooLong'],
    ['INVALID_TEXT', 'textA', {}, 'invalidText'],
  ] as const
  it.each((['en-US', 'pt-BR'] as const).flatMap((language) => fieldErrors.map((error) => [language, ...error] as const)))(
    'shows the API error %s %s next to its text',
    async (language, code, field, parameters, key) => {
      mockFetch(problem([{ code, field, parameters }], 400))
      const { user } = renderPage(language)

      await runAndWait(user)

      const fieldLabel = resources[language].input[field]
      expect(screen.getByText(fill(resources[language].errors[key], { ...parameters, field: fieldLabel }))).toBeInTheDocument()
      expect((field === 'textA' ? textA : textB)()).toHaveAttribute('aria-invalid', 'true')
    },
  )

  it('shows a network error when a proxy answers 503 without the API', async () => {
    mockFetch(new Response('', { status: 503 }))
    const { user } = renderPage()

    await runAndWait(user)

    expect(errorCodes()).toEqual(['NETWORK_ERROR'])
  })

  it('keeps the previous result after a failure, and says so', async () => {
    mockFetch(jsonResponse(response()), problem([{ code: 'EMBEDDING_TIMEOUT' }], 504))
    const { user } = renderPage()
    await runAndWait(user)

    await runAndWait(user)

    expect(similarity()).toBe('0.1235')
    expect(screen.getByRole('alert')).toHaveTextContent(enUS.results.keptPrevious)
  })

  it('shows loading inside the result box, and the result with its title only once it is complete', async () => {
    let finish: (value: Response) => void = () => {}
    const fetchMock = vi.fn<typeof fetch>()
    fetchMock.mockResolvedValueOnce(jsonResponse(response()))
    fetchMock.mockImplementationOnce(() => new Promise<Response>((done) => (finish = done)))
    vi.stubGlobal('fetch', fetchMock)
    const { user } = renderPage()
    const results = document.querySelector<HTMLElement>('[data-experiment-column="results"]')!

    await runAndWait(user)
    expect(similarity()).toBe('0.1235')

    // The second run keeps waiting: the box shows only the loading message, not the previous result.
    await user.click(runButton())
    const box = results.querySelector<HTMLElement>('[data-result-placeholder]')!
    expect(within(box).getByRole('status')).toHaveTextContent('Loading…')
    expect(within(box).queryByText(enUS.results.empty)).not.toBeInTheDocument()
    expect(within(results).queryByRole('heading', { name: 'Result' })).not.toBeInTheDocument()
    expect(screen.queryByTestId('similarity')).not.toBeInTheDocument()

    await act(async () => finish(jsonResponse(response({ cosineSimilarity: 0.5 }))))

    await waitFor(() => expect(similarity()).toBe('0.5000'))
    expect(within(results).getByRole('heading', { name: 'Result' })).toBeInTheDocument()
    expect(results.querySelector('[data-result-placeholder]')).toBeNull()
  })

  it('announces a completed run to screen readers, and nothing for a failed one', async () => {
    let finish: (value: Response) => void = () => {}
    const fetchMock = vi.fn<typeof fetch>()
    fetchMock.mockResolvedValueOnce(jsonResponse(response()))
    fetchMock.mockImplementationOnce(() => new Promise<Response>((done) => (finish = done)))
    vi.stubGlobal('fetch', fetchMock)
    const { user } = renderPage()
    const announcement = screen.getByTestId('run-announcement')
    expect(announcement).toHaveAttribute('aria-live', 'polite')
    expect(announcement).toHaveTextContent(/^$/)

    await runAndWait(user)
    expect(announcement).toHaveTextContent(enUS.results.announce)

    await user.click(runButton())
    expect(announcement).toHaveTextContent(/^$/)
    await act(async () => finish(problem([{ code: 'EMBEDDING_TIMEOUT' }], 504)))

    await waitFor(() => expect(errorCodes()).toEqual(['EMBEDDING_TIMEOUT']))
    // The previous result is shown again, but the failed run is not announced as complete.
    expect(similarity()).toBe('0.1235')
    expect(screen.getByTestId('run-announcement')).toHaveTextContent(/^$/)
  })

  it('announces each successful run, even with the same text', async () => {
    let finish: (value: Response) => void = () => {}
    const fetchMock = vi.fn<typeof fetch>()
    fetchMock.mockResolvedValueOnce(jsonResponse(response()))
    fetchMock.mockImplementationOnce(() => new Promise<Response>((done) => (finish = done)))
    vi.stubGlobal('fetch', fetchMock)
    const { user } = renderPage()
    const announcement = screen.getByTestId('run-announcement')
    await runAndWait(user)
    expect(announcement).toHaveTextContent(enUS.results.announce)

    // The region is emptied while the second run is in progress, so the same text is announced again after it.
    await user.click(runButton())
    expect(announcement).toHaveTextContent(/^$/)
    await act(async () => finish(jsonResponse(response())))

    await waitFor(() => expect(announcement).toHaveTextContent(enUS.results.announce))
  })

  it('does not announce again when the language changes or a text is edited', async () => {
    mockFetch(jsonResponse(response()), jsonResponse(response()))
    const { user, i18n } = renderPage('en-US')
    const announcement = screen.getByTestId('run-announcement')
    await runAndWait(user)
    expect(announcement).toHaveTextContent(enUS.results.announce)

    // Switching the language must not turn "Comparison complete." into "Comparação concluída.".
    await act(() => changeAppLanguage(i18n, 'pt-BR'))
    expect(announcement).toHaveTextContent(/^$/)

    await runAndWait(user)
    expect(announcement).toHaveTextContent(ptBR.results.announce)
    await user.type(textA(), '!')
    expect(announcement).toHaveTextContent(/^$/)
  })

  it('does not announce a run whose texts changed while it was running, and shows its result as out of date', async () => {
    let finish: (value: Response) => void = () => {}
    vi.stubGlobal('fetch', vi.fn<typeof fetch>(() => new Promise<Response>((done) => (finish = done))))
    const { user } = renderPage()

    await user.click(runButton())
    await user.type(textA(), '!')
    await act(async () => finish(jsonResponse(response())))

    await waitFor(() => expect(similarity()).toBe('0.1235'))
    expect(screen.getByTestId('stale-note')).toHaveTextContent(enUS.results.stale)
    expect(screen.getByTestId('run-announcement')).toHaveTextContent(/^$/)
  })

  it('cancels the request when the learner leaves the page, without an error', async () => {
    // Like a browser: an aborted fetch rejects with an AbortError.
    const fetchMock = vi.fn<typeof fetch>(
      (_, init) =>
        new Promise<Response>((_done, fail) =>
          init?.signal?.addEventListener('abort', () => fail(new DOMException('The operation was aborted.', 'AbortError'))),
        ),
    )
    vi.stubGlobal('fetch', fetchMock)
    const consoleError = vi.spyOn(console, 'error')
    const { user, unmount } = renderPage()

    await user.click(runButton())
    const signal = fetchMock.mock.calls[0]?.[1]?.signal
    unmount()
    await act(async () => {})

    expect(signal?.aborted).toBe(true)
    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(consoleError).not.toHaveBeenCalled()
    consoleError.mockRestore()
  })

  it('ignores an answer that arrives after the learner left the page', async () => {
    let finish: (value: Response) => void = () => {}
    const fetchMock = vi.fn<typeof fetch>(() => new Promise<Response>((done) => (finish = done)))
    vi.stubGlobal('fetch', fetchMock)
    const consoleError = vi.spyOn(console, 'error')
    const { user, unmount } = renderPage()

    await user.click(runButton())
    const signal = fetchMock.mock.calls[0]?.[1]?.signal
    unmount()
    // The answer arrives after the page is gone (an abort while the body is read): nothing else is requested
    // and nothing fails.
    await act(async () => finish(jsonResponse(response())))

    expect(signal?.aborted).toBe(true)
    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(consoleError).not.toHaveBeenCalled()
    consoleError.mockRestore()
  })

  it('sends only one request while one is running', async () => {
    let finish: (value: Response) => void = () => {}
    const fetchMock = vi.fn<typeof fetch>(() => new Promise<Response>((done) => (finish = done)))
    vi.stubGlobal('fetch', fetchMock)
    const { user } = renderPage()

    await user.click(runButton())
    await user.click(runButton())
    expect(runButton()).toHaveAttribute('aria-disabled', 'true')
    expect(runButton()).toHaveTextContent('Comparing…')
    await act(async () => finish(jsonResponse(response())))

    expect(fetchMock).toHaveBeenCalledTimes(1)
    await waitFor(() => expect(similarity()).toBe('0.1235'))
  })

  it('rejects an answer that is not a complete result', () => {
    expect(isResponse(response())).toBe(true)
    expect(isResponse(response({ dimensions: 767 }))).toBe(false)
    expect(isResponse(response({ cosineSimilarity: 1.5 }))).toBe(false)
    expect(isResponse(response({ embeddingB: [...invented(2).slice(1), Number.NaN] }))).toBe(false)
    expect(isResponse({ ...response(), model: '' })).toBe(false)
  })
})

describe('TextEmbeddingsLabPage — languages', () => {
  it('keeps the texts and the result when the language changes, and formats the numbers again', async () => {
    const values = response({ cosineSimilarity: 0.98765 })
    mockFetch(jsonResponse(values))
    const { user, i18n } = renderPage('en-US')
    await user.clear(textA())
    await user.type(textA(), 'My own text')
    await runAndWait(user)
    expect(similarity()).toBe('0.9877')
    await user.type(textB(), '!')
    expect(screen.getByTestId('stale-note')).toHaveTextContent(enUS.results.stale)

    await act(() => changeAppLanguage(i18n, 'pt-BR'))

    expect(textA().value).toBe('My own text')
    expect(textB().value).toBe('The hound is resting!')
    expect(similarity()).toBe('0,9877')
    const firstValue = document.querySelector('[data-embedding="textA"] [data-value]')!.textContent
    expect(firstValue).toBe(new Intl.NumberFormat('pt-BR', { minimumFractionDigits: 4, maximumFractionDigits: 4 }).format(values.embeddingA[0]!))
    expect(screen.getByTestId('stale-note')).toHaveTextContent(ptBR.results.stale)
    expect(screen.getByRole('button', { name: 'Comparar textos' })).toBeInTheDocument()
    expect(localStorage.getItem(languageStorageKey)).toBe('pt-BR')
  })

  it('falls back to English for an unsupported browser language', () => {
    renderPage('fr-FR' as Language)

    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('LAB-003 — Text Embeddings')
    expect(screen.getByTestId('lab-subtitle')).toHaveTextContent(enUS.subtitle)
  })

  it('opens from its route, home card and menu entry', async () => {
    stubBrowserLanguages('pt-BR')
    const user = userEvent.setup()
    renderWithProviders(<App />)

    await user.click(within(screen.getByRole('main')).getByRole('link', { name: 'LAB-003 — Text Embeddings' }))

    expect(screen.getByTestId('lab-subtitle')).toHaveTextContent(ptBR.subtitle)
  })
})
