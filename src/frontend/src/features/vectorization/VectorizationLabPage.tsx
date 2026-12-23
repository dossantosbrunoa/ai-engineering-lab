import { useEffect, useId, useRef, useState } from 'react'
import { Trans, useTranslation } from 'react-i18next'
import { LabLayout } from '@/components/lab-layout/LabLayout'
import { EmptyState, ErrorState, LoadingState } from '@/components/lab-layout/LabStates'
import { Button } from '@/components/ui/button'
import { findDocumentErrors, runVectorization } from './api'
import { documentIndexOf, isErrorCurrent, sameDocuments, sameSettings } from './comparison'
import { AboutFigure } from './components/AboutFigure'
import { DocumentFields } from './components/DocumentFields'
import { OpenTermProvider } from './components/OpenTermProvider'
import { ResultView } from './components/ResultView'
import { TfidfExplanation } from './components/TfidfFormulas'
import { newField, toFields } from './documentFields'
import { useErrorMessage, useLocaleFormat } from './format'
import { initialSample } from './samples'
import {
  ngramSizes,
  strategies,
  type ApiError,
  type NgramSize,
  type Strategy,
  type VectorizationFailure,
  type VectorizationRequest,
  type VectorizationRun,
} from './types'

// "Under the hood" lists only the backend files: that is where the vectors are built.
const sourceFiles = [
  {
    key: 'vectorizer',
    path: 'src/backend/AiEngineeringLab.Api/Features/Vectorization/Domain/TextVectorizer.cs',
    symbol: 'TextVectorizer.ExtractWords, BuildTerms, BuildVocabulary, CountTerms, CalculateIdf, CalculateWeights',
  },
  {
    key: 'runner',
    path: 'src/backend/AiEngineeringLab.Api/Features/Vectorization/Application/VectorizationRunner.cs',
    symbol: 'VectorizationRunner.Run',
  },
  {
    key: 'validator',
    path: 'src/backend/AiEngineeringLab.Api/Features/Vectorization/Application/VectorizationValidator.cs',
    symbol: 'VectorizationValidator.Validate',
  },
  {
    key: 'endpoint',
    path: 'src/backend/AiEngineeringLab.Api/Features/Vectorization/Endpoints/VectorizationEndpoints.cs',
    symbol: 'VectorizationEndpoints.RunAsync',
  },
] as const

// The body size, like the rest of the About text; only the font is different.
const aboutElements = { code: <code className="font-mono" /> }

