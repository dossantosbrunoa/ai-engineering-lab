import { useEffect, useId, useRef, useState, type ReactNode } from 'react'
import { Trans, useTranslation } from 'react-i18next'
import { LabLayout } from '@/components/lab-layout/LabLayout'
import { EmptyState, ErrorState } from '@/components/lab-layout/LabStates'
import { Button } from '@/components/ui/button'
import type { SupportedLanguage } from '@/i18n/languages'
import { aboutExamples, findExperiment } from './aboutExamples'
import { compareRows, runLayers, tokenize, type SelectionBody } from './api'
import { AttentionFigure, TracksFigure } from './components/AboutFigures'
import { LayerChart } from './components/LayerChart'
import { RowComparison } from './components/RowComparison'
import { TokenPicker } from './components/TokenPicker'
import { TokenText } from './components/TokenText'
import { useErrorMessage, useLocaleFormat } from './format'
import type { ApiError, CompareRowsResponse, RunLayersResponse, SentenceKey, Token, TokenizeResponse } from './types'

// Must match TokenEmbeddingsValidator and SentenceTokens in the backend; shown as hints and checked before a request (the API checks too).
const maxTextLength = 400
const maxTokens = 32

// "Under the hood" lists only the backend files: that is where the calculation happens.
const backend = 'src/backend/AiEngineeringLab.'
const sourceFiles = [
  { key: 'tokenizerLoader', path: `${backend}Infrastructure/Files/Qwen3/QwenTokenizerLoader.cs`, symbol: 'QwenTokenizerLoader.Load' },
  { key: 'tokenizer', path: `${backend}Domain/TokenEmbeddings/QwenTokenizer.cs`, symbol: 'QwenTokenizer.Encode' },
  { key: 'reader', path: `${backend}Infrastructure/Files/Qwen3/SafetensorsReader.cs`, symbol: 'SafetensorsReader.Open, SafetensorsReader.ReadBf16Row' },
  { key: 'modelLoader', path: `${backend}Infrastructure/Files/Qwen3/Qwen3ModelLoader.cs`, symbol: 'Qwen3ModelLoader.Load, Qwen3ModelLoader.ReadEmbeddingRow' },
  { key: 'bf16', path: `${backend}Domain/TokenEmbeddings/Bf16.cs`, symbol: 'Bf16.ToSingle' },
  { key: 'model', path: `${backend}Domain/TokenEmbeddings/Qwen3PartialModel.cs`, symbol: 'Qwen3PartialModel.Run, Qwen3PartialModel.CausalAttention' },
  { key: 'comparison', path: `${backend}Domain/TokenEmbeddings/VectorComparison.cs`, symbol: 'VectorComparison.Compare' },
  { key: 'holder', path: `${backend}Infrastructure/Files/Qwen3/ModelHolder.cs`, symbol: 'ModelHolder.GetOrLoadModel' },
  { key: 'runner', path: `${backend}Application/UseCases/TokenEmbeddings/TokenEmbeddingsUseCase.cs`, symbol: 'TokenEmbeddingsUseCase.Tokenize, TokenEmbeddingsUseCase.CompareRows, TokenEmbeddingsUseCase.RunLayers' },
  { key: 'validator', path: `${backend}Application/UseCases/TokenEmbeddings/TokenEmbeddingsValidator.cs`, symbol: 'TokenEmbeddingsValidator.ValidateCounts, TokenEmbeddingsValidator.ValidateSelection' },
  { key: 'reference', path: `${backend}Domain/TokenEmbeddings/SentenceTokens.cs`, symbol: 'SentenceTokens.ReferenceFor' },
] as const

const emphasis = { strong: <strong /> }

/** The three requests that one click on Run sends, in order. */
type Step = 'tokenize' | 'compare' | 'layers'

interface Tokenized {
  submitted: { a: string; b: string }
  response: TokenizeResponse
}

interface Selection {
  a: number | null
  b: number | null
}

/** The examples of the language the page shows; the first one is the default pair. */
function examplesFor(language: string) {
  return (aboutExamples[language as SupportedLanguage] ?? aboutExamples['en-US']).experiments
}

/** Why the layers cannot be compared for these two tokens, or null. The backend checks the same rules. */
function layersBlockerKey(tokenA: Token, tokenB: Token) {
  if (tokenA.id !== tokenB.id) return 'warning.idsDiffer' as const
  if (tokenA.position === 0 || tokenB.position === 0) return 'warning.positionZero' as const
  return null
}

