import { useEffect, useId, useRef, useState } from 'react'
import { Trans, useTranslation } from 'react-i18next'
import { LabLayout } from '@/components/lab-layout/LabLayout'
import { EmptyState, ErrorState, LoadingState } from '@/components/lab-layout/LabStates'
import { Button } from '@/components/ui/button'
import { hasLoneSurrogate, runTokenization } from './api'
import { TokenList } from './components/TokenList'
import { TokenSummary } from './components/TokenSummary'
import { useErrorMessage, useIntegerFormat } from './format'
import { initialSample, samples } from './samples'
import type { TokenizationFailure, TokenizationRun } from './types'

// Must match TokenizationValidator.MaxTextLength in the backend. Shown as a hint and checked before a request
// (the API checks it too). The textarea has no maxLength, so a long paste is never cut silently.
const maxTextLength = 5_000

// "Under the hood" lists only the backend files: that is where the tokenization happens.
const sourceFiles = [
  {
    key: 'tokenizer',
    path: 'src/backend/AiEngineeringLab.Api/Features/Tokenization/Domain/TextTokenizer.cs',
    symbol: 'TextTokenizer.Encode',
  },
  {
    key: 'runner',
    path: 'src/backend/AiEngineeringLab.Api/Features/Tokenization/Application/TokenizationRunner.cs',
    symbol: 'TokenizationRunner.Run',
  },
  {
    key: 'validator',
    path: 'src/backend/AiEngineeringLab.Api/Features/Tokenization/Application/TokenizationValidator.cs',
    symbol: 'TokenizationValidator.Validate',
  },
  {
    key: 'endpoint',
    path: 'src/backend/AiEngineeringLab.Api/Features/Tokenization/Endpoints/TokenizationEndpoints.cs',
    symbol: 'TokenizationEndpoints.RunAsync',
  },
] as const

const emphasis = { strong: <strong />, em: <em /> }