export function VectorizationLabPage() {
  const { t, i18n } = useTranslation('vectorization')
  const { integer } = useLocaleFormat()
  const errorMessage = useErrorMessage()
  const ids = { strategy: useId(), size: useId() }

  // All experiment state lives here, so switching language (a re-render) never loses it. The first
  // sample follows the language of the first visit only; a later language switch does not replace it.
  const [fields, setFields] = useState(() => toFields(initialSample(i18n.resolvedLanguage ?? i18n.language).documents))
  const [strategy, setStrategy] = useState<Strategy>('bagOfWords')
  // Kept while another strategy is selected; it is only sent for N-grams.
  const [ngramSize, setNgramSize] = useState<NgramSize>(2)
  const [isRunning, setIsRunning] = useState(false)
  const [failure, setFailure] = useState<VectorizationFailure | null>(null)
  // The last successful run, or null. Only another successful run replaces it.
  const [result, setResult] = useState<VectorizationRun | null>(null)

  // The request in progress, or null. Also prevents a second request before the page shows "Running…".
  const abortRef = useRef<AbortController | null>(null)
  const nextRunId = useRef(1)
  const resultsRef = useRef<HTMLDivElement>(null)
  // True when the focused term is about to be replaced by a new result.
  const refocusTable = useRef(false)

  useEffect(() => () => abortRef.current?.abort(), [])

  // A new result replaces the rows of the table. If the keyboard focus was on one of those rows, it moves to
  // the first row of the new table, or to the table area when there are no rows, instead of being lost.
  useEffect(() => {
    if (!refocusTable.current) return
    const region = resultsRef.current?.querySelector<HTMLElement>('[data-table-region]')
    refocusTable.current = false
    const target = region?.querySelector<HTMLElement>('[data-term-button]') ?? region
    target?.focus()
  }, [result])

  // What "Run" would send now. A hidden size is not part of it.
  const form: VectorizationRequest = {
    documents: fields.map((field) => field.text),
    strategy,
    ngramSize: strategy === 'ngrams' ? ngramSize : null,
  }

  const errors = failure ? failure.errors.filter((error) => isErrorCurrent(error, failure.request, form)) : []
  const documentErrors = new Map<number, ApiError[]>()
  for (const error of errors) {
    const index = documentIndexOf(error, failure!.request)
    if (index !== null) documentErrors.set(index, [...(documentErrors.get(index) ?? []), error])
  }
  const fieldErrors = (field: string) => errors.filter((error) => error.field === field)

  const isStale =
    result !== null && !(sameDocuments(result.request.documents, form.documents) && sameSettings(result.request, form))

  async function run() {
    if (abortRef.current !== null) return
    const request = form
    // Errors of the previous run would otherwise stay next to "Loading…" until the answer arrives.
    setFailure(null)

    const clientErrors = findDocumentErrors(request.documents)
    if (clientErrors.length > 0) {
      setFailure({ request, errors: clientErrors })
      return
    }

    const controller = new AbortController()
    abortRef.current = controller
    setIsRunning(true)

    try {
      const outcome = await runVectorization(request, controller.signal)
      // Clear or leaving the page aborted this request. An abort while the answer was being read looks like
      // an error, so this check comes before anything changes on the page.
      if (controller.signal.aborted) return
      if (outcome.ok) {
        refocusTable.current = document.activeElement?.matches('[data-term-button]') ?? false
        setResult({ id: nextRunId.current++, request, response: outcome.response })
      } else {
        setFailure({ request, errors: outcome.errors })
      }
    } catch (error) {
      if (!controller.signal.aborted) throw error
    } finally {
      // After Clear, another request may already be in progress.
      if (abortRef.current === controller) {
        abortRef.current = null
        setIsRunning(false)
      }
    }
  }

  // Keeps the strategy, the size and the last successful result.
  function clear() {
    abortRef.current?.abort()
    abortRef.current = null
    setIsRunning(false)
    setFailure(null)
    setFields([newField('')])
  }

  function renderFieldErrors(field: string, id: string) {
    const list = fieldErrors(field)
    return list.length > 0 ? (
      <p id={id} className="text-destructive">
        {list.map(errorMessage).join(' ')}
      </p>
    ) : null
  }

  const settings = (
    <div className="min-w-0 space-y-4" data-experiment-cell="settings">
      <fieldset aria-describedby={fieldErrors('strategy').length > 0 ? `${ids.strategy}-error` : undefined}>
        <legend className="mb-2 font-medium">{t('config.strategy.legend')}</legend>
        <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
          {strategies.map((option) => (
            <div key={option} className="flex items-center gap-2">
              <input
                type="radio"
                id={`${ids.strategy}-${option}`}
                name={ids.strategy}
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

      {strategy === 'ngrams' ? (
        <fieldset aria-describedby={fieldErrors('ngramSize').length > 0 ? `${ids.size}-error` : undefined}>
          <legend className="mb-2 font-medium">{t('config.size.label')}</legend>
          <div className="flex flex-wrap items-center gap-x-6 gap-y-2">
            {ngramSizes.map((option) => (
              <div key={option} className="flex items-center gap-2">
                <input
                  type="radio"
                  id={`${ids.size}-${option}`}
                  name={ids.size}
                  value={option}
                  checked={ngramSize === option}
                  onChange={() => setNgramSize(option)}
                />
                <label htmlFor={`${ids.size}-${option}`}>{integer(option)}</label>
              </div>
            ))}
          </div>
          {renderFieldErrors('ngramSize', `${ids.size}-error`)}
        </fieldset>
      ) : null}
    </div>
  )

  // Side by side: the settings, the documents and the buttons are on the left, and the result is as tall as all
  // of them together, so its frame ends where the buttons end. The loading and error states are below both
  // columns, where they cannot change that alignment. Their row is not part of grid-rows: an empty row would
  // still add a gap below the buttons. The order here is also the order in one column.
  // The container is the whole experiment. The columns are side by side when it has at least 52rem (832px),
  // because the side menu can make it narrow even on a wide screen.
  const experiment = (
    <OpenTermProvider>
      <div ref={resultsRef} className="@container">
        <div
          className="grid gap-x-6 gap-y-4 @min-[52rem]:grid-cols-[20rem_minmax(0,1fr)] @min-[52rem]:grid-rows-[auto_1fr_auto]"
          data-experiment-grid=""
        >
          {settings}
          <DocumentFields
            fields={fields}
            onChange={setFields}
            onClear={clear}
            documentErrors={documentErrors}
            listErrors={fieldErrors('documents')}
          >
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
          </DocumentFields>

          {isRunning || errors.length > 0 ? (
            <div
              className="min-w-0 space-y-4 @min-[52rem]:col-span-2 @min-[52rem]:row-start-4"
              data-experiment-cell="states"
            >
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
                      {result ? <span className="mt-2 block text-muted-foreground">{t('results.keptPrevious')}</span> : null}
                    </>
                  }
                />
              ) : null}
            </div>
          ) : null}

          <div
            className="flex min-w-0 flex-col @min-[52rem]:col-start-2 @min-[52rem]:row-span-3 @min-[52rem]:row-start-1"
            data-experiment-cell="result"
          >
            {result ? (
              <ResultView run={result} isStale={isStale} />
            ) : (
              <div
                className="flex min-h-48 grow items-center justify-center rounded-md border border-dashed border-foreground/30 p-6 text-center"
                data-result-placeholder=""
              >
                <EmptyState message={t('results.empty')} />
              </div>
            )}
          </div>
        </div>
      </div>
    </OpenTermProvider>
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
            <p>{t('about.introduction.p1')}</p>
            <p>{t('about.introduction.p2')}</p>
            <p>{t('about.introduction.p3')}</p>
            <p>{t('about.introduction.p4')}</p>
            {/* Bold names reuse the Configuration labels so the text and the controls always match. */}
            <ul className="list-disc space-y-6 pl-5">
              {strategies.map((option) => (
                <li key={option} data-strategy={option} className="space-y-2">
                  <p>
                    <strong>{t(`config.strategy.options.${option}.label`)}</strong>:{' '}
                    {t(`about.strategies.${option}.description`)}
                  </p>
                  {option === 'tfidf' ? <TfidfExplanation /> : null}
                  <AboutFigure strategy={option} />
                  <p>
                    {t('figure.advantages')} {t(`about.strategies.${option}.advantages`)}
                  </p>
                  <p>
                    {t('figure.disadvantages')} {t(`about.strategies.${option}.disadvantages`)}
                  </p>
                </li>
              ))}
            </ul>
          </>
        ),
        usage: t('about.usage'),
        conclusion: (
          <>
            <p>
              <Trans t={t} i18nKey="about.conclusion.p1" components={aboutElements} />
            </p>
            <p>{t('about.conclusion.p2')}</p>
            <p>{t('about.conclusion.p3')}</p>
            <p>{t('about.conclusion.p4')}</p>
          </>
        ),
      }}
      experiment={experiment}
      resultKind="measured"
      underTheHood={underTheHood}
    />
  )
}