export function TokenEmbeddingsLabPage() {
  const { t, i18n } = useTranslation('tokenEmbeddings')
  const format = useLocaleFormat()
  const errorMessage = useErrorMessage()
  const ids = { a: useId(), b: useId(), example: useId() }
  const language = i18n.resolvedLanguage ?? i18n.language

  // All experiment state lives here, so switching language (a re-render) never loses it. The default sentences follow
  // the language when the page opens; a later language switch does not replace them.
  const [texts, setTexts] = useState(() => {
    const [first] = examplesFor(language)
    return { a: first!.sentences[0], b: first!.sentences[1] }
  })
  const [tokenized, setTokenized] = useState<Tokenized | null>(null)
  const [selected, setSelected] = useState<Selection>({ a: null, b: null })
  const [rows, setRows] = useState<CompareRowsResponse | null>(null)
  const [layers, setLayers] = useState<RunLayersResponse | null>(null)
  const [step, setStep] = useState<Step | null>(null)
  const [failure, setFailure] = useState<{ step: Step; errors: ApiError[] } | null>(null)
  const abortRef = useRef<AbortController | null>(null)

  useEffect(() => () => abortRef.current?.abort(), [])

  const examples = examplesFor(language)
  // An example of any language: after a language switch, the kept texts are still an example, and Run preselects its
  // tokens. The keys are the same in every language, so the select box and the hint show it in the current language.
  const currentExample = findExperiment(texts.a, texts.b)
  const isStale = tokenized !== null && (tokenized.submitted.a !== texts.a || tokenized.submitted.b !== texts.b)
  const selectionComplete = selected.a !== null && selected.b !== null
  const selectionChanged = rows !== null && (rows.tokenA.position !== selected.a || rows.tokenB.position !== selected.b)

  /**
   * Tokenize, then compare the table rows of the selected tokens, then run the layers when they apply: one click shows
   * everything. The selection is kept when the texts did not change (so another token can be chosen and run again);
   * otherwise an example's tokens are preselected, and other texts start with no selection.
   */
  async function run() {
    if (step) return
    const submitted = { ...texts }
    const tooLong = (['a', 'b'] as const)
      .filter((key) => submitted[key].length > maxTextLength)
      .map((key): ApiError => ({
        code: 'TEXT_TOO_LONG',
        field: key === 'a' ? 'textA' : 'textB',
        parameters: { max: maxTextLength, actual: submitted[key].length },
      }))
    if (tooLong.length > 0) {
      setFailure({ step: 'tokenize', errors: tooLong })
      return
    }

    abortRef.current?.abort()
    const controller = new AbortController()
    abortRef.current = controller
    const { signal } = controller
    setFailure(null)
    // The step in progress, for an unexpected error (see the catch below).
    let current: Step = 'tokenize'
    try {
      setStep('tokenize')
      const tokenizeResult = await tokenize(submitted.a, submitted.b, signal)
      if (signal.aborted) return
      if (!tokenizeResult.ok) {
        setFailure({ step: 'tokenize', errors: tokenizeResult.errors })
        return
      }
      const response = tokenizeResult.response
      const sameTexts = tokenized !== null && tokenized.submitted.a === submitted.a && tokenized.submitted.b === submitted.b
      const fits = (selection: Selection) =>
        selection.a !== null && selection.b !== null && selection.a < response.a.tokens.length && selection.b < response.b.tokens.length
      const example = findExperiment(submitted.a, submitted.b)
      const next: Selection =
        sameTexts && fits(selected) ? selected : example ? { a: example.positions[0], b: example.positions[1] } : { a: null, b: null }
      setTokenized({ submitted, response })
      setSelected(next)
      setRows(null)
      setLayers(null)
      if (next.a === null || next.b === null) return

      const body: SelectionBody = { textA: submitted.a, textB: submitted.b, positionA: next.a, positionB: next.b }
      current = 'compare'
      setStep('compare')
      const compareResult = await compareRows(body, signal)
      if (signal.aborted) return
      if (!compareResult.ok) {
        setFailure({ step: 'compare', errors: compareResult.errors })
        return
      }
      setRows(compareResult.response)
      if (layersBlockerKey(compareResult.response.tokenA, compareResult.response.tokenB) !== null) return

      current = 'layers'
      setStep('layers')
      const layersResult = await runLayers(body, signal)
      if (signal.aborted) return
      if (!layersResult.ok) {
        setFailure({ step: 'layers', errors: layersResult.errors })
        return
      }
      setLayers(layersResult.response)
    } catch {
      // Aborted: a newer request started or the page closed, and nothing is shown. Any other error is reported, so a
      // run never ends silently with half of its results.
      if (!signal.aborted) setFailure({ step: current, errors: [{ code: 'UNKNOWN_ERROR' }] })
    } finally {
      if (abortRef.current === controller) setStep(null)
    }
  }

  const errors = failure?.errors ?? []

  const textInput = (key: SentenceKey) => {
    const label = key === 'a' ? t('input.sentenceA') : t('input.sentenceB')
    const count = tokenized && !isStale ? tokenized.response[key].tokens.length : null
    return (
      <div className="space-y-2">
        <label htmlFor={ids[key]} className="font-medium">
          {label}
        </label>
        <textarea
          id={ids[key]}
          value={texts[key]}
          onChange={(event) => setTexts((current) => ({ ...current, [key]: event.target.value }))}
          spellCheck={false}
          rows={2}
          aria-describedby={`${ids[key]}-counts`}
          className="w-full resize-y rounded-md border border-input bg-background p-2 font-mono focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
        />
        <p id={`${ids[key]}-counts`} className="text-muted-foreground" data-testid={`counts-${key}`}>
          {t('input.length', { value: format.integer(texts[key].length), max: format.integer(maxTextLength) })}
          <span className="block">
            {count === null
              ? t('input.countUnknown', { max: format.integer(maxTokens) })
              : t('input.count', { value: format.integer(count), max: format.integer(maxTokens) })}
          </span>
        </p>
      </div>
    )
  }

  const loadExample = (key: string) => {
    const example = examples.find((item) => item.key === key)
    if (example) setTexts({ a: example.sentences[0], b: example.sentences[1] })
  }

  const stepMessage = step === 'tokenize' ? t('run.stepTokenize') : step === 'compare' ? t('run.stepCompare') : step === 'layers' ? t('layers.running') : null
  const blockerKey = rows ? layersBlockerKey(rows.tokenA, rows.tokenB) : null

  const experiment = (
    <div className="space-y-6">
      <div className="space-y-1.5">
        <label htmlFor={ids.example} className="block font-medium">
          {t('examples.label')}
        </label>
        <select
          id={ids.example}
          value={currentExample?.key ?? 'custom'}
          onChange={(event) => loadExample(event.target.value)}
          aria-describedby={`${ids.example}-hint`}
          className="block w-full rounded-md border border-input bg-background px-3 py-2 text-base focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
        >
          {examples.map((item) => (
            <option key={item.key} value={item.key}>
              {t(`examples.${item.key}.label`)}
            </option>
          ))}
          <option value="custom" disabled>
            {t('examples.custom')}
          </option>
        </select>
        <p id={`${ids.example}-hint`} className="text-muted-foreground" data-testid="example-hint">
          {currentExample ? t(`examples.${currentExample.key}.hint`) : t('examples.customHint')}
        </p>
      </div>
      <div className="grid gap-4 lg:grid-cols-2">
        {textInput('a')}
        {textInput('b')}
      </div>
      <div>
        <Button
          type="button"
          size="sm"
          className="text-base aria-disabled:cursor-not-allowed aria-disabled:opacity-50"
          aria-disabled={step !== null}
          onClick={() => void run()}
          data-action="run"
        >
          {step ? t('run.running') : t('run.button')}
        </Button>
      </div>

      {stepMessage ? (
        <p role="status" aria-live="polite" className="text-muted-foreground" data-testid="run-step">
          {stepMessage}
        </p>
      ) : null}
      {errors.length > 0 ? (
        <ErrorState
          message={
            <>
              <span className="block">{t('results.errorsIntro')}</span>
              <ul className="list-disc pl-5">
                {errors.map((error, i) => (
                  <li key={`${error.code}-${i}`} data-error-code={error.code}>
                    {errorMessage(error)}
                  </li>
                ))}
              </ul>
              {tokenized && failure?.step === 'tokenize' ? <span className="mt-2 block text-muted-foreground">{t('results.keptPrevious')}</span> : null}
            </>
          }
        />
      ) : null}

      {tokenized === null ? (
        step === null && errors.length === 0 ? <EmptyState message={t('results.empty')} /> : null
      ) : (
        <div className="space-y-6">
          {isStale ? (
            <p role="status" className="font-medium" data-testid="stale-note">
              {t('results.stale')}
            </p>
          ) : null}
          <p data-testid="model-identity">
            {t('tokens.identity', { model: tokenized.response.model.name, revision: tokenized.response.model.revision.slice(0, 7) })}
          </p>
          {selectionComplete ? <p data-testid="tokens-select">{t('tokens.select')}</p> : null}
          <div className="grid gap-4 lg:grid-cols-2">
            {(['a', 'b'] as const).map((key) => {
              const label = key === 'a' ? t('input.sentenceA') : t('input.sentenceB')
              return (
                <div key={key} className="space-y-2" data-testid={`tokens-${key}`}>
                  <p className="font-medium">{label}</p>
                  <TokenPicker
                    sentenceLabel={label}
                    tokens={tokenized.response[key].tokens}
                    selected={selected[key]}
                    // While the new tokens are on their way, a click would be overwritten by the run's own selection.
                    disabled={step === 'tokenize'}
                    onSelect={(position) => setSelected((current) => ({ ...current, [key]: position }))}
                  />
                </div>
              )
            })}
          </div>
          {!selectionComplete ? (
            <p className="font-medium" data-testid="select-both">
              {t('warning.selectBoth')}
            </p>
          ) : null}
          {selectionChanged ? (
            <p role="status" className="font-medium" data-testid="selection-changed">
              {t('results.selectionChanged')}
            </p>
          ) : null}

          {rows ? <RowComparison result={rows} /> : null}
          {layers ? (
            <LayersResult result={layers} />
          ) : rows && blockerKey ? (
            <section className="space-y-2" data-testid="layers-blocked" aria-labelledby="layers-blocked-heading">
              <h3 id="layers-blocked-heading" className="font-medium">
                {t('layers.heading')}
              </h3>
              <p data-testid="layers-blocker">{t(blockerKey)}</p>
            </section>
          ) : null}
        </div>
      )}
    </div>
  )

  const underTheHood = (
    <div className="space-y-4">
      <p>{t('underTheHood.intro')}</p>
      <ul className="space-y-3">
        {sourceFiles.map((file) => (
          <li key={file.key}>
            <code className="font-mono break-all">{file.path}</code>
            <span className="block text-muted-foreground">
              <code className="font-mono">{file.symbol}</code> — {t(`underTheHood.files.${file.key}`)}
            </span>
          </li>
        ))}
      </ul>
    </div>
  )

  const paragraph = (key: 'introduction.p1' | 'introduction.p2' | 'introduction.p3' | 'usage.p1' | 'usage.p2' | 'conclusion.p1' | 'conclusion.p2'): ReactNode => (
    <p>
      <Trans t={t} i18nKey={`about.${key}`} components={emphasis} />
    </p>
  )

  return (
    <LabLayout
      title={t('title')}
      subtitle={t('subtitle')}
      about={{
        introduction: (
          <>
            {paragraph('introduction.p1')}
            {paragraph('introduction.p2')}
            <TracksFigure />
            {paragraph('introduction.p3')}
            <AttentionFigure />
          </>
        ),
        usage: (
          <>
            {paragraph('usage.p1')}
            {paragraph('usage.p2')}
          </>
        ),
        conclusion: (
          <>
            {paragraph('conclusion.p1')}
            {paragraph('conclusion.p2')}
          </>
        ),
      }}
      experiment={experiment}
      resultKind="measured"
      underTheHood={underTheHood}
    />
  )
}