export function TokenizationLabPage() {
  const { t, i18n } = useTranslation('tokenization')
  const integer = useIntegerFormat()
  const errorMessage = useErrorMessage()
  const ids = { text: useId(), results: useId(), samples: useId() }

  // All experiment state lives here, so switching language (a re-render) never loses it. The initial
  // sample follows the language when the page opens (mounts); a later language switch does not replace it.
  const [text, setText] = useState(() => initialSample(i18n.resolvedLanguage ?? i18n.language).text)
  const [isRunning, setIsRunning] = useState(false)
  const [failure, setFailure] = useState<TokenizationFailure | null>(null)
  const [current, setCurrent] = useState<TokenizationRun | null>(null)
  // Increases on every successful run. It is the key of the token list, so a new result starts with
  // the keyboard position on the first token.
  const [runNumber, setRunNumber] = useState(0)
  const abortRef = useRef<AbortController | null>(null)
  const resultsRef = useRef<HTMLDivElement>(null)
  // True when the keyboard focus was on a token when a new result arrived: the focus then moves to the
  // first new token instead of being lost.
  const refocusTokensRef = useRef(false)

  useEffect(() => () => abortRef.current?.abort(), [])

  useEffect(() => {
    if (!refocusTokensRef.current) return
    refocusTokensRef.current = false
    resultsRef.current?.querySelector<HTMLElement>('li[data-token-index]')?.focus()
  }, [runNumber])

  const loadedSample = samples.find((sample) => sample.text === text)
  const isStale = current !== null && current.submittedText !== text
  const hasPartial = current?.response.tokens.some((token) => token.value === null) === true
  // An error about the text is true only for the text that was submitted, so it is shown only while the text
  // box holds that same text (the learner may also edit it before the answer arrives). Other errors stay.
  const errors = failure?.errors.filter((error) => error.field !== 'text' || failure.submittedText === text) ?? []
  const textErrors = errors.filter((error) => error.field === 'text')

  async function run() {
    if (isRunning) return
    const submittedText = text

    // Same rule and parameters as the API's TEXT_TOO_LONG. Checked here so a very long paste gets this
    // message without a request: above 1 MiB a proxy (nginx in Docker) would answer before the API does.
    if (submittedText.length > maxTextLength) {
      setFailure({
        submittedText,
        errors: [{ code: 'TEXT_TOO_LONG', field: 'text', parameters: { max: maxTextLength, actual: submittedText.length } }],
      })
      return
    }
    // A lone surrogate cannot travel as valid JSON text: the API would only see a malformed request
    // (INVALID_REQUEST), so the specific message is shown here, as the validator would.
    if (hasLoneSurrogate(submittedText)) {
      setFailure({ submittedText, errors: [{ code: 'INVALID_UNICODE', field: 'text' }] })
      return
    }

    abortRef.current?.abort()
    const controller = new AbortController()
    abortRef.current = controller
    // Errors of the previous run would otherwise stay next to "Loading…" until the answer arrives.
    setFailure(null)
    setIsRunning(true)

    try {
      const result = await runTokenization(submittedText, controller.signal)
      // Clear (or a newer run) aborted this request: its late answer must not appear.
      if (controller.signal.aborted) return
      if (result.ok) {
        const focused = document.activeElement
        refocusTokensRef.current =
          focused instanceof HTMLElement && focused.matches('li[data-token-index]') && resultsRef.current?.contains(focused) === true
        setCurrent({ submittedText, response: result.response })
        setRunNumber((value) => value + 1)
        setFailure(null)
      } else {
        setFailure({ submittedText, errors: result.errors })
      }
    } catch {
      return // Aborted because Clear was pressed, a newer run started or the page closed.
    } finally {
      if (abortRef.current === controller) setIsRunning(false)
    }
  }

  function clear() {
    abortRef.current?.abort()
    abortRef.current = null
    setIsRunning(false)
    setText('')
    setCurrent(null)
    setFailure(null)
  }

  const describedBy = ['length', textErrors.length > 0 ? 'error' : null]
    .filter(Boolean)
    .map((suffix) => `${ids.text}-${suffix}`)
    .join(' ')

  // The two panels share the rows of one grid (CSS subgrid on large screens): title, box and footer, so
  // the text box and the token box start and end at the same height. Help texts live in the footers, below
  // the boxes, so a long legend on one side never leaves empty space above the other box.
  // Each panel must therefore always render exactly these three children, in this order.
  const panelClass = 'grid content-start gap-2 lg:row-span-3 lg:grid-rows-subgrid'
  const boxClass = 'h-72 w-full rounded-md border bg-background p-3 lg:h-96'

  const inputPanel = (
    <div className={panelClass}>
      <label htmlFor={ids.text} className="font-medium">
        {t('input.label')}
      </label>
      <textarea
        id={ids.text}
        value={text}
        onChange={(event) => setText(event.target.value)}
        spellCheck={false}
        aria-invalid={textErrors.length > 0}
        aria-describedby={describedBy}
        className={`${boxClass} resize-none border-input font-mono focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none`}
      />
      <div className="space-y-3">
        {textErrors.length > 0 ? (
          <p id={`${ids.text}-error`} className="text-destructive">
            {textErrors.map(errorMessage).join(' ')}
          </p>
        ) : null}
        <div className="flex flex-wrap items-center justify-between gap-2">
          {/* No aria-live: the length is part of the textarea's description, so it is not announced on every key press. */}
          <p id={`${ids.text}-length`} className="text-muted-foreground">
            {t('input.length', { value: integer(text.length), max: integer(maxTextLength) })}
          </p>
          <div className="flex flex-wrap gap-2">
            <Button type="button" variant="outline" size="sm" className="text-base" onClick={clear}>
              {t('input.clear')}
            </Button>
            {/* aria-disabled instead of disabled keeps the keyboard focus on the button during a run. */}
            <Button
              type="button"
              size="sm"
              className="text-base aria-disabled:cursor-not-allowed aria-disabled:opacity-50 aria-disabled:hover:bg-primary"
              aria-disabled={isRunning}
              onClick={() => void run()}
            >
              {isRunning ? t('input.running') : t('input.run')}
            </Button>
          </div>
        </div>
        {/* Sample buttons are actions that fill the text box, not tabs; they never call the API. */}
        <div role="group" aria-labelledby={ids.samples} className="flex flex-wrap items-center gap-2">
          <span id={ids.samples} className="font-medium">
            {t('input.samples')}:
          </span>
          {samples.map((sample) => (
            <Button
              key={sample.id}
              type="button"
              variant="outline"
              size="sm"
              className="text-base"
              aria-pressed={loadedSample?.id === sample.id}
              onClick={() => setText(sample.text)}
            >
              {t(`samples.${sample.id}`)}
            </Button>
          ))}
        </div>
        {loadedSample ? (
          <p className="text-muted-foreground" data-testid="sample-info">
            {t('input.sampleInfo', { path: loadedSample.path, guidance: t(`input.guidance.${loadedSample.id}`) })}
          </p>
        ) : null}
      </div>
    </div>
  )

  const resultPanel = (
    <div className={panelClass}>
      <h3 id={ids.results} className="font-medium">
        {t('results.heading')}
      </h3>
      <div ref={resultsRef} aria-labelledby={ids.results} role="region" className={`${boxClass} space-y-3 overflow-auto`}>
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
          <TokenList key={runNumber} tokens={current.response.tokens} />
        ) : !isRunning && errors.length === 0 ? (
          <EmptyState message={t('results.empty')} />
        ) : null}
      </div>
      <div className="space-y-2">
        <p className="text-muted-foreground">{t('results.legend')}</p>
        {current ? (
          <>
            <p data-testid="tokenizer-identity">
              {t('results.identity', { tokenizer: current.response.tokenizer, encoding: current.response.encoding })}
            </p>
            {isStale ? (
              <p role="status" className="font-medium" data-testid="stale-note">
                {t('results.stale')}
              </p>
            ) : null}
            {hasPartial ? <p className="text-muted-foreground">{t('results.partialNote')}</p> : null}
            {/* The exact text of the displayed result, when it differs from the text box or cannot be
                rebuilt from the boxes (part-of-a-character tokens). */}
            {isStale || hasPartial ? (
              <div className="space-y-1">
                <p className="font-medium">{t('results.source')}</p>
                <pre
                  className="max-h-32 overflow-auto rounded-md border bg-muted/40 p-2 font-mono break-words whitespace-pre-wrap"
                  data-testid="submitted-text"
                >
                  {current.submittedText}
                </pre>
              </div>
            ) : null}
          </>
        ) : null}
      </div>
    </div>
  )

  const experiment = (
    <div className="space-y-6">
      <div className="grid gap-x-6 gap-y-6 lg:grid-cols-2 lg:grid-rows-[auto_auto_auto] lg:gap-y-2">
        {inputPanel}
        {resultPanel}
      </div>
      {current ? <TokenSummary response={current.response} /> : null}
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

  const paragraphs = (part: 'introduction' | 'usage' | 'conclusion', keys: readonly string[]) => (
    <>
      {keys.map((key) => (
        <p key={key}>
          <Trans t={t} i18nKey={`about.${part}.${key}` as 'about.introduction.p1'} components={emphasis} />
        </p>
      ))}
    </>
  )

  return (
    <LabLayout
      title={t('title')}
      subtitle={t('subtitle')}
      about={{
        introduction: paragraphs('introduction', ['p1', 'p2', 'p3', 'p4']),
        usage: paragraphs('usage', ['p1', 'p2']),
        conclusion: paragraphs('conclusion', ['p1', 'p2', 'p3']),
      }}
      experiment={experiment}
      resultKind="measured"
      underTheHood={underTheHood}
    />
  )
}
