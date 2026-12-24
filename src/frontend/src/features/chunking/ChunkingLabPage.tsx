import { useEffect, useId, useRef, useState, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { LabLayout } from '@/components/lab-layout/LabLayout'
import { EmptyState, ErrorState, LoadingState } from '@/components/lab-layout/LabStates'
import { Button } from '@/components/ui/button'
import { runChunking } from './api'
import { ChunkBoxes } from './components/ChunkBoxes'
import { RunComparison } from './components/RunComparison'
import { SummaryCards } from './components/SummaryCards'
import { useErrorMessage, useLocaleFormat } from './format'
import { samplePath, sampleText } from './sample'
import { strategies, type ApiError, type ChunkingRequest, type ChunkingRun, type Strategy } from './types'

// Must match ChunkingValidator in the backend; used for input hints only. The API is authoritative.
const chunkSizeLimits = { min: 10, max: 5000 }
const maxTextLength = 100_000

// "Under the hood" lists only the backend files: that is where the algorithm lives.
const sourceFiles = [
  { key: 'endpoint', path: 'src/backend/AiEngineeringLab.Api/Features/Chunking/Endpoints/ChunkingEndpoints.cs', symbol: 'ChunkingEndpoints.RunAsync' },
  { key: 'runner', path: 'src/backend/AiEngineeringLab.Api/Features/Chunking/Application/ChunkingRunner.cs', symbol: 'ChunkingRunner.Run' },
  { key: 'validator', path: 'src/backend/AiEngineeringLab.Api/Features/Chunking/Application/ChunkingValidator.cs', symbol: 'ChunkingValidator.Validate' },
  { key: 'fixed', path: 'src/backend/AiEngineeringLab.Api/Features/Chunking/Domain/FixedSizeChunker.cs', symbol: 'FixedSizeChunker.Split' },
  { key: 'paragraph', path: 'src/backend/AiEngineeringLab.Api/Features/Chunking/Domain/ParagraphChunker.cs', symbol: 'ParagraphChunker.Split' },
  { key: 'sentence', path: 'src/backend/AiEngineeringLab.Api/Features/Chunking/Domain/SentenceChunker.cs', symbol: 'SentenceChunker.Split' },
  { key: 'chunk', path: 'src/backend/AiEngineeringLab.Api/Features/Chunking/Domain/Chunk.cs', symbol: 'Chunk.FromSpans' },
  { key: 'metrics', path: 'src/backend/AiEngineeringLab.Api/Features/Chunking/Domain/ChunkingMetrics.cs', symbol: 'ChunkingMetrics.For' },
] as const

const toNumberOrNull = (value: string) => (value.trim() === '' ? null : Number(value))

// The API accepts whole numbers only and answers a decimal with INVALID_REQUEST, which has no field.
// Checking here first lets the message appear next to the field that has the decimal.
// A number field whose text is not a number at all (for example "1e") reports an empty value and
// `validity.badInput`; without this check it would be sent as missing.
// Range rules stay in the backend, so the learner still sees its validation errors.
function wholeNumberErrors(fields: Record<string, { value: string; input: HTMLInputElement | null }>): ApiError[] {
  return Object.entries(fields)
    .filter(([, { value, input }]) => input?.validity.badInput === true || (value.trim() !== '' && !Number.isInteger(Number(value))))
    .map(([field]) => ({ code: 'NOT_A_WHOLE_NUMBER', field, parameters: null }))
}

const numberInputClass =
  'h-9 w-40 rounded-md border border-input bg-background px-2 focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none'

export function ChunkingLabPage() {
  const { t } = useTranslation('chunking')
  const format = useLocaleFormat()
  const ids = { text: useId(), chunkSize: useId(), overlap: useId(), strategy: useId(), chunks: useId(), form: useId() }

  // All experiment state lives here, so switching language (a re-render) never loses it.
  const [text, setText] = useState(sampleText)
  const [strategy, setStrategy] = useState<Strategy>('fixed')
  const [chunkSize, setChunkSize] = useState('80')
  const [overlap, setOverlap] = useState('0')
  const [isRunning, setIsRunning] = useState(false)
  const [errors, setErrors] = useState<ApiError[]>([])
  // The strategy of the request that produced `errors`. Some messages depend on it, and it must not
  // change when the learner picks another strategy after the error.
  const [errorStrategy, setErrorStrategy] = useState<Strategy>('fixed')
  const [current, setCurrent] = useState<ChunkingRun | null>(null)
  const [previous, setPrevious] = useState<ChunkingRun | null>(null)
  // Increases on every successful run. It is the key of the chunk list, so a new result starts with
  // the keyboard focus position on the first chunk instead of where the previous result left it.
  const [runNumber, setRunNumber] = useState(0)
  const abortRef = useRef<AbortController | null>(null)
  const chunkSizeRef = useRef<HTMLInputElement>(null)
  const overlapRef = useRef<HTMLInputElement>(null)
  const resultsRef = useRef<HTMLDivElement>(null)
  // True when the keyboard focus was on a chunk box when a new result arrived. The new list replaces
  // that box, so the focus moves to the first new box instead of being lost.
  const refocusChunksRef = useRef(false)
  const errorMessage = useErrorMessage(errorStrategy)

  useEffect(() => () => abortRef.current?.abort(), [])

  useEffect(() => {
    if (!refocusChunksRef.current) return
    refocusChunksRef.current = false
    resultsRef.current?.querySelector<HTMLElement>('li[data-chunk-index]')?.focus()
  }, [runNumber])

  // Chunk size and overlap only exist for the fixed-size strategy, so their fields are only shown then.
  const isFixed = strategy === 'fixed'
  const fieldErrors = (field: string) => errors.filter((error) => error.field === field)
  // Overlap must stay below the chunk size; used as an input hint only.
  const chunkSizeNumber = Number(chunkSize)
  const overlapMax = chunkSize.trim() !== '' && Number.isInteger(chunkSizeNumber) && chunkSizeNumber > 0 ? chunkSizeNumber - 1 : undefined

  async function run() {
    const clientErrors = isFixed
      ? wholeNumberErrors({
          chunkSize: { value: chunkSize, input: chunkSizeRef.current },
          overlap: { value: overlap, input: overlapRef.current },
        })
      : []
    if (clientErrors.length > 0) {
      abortRef.current?.abort()
      setIsRunning(false)
      setErrorStrategy(strategy)
      setErrors(clientErrors)
      return
    }

    const request: ChunkingRequest = {
      text,
      strategy,
      chunkSize: isFixed ? toNumberOrNull(chunkSize) : null,
      overlap: isFixed ? toNumberOrNull(overlap) : null,
    }

    abortRef.current?.abort()
    const controller = new AbortController()
    abortRef.current = controller
    setIsRunning(true)

    try {
      const result = await runChunking(request, controller.signal)
      if (result.ok) {
        const focused = document.activeElement
        refocusChunksRef.current = focused instanceof HTMLElement && focused.matches('li[data-chunk-index]') && resultsRef.current?.contains(focused) === true
        setPrevious(current)
        setCurrent({ request, response: result.response })
        setRunNumber((value) => value + 1)
        setErrors([])
      } else {
        setErrorStrategy(request.strategy)
        setErrors(result.errors)
      }
    } catch {
      return // Aborted because a newer run started or the page closed.
    } finally {
      if (abortRef.current === controller) setIsRunning(false)
    }
  }

  function renderFieldErrors(field: string, id: string) {
    const list = fieldErrors(field)
    if (list.length === 0) return null
    return (
      <p id={id} className="text-destructive">
        {list.map(errorMessage).join(' ')}
      </p>
    )
  }

  const describedBy = (...values: Array<string | false>) => values.filter(Boolean).join(' ') || undefined

  // The Run button sits outside the settings form (next to "Clear"), so Enter in a settings field
  // submits the form explicitly; preventDefault avoids a second, implicit submission by the browser.
  // While a run is in progress the Run button is unavailable, so Enter does nothing either.
  const submitOnEnter = (event: KeyboardEvent<HTMLInputElement>) => {
    if (event.key !== 'Enter') return
    event.preventDefault()
    if (isRunning) return
    event.currentTarget.form?.requestSubmit()
  }

  // Settings on one row: strategy, then chunk size and overlap. The Run button is in the input panel
  // (next to "Clear") and submits this form through its `form` attribute; Enter in a field also runs.
  const settings = (
    // noValidate: the browser's own validation would block the request with a message in the browser's
    // language, and the learner would never see the backend's validation errors. min/max stay as hints.
    <form
      id={ids.form}
      noValidate
      className="flex flex-wrap items-start gap-x-10 gap-y-4"
      onSubmit={(event) => {
        event.preventDefault()
        // The Run button stays focusable while a run is in progress (aria-disabled, see below),
        // so a click or Enter on it can still submit; this ignores it.
        if (isRunning) return
        void run()
      }}
    >
      <fieldset aria-describedby={fieldErrors('strategy').length > 0 ? `${ids.strategy}-error` : undefined}>
        <legend className="mb-2 font-medium">{t('config.strategy.legend')}</legend>
        <div className="flex h-9 flex-wrap items-center gap-x-6 gap-y-2">
          {strategies.map((option) => (
            <div key={option} className="flex items-center gap-2">
              <input
                type="radio"
                id={`${ids.strategy}-${option}`}
                name="strategy"
                value={option}
                checked={strategy === option}
                onChange={() => setStrategy(option)}
              />
              <label htmlFor={`${ids.strategy}-${option}`}>{t(`config.strategy.options.${option}.label`)}</label>
            </div>
          ))}
        </div>
        {renderFieldErrors('strategy', `${ids.strategy}-error`)}
      </fieldset>

      {/* Chunk size and overlap only apply to fixed size. For the other strategies they are hidden
          (invisible, not focusable, not read by screen readers) but keep their space, so nothing
          below moves when the strategy changes. Their values are kept. */}
      <div
        className="flex flex-wrap items-start gap-x-6 gap-y-4"
        style={{ visibility: isFixed ? 'visible' : 'hidden' }}
        aria-hidden={!isFixed}
        inert={!isFixed}
        data-testid="fixed-size-settings"
      >
        <div className="space-y-1">
          <label htmlFor={ids.chunkSize} className="block font-medium">
            {t('config.chunkSize.label')}
          </label>
          <input
            ref={chunkSizeRef}
            id={ids.chunkSize}
            type="number"
            inputMode="numeric"
            step={1}
            min={chunkSizeLimits.min}
            max={chunkSizeLimits.max}
            value={chunkSize}
            onChange={(event) => setChunkSize(event.target.value)}
            onKeyDown={submitOnEnter}
            aria-invalid={fieldErrors('chunkSize').length > 0}
            aria-describedby={describedBy(`${ids.chunkSize}-help`, fieldErrors('chunkSize').length > 0 && `${ids.chunkSize}-error`)}
            className={numberInputClass}
          />
          <p id={`${ids.chunkSize}-help`} className="text-muted-foreground">
            {t('config.chunkSize.help', { min: format.integer(chunkSizeLimits.min), max: format.integer(chunkSizeLimits.max) })}
          </p>
          {renderFieldErrors('chunkSize', `${ids.chunkSize}-error`)}
        </div>
        <div className="space-y-1">
          <label htmlFor={ids.overlap} className="block font-medium">
            {t('config.overlap.label')}
          </label>
          <input
            ref={overlapRef}
            id={ids.overlap}
            type="number"
            inputMode="numeric"
            step={1}
            min={0}
            max={overlapMax}
            value={overlap}
            onChange={(event) => setOverlap(event.target.value)}
            onKeyDown={submitOnEnter}
            aria-invalid={fieldErrors('overlap').length > 0}
            aria-describedby={describedBy(`${ids.overlap}-help`, fieldErrors('overlap').length > 0 && `${ids.overlap}-error`)}
            className={numberInputClass}
          />
          <p id={`${ids.overlap}-help`} className="text-muted-foreground">
            {t('config.overlap.help')}
          </p>
          {renderFieldErrors('overlap', `${ids.overlap}-error`)}
        </div>
      </div>
    </form>
  )

  // The two panels share the rows of one grid (CSS subgrid on large screens): title, help line,
  // box and footer. Each row takes the height of the taller side, so the text box and the chunk box
  // always start and end at the same height, whatever the length of the texts above them.
  // Each panel must therefore always render exactly these four children, in this order.
  const panelClass = 'grid content-start gap-2 lg:row-span-4 lg:grid-rows-subgrid'
  const boxClass = 'h-72 w-full rounded-md border bg-background p-3 lg:h-96'

  // Left: the text the learner edits.
  const inputPanel = (
    <div className={panelClass}>
      <label htmlFor={ids.text} className="font-medium">
        {t('input.label')}
      </label>
      <p id={`${ids.text}-help`} className="text-muted-foreground">
        {t('input.help', { max: format.integer(maxTextLength) })}
      </p>
      <textarea
        id={ids.text}
        value={text}
        onChange={(event) => setText(event.target.value)}
        spellCheck={false}
        aria-invalid={fieldErrors('text').length > 0}
        aria-describedby={describedBy(`${ids.text}-help`, `${ids.text}-length`, fieldErrors('text').length > 0 && `${ids.text}-error`)}
        className={`${boxClass} resize-none border-input font-mono focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none`}
      />
      <div className="space-y-2">
        {renderFieldErrors('text', `${ids.text}-error`)}
        <div className="flex flex-wrap items-center justify-between gap-2">
          {/* No aria-live: the length is already part of the textarea's description, so a screen
              reader does not announce it again on every key press. */}
          <p id={`${ids.text}-length`} className="text-muted-foreground">
            {t('input.length', { value: format.integer(text.length) })}
          </p>
          <div className="flex flex-wrap gap-2">
            <Button type="button" variant="outline" size="sm" className="text-base" onClick={() => setText(sampleText)}>
              {t('input.loadSample')}
            </Button>
            <Button type="button" variant="outline" size="sm" className="text-base" onClick={() => setText('')}>
              {t('input.clear')}
            </Button>
            {/* aria-disabled instead of disabled: a disabled button loses the keyboard focus in some
                browsers, so the focus would fall to the page body during a run. aria-disabled keeps
                the focus here and is still announced as unavailable; the form ignores the submit. */}
            <Button
              type="submit"
              form={ids.form}
              size="sm"
              className="text-base aria-disabled:cursor-not-allowed aria-disabled:opacity-50 aria-disabled:hover:bg-primary"
              aria-disabled={isRunning}
            >
              {isRunning ? t('config.running') : t('config.run')}
            </Button>
          </div>
        </div>
        <p className="text-muted-foreground">{t('input.sampleSource', { path: samplePath })}</p>
      </div>
    </div>
  )

  // Right: the text returned by the API, one colored box per chunk.
  const resultPanel = (
    <div className={panelClass}>
      <h3 id={ids.chunks} className="font-medium">
        {t('results.chunks.title')}
      </h3>
      <p className="text-muted-foreground">{t('results.chunks.legend')}</p>
      <div ref={resultsRef} aria-labelledby={ids.chunks} role="region" className={`${boxClass} space-y-3 overflow-auto`}>
        {isRunning ? <LoadingState /> : null}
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
                {current ? <span className="mt-2 block text-muted-foreground">{t('results.keptPrevious')}</span> : null}
              </>
            }
          />
        ) : null}
        {current ? (
          <ChunkBoxes key={runNumber} chunks={current.response.chunks} strategy={current.request.strategy} />
        ) : !isRunning && errors.length === 0 ? (
          <EmptyState message={t('results.empty')} />
        ) : null}
      </div>
      {/* Footer row, aligned with the left footer. The overlap legend only applies to fixed size. */}
      <p className="text-muted-foreground">
        {current?.request.strategy === 'fixed' ? t('results.chunks.legendOverlap') : null}
      </p>
    </div>
  )

  const experiment = (
    <div className="space-y-6">
      {settings}
      <div className="grid gap-x-6 gap-y-6 lg:grid-cols-2 lg:grid-rows-[auto_auto_auto_auto] lg:gap-y-2">
        {inputPanel}
        {resultPanel}
      </div>
      {current ? <SummaryCards run={current} /> : null}
      {current && previous ? <RunComparison previous={previous} current={current} /> : null}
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

  return (
    <LabLayout
      title={t('title')}
      subtitle={t('subtitle')}
      about={{
        introduction: (
          <>
            <p>{t('about.introduction')}</p>
            {/* Bold names reuse the Configuration labels so the text and the controls always match. */}
            <ul className="list-disc space-y-2 pl-5">
              {strategies.map((strategy) => (
                <li key={strategy} data-strategy={strategy}>
                  <strong>{t(`config.strategy.options.${strategy}.label`)}</strong>: {t(`about.strategies.${strategy}`)}
                </li>
              ))}
            </ul>
          </>
        ),
        usage: t('about.usage'),
        // Conclusion part: the trade-off and what to try, the introductory scope of this lab, then the next lab.
        conclusion: (
          <>
            <p>{t('about.conclusion')}</p>
            <p>{t('about.scope')}</p>
            <p>{t('about.nextLab')}</p>
          </>
        ),
      }}
      experiment={experiment}
      resultKind="measured"
      underTheHood={underTheHood}
    />
  )
}
