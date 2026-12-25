import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { act, screen, waitFor, within } from '@testing-library/react'
import userEvent, { type UserEvent } from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { changeAppLanguage } from '@/i18n'
import { languageStorageKey } from '@/i18n/languages'
import enUS from '@/i18n/locales/en-US/languageModelInference.json'
import ptBR from '@/i18n/locales/pt-BR/languageModelInference.json'
import { renderWithProviders, stubBrowserLanguages } from '@/test/render'
import { aboutExamples } from './aboutExamples'
import { buildRequest, isResponse } from './api'
import { LanguageModelInferenceLabPage } from './LanguageModelInferenceLabPage'
import { apiErrorCodes, type ApiError, type InferenceResponse, type InferenceStep } from './types'

// Fetch is mocked in these tests: every trace below is invented test data, not model output. Real runs are checked by
// the backend's opt-in Ollama smoke tests and by the manual evaluation.

type Language = 'en-US' | 'pt-BR'
const resources = { 'en-US': enUS, 'pt-BR': ptBR }

const repositoryFile = (path: string) => readFileSync(resolve(process.cwd(), '../..', path), 'utf8').replaceAll('\r\n', '\n')

const candidate = (text: string, probability: number) => ({ text, bytes: null, logProbability: Math.log(probability), probability })

const step = (index: number, overrides: Partial<InferenceStep> = {}): InferenceStep => ({
  index,
  text: index === 0 ? ' blue' : '.',
  bytes: null,
  logProbability: Math.log(0.5),
  probability: 0.5,
  candidates: index === 0 ? [candidate(' blue', 0.5), candidate(' a', 0.25)] : [candidate('.', 0.5), candidate(',', 0.125)],
  selectedRank: 0,
  otherProbability: index === 0 ? 0.25 : 0.375,
  warnings: [],
  ...overrides,
})