/** The result of Run layers: the partial-run label, the tokens compared and the chart. */
function LayersResult({ result }: { result: RunLayersResponse }) {
  const { t } = useTranslation('tokenEmbeddings')
  const format = useLocaleFormat()
  return (
    <section className="space-y-3" data-testid="layers-result" aria-labelledby="layers-result-heading">
      <h3 id="layers-result-heading" className="font-medium">
        {t('layers.heading')}
      </h3>
      <p className="font-medium" data-testid="partial-run">
        {t('layers.partial')}
      </p>
      <ul>
        {([
          ['a', t('input.sentenceA'), result.tokenA],
          ['b', t('input.sentenceB'), result.tokenB],
        ] as const).map(([key, label, token]) => (
          <li key={key}>
            {label}:{' '}
            <code className="rounded-sm bg-slate-100 px-1 font-mono text-slate-900">
              <TokenText value={token.value} />
            </code>{' '}
            · {t('tokens.tooltip', { id: String(token.id), position: format.integer(token.position) })}
          </li>
        ))}
      </ul>
      {result.tokenA.position !== result.tokenB.position ? (
        <p className="font-medium" data-testid="positions-warning">
          {t('warning.positionsDiffer', { a: format.integer(result.tokenA.position), b: format.integer(result.tokenB.position) })}
        </p>
      ) : null}
      <LayerChart result={result} />
    </section>
  )
}