const response = (overrides: Partial<InferenceResponse> = {}): InferenceResponse => ({
  input: { text: 'The sky is', selection: 'greedy', temperature: null, seed: null, maxNewTokens: 8 },
  settings: { temperature: 0, seed: 42, maxNewTokens: 8, topLogprobs: 5, topK: 20, topP: 0.95, minP: 0, repeatPenalty: 1, contextLength: 4096 },
  model: { tag: 'qwen3:4b', digest: '359d7dd4bcdab3d86b87d73ac27966f4dbb9f5efdfcc75d34a8764a09474fae7', evaluatedDigest: '359d7dd4bcda', validated: true },
  generatedText: ' blue.',
  steps: [step(0), step(1)],
  traceWarnings: [],
  stopReason: 'length',
  reportedStopReason: 'length',
  generatedTokenCount: 2,
  promptTokenCount: 3,
  totalDurationSeconds: 2.5,
  loadDurationSeconds: 1.25,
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
  JSON.parse(String(fetchMock.mock.calls[call]?.[1]?.body)) as Record<string, unknown>

const textBox = () => screen.getByRole('textbox', { name: /^(Text to continue|Texto para continuar)$/ }) as HTMLTextAreaElement
const runButton = () => screen.getByRole('button', { name: /^(Run|Executar)$/ })
const about = () => screen.getByRole('region', { name: /^(About this lab|Sobre este lab)$/ })
const errorCodes = () => [...document.querySelectorAll<HTMLElement>('[data-error-code]')].map((item) => item.dataset.errorCode)
const candidateRows = () => within(screen.getByTestId('candidates')).getAllByRole('listitem')

function renderPage(language: Language = 'en-US') {
  stubBrowserLanguages(language)
  return { user: userEvent.setup(), ...renderWithProviders(<LanguageModelInferenceLabPage />) }
}

async function typeAndRun(user: UserEvent, text = 'The sky is') {
  await user.type(textBox(), text)
  await user.click(runButton())
  await screen.findByTestId('summary')
}

afterEach(() => {
  vi.unstubAllGlobals()
  localStorage.clear()
})

describe('LanguageModelInferenceLabPage — educational text', () => {
  /** The About text of one language in the specification, as plain lines without Markdown. */
  function specAbout(language: Language) {
    const spec = repositoryFile('docs/labs/LAB-008-language-model-inference.md')
    const start = spec.indexOf(`### ${language}\n`)
    const ends = [spec.indexOf('\n### ', start + 1), spec.indexOf('\n## ', start)].filter((index) => index > 0)
    const end = Math.min(...ends)
    return spec
      .slice(start, end)
      .split('\n')
      .slice(1)
      .map((line) => line.trim())
      // "[Figure: …]" lines mark where a figure goes; they are not part of the text.
      .filter((line) => line !== '' && !line.startsWith('[Figure'))
      .map((line) => line.replace(/^- /, '').replaceAll('**', ''))
  }

  it.each(['en-US', 'pt-BR'] as const)('shows the subtitle and the About text of the specification (%s)', (language) => {
    mockFetch()
    renderPage(language)

    expect(screen.getByTestId('lab-subtitle')).toHaveTextContent(resources[language].subtitle)
    const text = about().textContent?.replace(/\s+/g, ' ') ?? ''
    const lines = specAbout(language)
    expect(lines).toHaveLength(9)
    for (const line of lines) expect(text).toContain(line)
    // The bold names of the alternatives are the labels of the selection control.
    expect([...about().querySelectorAll('[data-about-alternative] > strong')].map((name) => name.textContent)).toEqual([
      `${resources[language].input.greedy}:`,
      `${resources[language].input.sampling}:`,
    ])
    expect(screen.getByRole('radio', { name: resources[language].input.greedy })).toBeInTheDocument()
    // No heading and no card inside the About text.
    expect(within(about()).queryByRole('heading')).not.toBeInTheDocument()
  })

  it('uses the English names of the methods and settings in pt-BR too', () => {
    mockFetch()
    renderPage('pt-BR')
    for (const name of ['Greedy selection', 'Sampling']) expect(screen.getByRole('radio', { name })).toBeInTheDocument()
    const text = about().textContent ?? ''
    for (const term of ['temperature', 'seed', 'top-k', 'top-p', 'logit']) expect(text).toContain(term)
    expect(text).not.toMatch(/gulosa|Amostragem|semente|temperatura/)
  })

  it.each([
    ['en-US', 'Fixed example from one run of this lab, not a result of your input', ['21.41%', '38.94%'], 'Illustrative draw: it lands on candidate 2, “·blue”.'],
    ['pt-BR', 'Exemplo fixo de uma execução deste lab, não é resultado da sua entrada', ['28,67%', '27,81%'], 'Sorteio ilustrativo: cai no candidato 2, “·um”.'],
  ] as const)('shows one fixed-example figure inside each alternative (%s)', (language, label, values, draw) => {
    mockFetch()
    renderPage(language)

    const greedy = about().querySelector<HTMLElement>('[data-about-alternative="greedy"] [data-about-figure="greedy"]')!
    const sampling = about().querySelector<HTMLElement>('[data-about-alternative="sampling"] [data-about-figure="sampling"]')!
    for (const figure of [greedy, sampling]) {
      expect(figure).toHaveTextContent(label)
      // Figures have no focusable elements.
      expect(figure.querySelectorAll('button, a, input, select, textarea, [tabindex]')).toHaveLength(0)
    }
    // Two greedy steps; in each, the first (most likely) candidate is the chosen one.
    const steps = greedy.querySelectorAll('[data-figure-step]')
    expect(steps).toHaveLength(2)
    for (const step of steps) {
      const rows = [...step.querySelectorAll('li[data-chosen]')]
      expect(rows).toHaveLength(1)
      expect(step.querySelector('li')).toBe(rows[0])
    }
    for (const value of values) expect(greedy).toHaveTextContent(value)
    expect(within(sampling).getByTestId('illustrative-draw')).toHaveTextContent(draw)
    // The caption says the probabilities come from a greedy run and that temperature and the filters are not simulated.
    expect(sampling).toHaveTextContent(resources[language].figures.samplingCaption)
    expect(sampling.querySelectorAll('[data-strip-segment]')).toHaveLength(5)
  })

  it.each([
    [
      'en-US',
      'Fixed example with made-up numbers, not a result of your input or of a run of this lab',
      ['What', '·color', '·is', '·the', '·sky', '?'],
      ['[1.47, -0.92, 1.08, …]', '60.65%', '22.31%', '3.46%', '23.5'],
      'Answer: The sky is blue.',
    ],
    [
      'pt-BR',
      'Exemplo fixo com números inventados, não é resultado da sua entrada nem de uma execução deste lab',
      ['De', '·que', '·cor', '·é', '·o', '·cé', 'u', '?'],
      ['[1,39; -0,85; 1,12; …]', '67,03%', '20,19%', '0,49%', '23,6'],
      'Resposta: O céu é azul.',
    ],
  ] as const)('shows the illustrative inference path from the question to the answer before the alternatives (%s)', (language, label, tokens, values, answer) => {
    mockFetch()
    renderPage(language)

    const figure = about().querySelector<HTMLElement>('[data-about-figure="path"]')!
    expect(figure).toBeInTheDocument()
    // In the introduction, before the list of alternatives and outside it.
    expect(figure.closest('[data-about-alternative]')).toBeNull()
    expect(figure.compareDocumentPosition(about().querySelector('[data-about-alternative]')!) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    expect(figure).toHaveTextContent(label)
    expect(figure.querySelectorAll('button, a, input, select, textarea, [tabindex]')).toHaveLength(0)

    // The question's tokens, the five stages, and only the last token's vector marked as used.
    expect([...figure.querySelectorAll('[data-path-token] > span:first-child')].map((token) => token.textContent)).toEqual(tokens)
    expect([...figure.querySelectorAll('[data-path-stage]')].map((stage) => (stage as HTMLElement).dataset.pathStage)).toEqual([
      'tokens',
      'layers',
      'scores',
      'selection',
      'answer',
    ])
    expect(figure.querySelectorAll('tr[data-path-last]')).toHaveLength(1)
    expect(figure.querySelector('tbody tr:last-child')).toHaveAttribute('data-path-last')
    for (const value of values) expect(figure).toHaveTextContent(value)

    // The answer grows one token per step and ends with the end token.
    const steps = figure.querySelectorAll('[data-path-answer-step]')
    expect(steps).toHaveLength(aboutExamples[language].path.answerSteps.length)
    expect(steps[steps.length - 1]).toHaveTextContent(resources[language].figures.path.end)
    // Labels for screen readers: what each part of a step is, and what its percentage means.
    const labels = resources[language].figures.path
    for (const label of [labels.question, labels.newToken, labels.chosenProbability]) expect(steps[0]).toHaveTextContent(label)
    expect(figure).toHaveTextContent(resources[language].figures.spaceNote)
    expect(within(figure).getByTestId('path-answer')).toHaveTextContent(answer)
  })

  it('lists only the backend files under the hood', () => {
    mockFetch()
    renderPage()
    const card = screen.getByRole('region', { name: 'Under the hood' })
    const paths = [...card.querySelectorAll('li > code')].map((code) => code.textContent)
    expect(paths.length).toBe(6)
    for (const path of paths) {
      expect(path).toMatch(/^src\/backend\/AiEngineeringLab\.(Api\/Features\/LanguageModelInference|Application\/UseCases\/LanguageModelInference|Domain\/LanguageModelInference|Infrastructure\/Ollama)\//)
      expect(() => repositoryFile(path!)).not.toThrow()
    }
  })
})

describe('LanguageModelInferenceLabPage — controls', () => {
  it('shows temperature and seed only for sampling, with the model defaults', async () => {
    const { user } = renderPage()
    mockFetch()

    expect(screen.queryByTestId('sampling-settings')).not.toBeInTheDocument()
    await user.click(screen.getByRole('radio', { name: 'Sampling' }))
    expect((screen.getByRole('combobox', { name: 'Temperature' }) as HTMLSelectElement).value).toBe('0.6')
    expect(screen.getByRole('textbox', { name: 'Seed' })).toHaveValue('42')
    expect((screen.getByRole('combobox', { name: 'New tokens (limit)' }) as HTMLSelectElement).value).toBe('8')
    await user.click(screen.getByRole('radio', { name: 'Greedy selection' }))
    expect(screen.queryByTestId('sampling-settings')).not.toBeInTheDocument()
  })

  it.each([
    ['en-US', ['The sky is', 'The dog is a', 'Once upon a time, in a small village,']],
    ['pt-BR', ['O céu é', 'O cachorro é um', 'Era uma vez, em uma pequena vila,']],
  ] as const)('fills the text with an example without running the model (%s)', async (language, list) => {
    const fetchMock = mockFetch()
    const { user } = renderPage(language)

    for (const example of list) {
      await user.click(screen.getByRole('button', { name: example }))
      expect(textBox()).toHaveValue(example)
    }
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('sends greedy selection without temperature or seed, and sampling with them', async () => {
    const fetchMock = mockFetch(jsonResponse(response()), jsonResponse(response()))
    const { user } = renderPage()

    await typeAndRun(user, '  The sky is')
    expect(sentBody(fetchMock)).toEqual({ text: '  The sky is', selection: 'greedy', temperature: null, seed: null, maxNewTokens: 8 })

    await user.click(screen.getByRole('radio', { name: 'Sampling' }))
    await user.selectOptions(screen.getByRole('combobox', { name: 'Temperature' }), '1')
    await user.clear(screen.getByRole('textbox', { name: 'Seed' }))
    await user.type(screen.getByRole('textbox', { name: 'Seed' }), '7')
    await user.selectOptions(screen.getByRole('combobox', { name: 'New tokens (limit)' }), '16')
    await user.click(runButton())
    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(2))
    expect(sentBody(fetchMock, 1)).toEqual({ text: '  The sky is', selection: 'sampling', temperature: 1, seed: 7, maxNewTokens: 16 })
  })

  it('checks the text and the seed before calling the API', async () => {
    const fetchMock = mockFetch()
    const { user } = renderPage('pt-BR')

    await user.click(runButton())
    expect(screen.getByText('Digite um texto para continuar.')).toBeInTheDocument()

    await user.type(textBox(), 'x')
    await user.click(screen.getByRole('radio', { name: 'Sampling' }))
    await user.clear(screen.getByRole('textbox', { name: 'Seed' }))
    await user.type(screen.getByRole('textbox', { name: 'Seed' }), '2147483648')
    await user.click(runButton())
    expect(screen.getByText('A seed deve ser um número inteiro entre 0 e 2147483647.')).toBeInTheDocument()
    expect(screen.getByRole('textbox', { name: 'Seed' })).toHaveAttribute('aria-invalid', 'true')
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('mirrors the backend rules for the text', () => {
    const form = { selection: 'greedy', temperature: 0.6, seed: '42', maxNewTokens: 8 } as const
    expect(buildRequest({ ...form, text: ' \n ' })).toEqual({ errors: [{ code: 'TEXT_REQUIRED', field: 'text' }] })
    expect(buildRequest({ ...form, text: 'a'.repeat(301) })).toEqual({
      errors: [{ code: 'TEXT_TOO_LONG', field: 'text', parameters: { max: 300, actual: 301 } }],
    })
    expect(buildRequest({ ...form, text: 'bad \uD83D' })).toEqual({ errors: [{ code: 'INVALID_TEXT', field: 'text' }] })
    expect('request' in buildRequest({ ...form, text: 'a'.repeat(300) })).toBe(true)
  })
})

describe('LanguageModelInferenceLabPage — results', () => {
  it('shows the trace and navigates the steps without new requests', async () => {
    const fetchMock = mockFetch(jsonResponse(response()))
    const { user } = renderPage()

    await typeAndRun(user)

    expect(screen.getByTestId('input-text')).toHaveTextContent('The sky is')
    expect(screen.getByTestId('step-indicator')).toHaveTextContent('Step 1 of 2')
    expect(document.querySelector('[data-current]')).toHaveTextContent(/blue/)
    expect(candidateRows()[0]).toHaveTextContent('50.00%')
    expect(candidateRows()[0]).toHaveTextContent('Chosen')
    expect(candidateRows()[1]).not.toHaveTextContent('Chosen')
    expect(screen.getByTestId('other-tokens')).toHaveTextContent('Other tokens: 25.00%')
    expect(screen.getByTestId('stop-reason')).toHaveTextContent('Reached the limit of new tokens.')
    expect(screen.getByTestId('duration')).toHaveTextContent('2.5 s')
    expect(screen.getByTestId('settings-used')).toHaveTextContent('Greedy selection · temperature 0.0 · new tokens (limit) 8')
    expect(screen.getByTestId('model')).toHaveTextContent('qwen3:4b (359d7dd4bcda)')
    expect(screen.queryByTestId('unvalidated-model')).not.toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Next step' }))
    expect(screen.getByTestId('step-indicator')).toHaveTextContent('Step 2 of 2')
    expect(screen.getByTestId('other-tokens')).toHaveTextContent('37.50%')
    // At the last step, Next is unavailable but keeps the keyboard focus (aria-disabled, not disabled).
    const next = screen.getByRole('button', { name: 'Next step' })
    expect(next).toHaveAttribute('aria-disabled', 'true')
    expect(next).toHaveFocus()
    await user.click(next)
    expect(screen.getByTestId('step-indicator')).toHaveTextContent('Step 2 of 2')
    await user.click(screen.getByRole('button', { name: 'Previous step' }))
    expect(screen.getByTestId('step-indicator')).toHaveTextContent('Step 1 of 2')
    expect(screen.getByRole('button', { name: 'Previous step' })).toHaveAttribute('aria-disabled', 'true')
    expect(fetchMock).toHaveBeenCalledTimes(1)
  })

  it('shows a space before a token as ·, without changing the raw text', async () => {
    mockFetch(jsonResponse(response()))
    const { user } = renderPage()

    await typeAndRun(user)

    // The typed text stays raw; the generated pieces and the candidates show their leading space as ·.
    expect(screen.getByTestId('input-text').textContent).toBe('The sky is')
    expect(document.querySelector('[data-current]')).toHaveTextContent('·blue')
    expect(candidateRows()[0]).toHaveTextContent('·blue')
  })

  it('keeps input, settings and result when the language changes, without calling the API', async () => {
    const fetchMock = mockFetch(jsonResponse(response()))
    const { user, i18n } = renderPage()

    await typeAndRun(user)
    await user.click(screen.getByRole('button', { name: 'Next step' }))
    await act(() => changeAppLanguage(i18n, 'pt-BR'))

    expect(document.documentElement.lang).toBe('pt-BR')
    expect(textBox()).toHaveValue('The sky is')
    expect(screen.getByTestId('step-indicator')).toHaveTextContent('Passo 2 de 2')
    expect(screen.getByTestId('other-tokens')).toHaveTextContent('Outros tokens: 37,50%')
    expect(screen.getByTestId('duration')).toHaveTextContent('2,5 s')
    expect(localStorage.getItem(languageStorageKey)).toBe('pt-BR')
    expect(fetchMock).toHaveBeenCalledTimes(1)
  })

  it('marks the result as out of date when the text or settings change', async () => {
    mockFetch(jsonResponse(response()))
    const { user } = renderPage()

    await typeAndRun(user)
    expect(screen.queryByTestId('stale-note')).not.toBeInTheDocument()
    await user.selectOptions(screen.getByRole('combobox', { name: 'New tokens (limit)' }), '4')
    expect(screen.getByTestId('stale-note')).toBeInTheDocument()
    // The note is in the input column, right below the text box.
    expect(screen.getByTestId('stale-note').closest('[data-experiment-column]')).toHaveAttribute('data-experiment-column', 'inputs')
    await user.selectOptions(screen.getByRole('combobox', { name: 'New tokens (limit)' }), '8')
    expect(screen.queryByTestId('stale-note')).not.toBeInTheDocument()
    // The result keeps showing the text it was produced with.
    await user.type(textBox(), ' blue')
    expect(screen.getByTestId('stale-note')).toBeInTheDocument()
    expect(screen.getByTestId('input-text')).toHaveTextContent(/^The sky is$/)
  })

  it('shows a chosen token outside the list separately and does not add it to the remainder', async () => {
    const outside = step(0, { text: ' stuffed', probability: 0.0169, selectedRank: null, otherProbability: 0.62 })
    mockFetch(jsonResponse(response({ steps: [outside], generatedText: ' stuffed' })))
    const { user } = renderPage()

    await typeAndRun(user)

    expect(screen.getByTestId('chosen-outside')).toHaveTextContent('Chosen, outside the 5 most likely')
    expect(screen.getByTestId('chosen-outside')).toHaveTextContent('1.69%')
    expect(candidateRows().some((row) => row.textContent?.includes('Chosen'))).toBe(false)
    expect(screen.getByTestId('other-tokens')).toHaveTextContent('62.00%')
  })

  it.each([
    ['replacementCharacter', 'Ollama reported this step incompletely'],
    ['emptyPiece', 'Ollama reported this step incompletely'],
    ['invalidProbability', 'Ollama reported this step incompletely'],
    ['ambiguousSelection', 'cannot be told apart'],
  ])('hides ranks, bars and the remainder of a step with %s', async (warning, message) => {
    const flagged = step(0, { warnings: [warning], selectedRank: warning === 'ambiguousSelection' ? null : 0 })
    mockFetch(jsonResponse(response({ steps: [flagged] })))
    const { user } = renderPage()

    await typeAndRun(user)

    expect(screen.getByTestId('step-warning')).toHaveTextContent(message)
    expect(screen.queryByTestId('other-tokens')).not.toBeInTheDocument()
    expect(screen.queryByTestId('chosen-outside')).not.toBeInTheDocument()
    for (const row of candidateRows()) {
      expect(row).not.toHaveTextContent('%')
      expect(row).not.toHaveTextContent('Chosen')
    }
  })

  it('shows trace-level notices: count mismatch, no steps, model stop, unknown reason and unvalidated model', async () => {
    mockFetch(
      jsonResponse(response({ traceWarnings: ['countMismatch'], generatedTokenCount: 5 })),
      jsonResponse(
        response({
          steps: [],
          generatedText: '',
          stopReason: 'stop',
          reportedStopReason: 'stop',
          model: { tag: 'qwen3:4b', digest: null, evaluatedDigest: 'x', validated: false },
        }),
      ),
      jsonResponse(response({ stopReason: 'unknown', reportedStopReason: 'load', generatedTokenCount: null })),
    )
    const { user } = renderPage()

    await typeAndRun(user)
    expect(screen.getByTestId('count-mismatch')).toHaveTextContent('Ollama counted 5 new tokens but reported 2 steps.')

    await user.click(runButton())
    await screen.findByTestId('no-steps')
    expect(screen.getByTestId('stop-reason')).toHaveTextContent('The model stopped.')
    expect(screen.getByTestId('unvalidated-model')).toBeInTheDocument()
    expect(screen.getByTestId('model')).toHaveTextContent('qwen3:4b (—)')

    await user.click(runButton())
    await waitFor(() => expect(screen.getByTestId('stop-reason')).toHaveTextContent('Unknown stop reason reported: load.'))
    expect(screen.getByTestId('summary')).toHaveTextContent('not reported')
  })

  it('draws a solid border around every generated piece, not only the current one', async () => {
    mockFetch(jsonResponse(response()))
    const { user } = renderPage()

    await typeAndRun(user)
    const pieces = [...document.querySelectorAll<HTMLElement>('[data-step-piece]')]
    expect(pieces).toHaveLength(2)
    for (const piece of pieces) expect(piece.className).toMatch(/\bborder(-2)?\b/)
    expect(pieces[0]).toHaveClass('border-primary')
    expect(pieces[1]).toHaveClass('border-foreground/70')
  })

  it('describes invisible pieces without changing them', async () => {
    const pieces = [step(0, { text: '\n', candidates: [candidate('\n', 0.5)] }), step(1, { text: ' ', candidates: [candidate(' ', 0.5)] })]
    mockFetch(jsonResponse(response({ steps: pieces, generatedText: '\n ' })))
    const { user } = renderPage()

    await typeAndRun(user)

    const continuation = screen.getByTestId('continuation')
    expect(continuation).toHaveTextContent('[line break]')
    expect(continuation).toHaveTextContent('[space]')
    expect(document.querySelector('[data-step-piece="0"] .whitespace-pre-wrap')?.textContent).toBe('\n')
  })

  it('opens the probability explanation on keyboard focus', async () => {
    mockFetch(jsonResponse(response()))
    const { user } = renderPage()

    await typeAndRun(user)
    const trigger = screen.getByRole('button', { name: 'More information: Other tokens' })
    act(() => trigger.focus())
    expect(await screen.findByRole('tooltip')).toHaveTextContent('The part of the probability shared by all tokens not shown.')
  })
})

describe('LanguageModelInferenceLabPage — errors, cancellation and busy state', () => {
  const parameters: Partial<Record<(typeof apiErrorCodes)[number], Record<string, unknown>>> = {
    TEXT_TOO_LONG: { max: 300, actual: 301 },
    TEMPERATURE_OUT_OF_RANGE: { min: 0.1, max: 1 },
    SEED_OUT_OF_RANGE: { min: 0, max: 2147483647 },
    MAX_NEW_TOKENS_OUT_OF_RANGE: { min: 1, max: 16 },
    INFERENCE_TIMEOUT: { seconds: 300 },
    INFERENCE_MODEL_NOT_AVAILABLE: { model: 'qwen3:4b' },
  }

  it.each(['en-US', 'pt-BR'] as const)('translates every API error code (%s)', async (language) => {
    for (const code of apiErrorCodes) {
      mockFetch(problem([{ code, parameters: parameters[code] ?? null }], 400))
      const { user, unmount } = renderPage(language)
      await user.type(textBox(), 'x')
      await user.click(runButton())
      await waitFor(() => expect(errorCodes()).toEqual([code]))
      const message = document.querySelector('[data-error-code]')!.textContent!
      expect(message, code).not.toMatch(/errors\.|{{|—/)
      unmount()
      vi.unstubAllGlobals()
    }
  })

  it('formats error parameters for the language', async () => {
    mockFetch(problem([{ code: 'TEMPERATURE_OUT_OF_RANGE', field: 'temperature', parameters: { min: 0.1, max: 1 } }], 400))
    const { user } = renderPage('pt-BR')
    await user.type(textBox(), 'x')
    await user.click(runButton())
    expect(await screen.findByText('A temperature deve estar entre 0,1 e 1,0.')).toBeInTheDocument()
  })

  it('keeps the previous result, and its current step, after a failed run', async () => {
    mockFetch(jsonResponse(response()), problem([{ code: 'INFERENCE_TIMEOUT', parameters: { seconds: 300 } }], 504))
    const { user } = renderPage()

    await typeAndRun(user)
    await user.click(screen.getByRole('button', { name: 'Next step' }))
    await user.click(runButton())
    await waitFor(() => expect(errorCodes()).toEqual(['INFERENCE_TIMEOUT']))
    expect(screen.getByText('The model did not finish within 300 seconds. Try again (the model may now be loaded) or use fewer new tokens.')).toBeInTheDocument()
    expect(screen.getByText('The last run did not finish. The previous result is still shown.')).toBeInTheDocument()
    expect(screen.getByTestId('summary')).toBeInTheDocument()
    expect(screen.getByTestId('step-indicator')).toHaveTextContent('Step 2 of 2')
  })

  it('names the configured model in the missing-model message', async () => {
    mockFetch(problem([{ code: 'INFERENCE_MODEL_NOT_AVAILABLE', parameters: { model: 'other-model:1b' } }], 503))
    const { user } = renderPage()
    await user.type(textBox(), 'x')
    await user.click(runButton())
    expect(
      await screen.findByText(
        'The model other-model:1b is not installed. With Docker Compose it is downloaded when the application starts; follow the download with: docker compose logs -f ollama-init. With a native installation, download it with: ollama pull other-model:1b.',
      ),
    ).toBeInTheDocument()
  })

  it('cancels a run, ignores a second click while running, and keeps the previous result', async () => {
    let signal: AbortSignal | undefined
    const fetchMock = vi.fn<typeof fetch>()
    fetchMock.mockResolvedValueOnce(jsonResponse(response()))
    fetchMock.mockImplementationOnce((_, init) => {
      signal = init?.signal ?? undefined
      return new Promise((_resolve, reject) => signal?.addEventListener('abort', () => reject(new DOMException('aborted', 'AbortError'))))
    })
    vi.stubGlobal('fetch', fetchMock)
    const { user } = renderPage()

    await typeAndRun(user)
    await user.click(runButton())
    expect(screen.getByText(/The first run can take several minutes/)).toBeInTheDocument()
    expect(runButton()).toHaveAttribute('aria-disabled', 'true')
    await user.click(runButton())
    expect(fetchMock).toHaveBeenCalledTimes(2)

    await user.click(screen.getByRole('button', { name: 'Cancel' }))
    expect(signal?.aborted).toBe(true)
    expect(screen.getByTestId('cancelled')).toHaveTextContent('Run cancelled.')
    expect(screen.getByTestId('summary')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Cancel' })).not.toBeInTheDocument()
    // The Cancel button is gone, so the keyboard focus moves to Run.
    expect(runButton()).toHaveFocus()
  })

  it('aborts the request when the page is left', async () => {
    let signal: AbortSignal | undefined
    vi.stubGlobal(
      'fetch',
      vi.fn<typeof fetch>((_, init) => {
        signal = init?.signal ?? undefined
        return new Promise(() => {})
      }),
    )
    const { user, unmount } = renderPage()
    await user.type(textBox(), 'x')
    await user.click(runButton())
    unmount()
    expect(signal?.aborted).toBe(true)
  })

  it('rejects inconsistent answers as unknown errors', () => {
    expect(isResponse(response())).toBe(true)
    expect(isResponse({ ...response(), steps: [step(1)] })).toBe(false)
    expect(isResponse({ ...response(), steps: [step(0, { selectedRank: 5 })] })).toBe(false)
    expect(isResponse({ ...response(), stopReason: 'other' })).toBe(false)
    expect(isResponse({ ...response(), totalDurationSeconds: 'x' })).toBe(false)
  })
})
