import { useEffect, useId, useRef, useState } from 'react'
import { Trans, useTranslation } from 'react-i18next'
import { LabLayout } from '@/components/lab-layout/LabLayout'
import { EmptyState, ErrorState } from '@/components/lab-layout/LabStates'
import { Button } from '@/components/ui/button'
import { TooltipProvider } from '@/components/ui/tooltip'
import { buildRequest, runInference, sameRequest } from './api'
import { GreedyFigure, InferencePathFigure, SamplingFigure } from './components/AboutFigures'
import { InfoTip, TraceView } from './components/TraceView'
import { useErrorMessage, useLocaleFormat } from './format'
import {
  defaults,
  examples,
  limits,
  selections,
  temperatures,
  type ApiError,
  type InferenceForm,
  type InferenceRun,
  type Selection,
} from './types'

// "Under the hood" lists only the backend files: that is where the request and the trace are built.
const sourceFiles = [
  {
    key: 'endpoint',
    path: 'src/backend/AiEngineeringLab.Api/Features/LanguageModelInference/Endpoints/LanguageModelInferenceEndpoints.cs',
    symbol: 'LanguageModelInferenceEndpoints.RunAsync',
  },
  {
    key: 'runner',
    path: 'src/backend/AiEngineeringLab.Api/Features/LanguageModelInference/Application/LanguageModelInferenceRunner.cs',
    symbol: 'LanguageModelInferenceRunner.RunAsync',
  },
  {
    key: 'settings',
    path: 'src/backend/AiEngineeringLab.Api/Features/LanguageModelInference/Domain/InferenceSettings.cs',
    symbol: 'InferenceSettings.For',
  },
  {
    key: 'client',
    path: 'src/backend/AiEngineeringLab.Api/Features/LanguageModelInference/Infrastructure/Ollama/LanguageModelInferenceOllamaClient.cs',
    symbol: 'LanguageModelInferenceOllamaClient.BuildRequest, GenerateAsync, ToResult',
  },
  {
    key: 'step',
    path: 'src/backend/AiEngineeringLab.Api/Features/LanguageModelInference/Domain/InferenceStep.cs',
    symbol: 'InferenceStep.From, FindSelectedRank',
  },
  {
    key: 'trace',
    path: 'src/backend/AiEngineeringLab.Api/Features/LanguageModelInference/Domain/InferenceTrace.cs',
    symbol: 'InferenceTrace.StopReason, Warnings',
  },
] as const

const emphasis = { strong: <strong /> }
const fieldClass =
  'block rounded-md border border-input bg-background px-3 py-2 text-base focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none aria-invalid:border-destructive'

/** The fields the API can name in an error; other errors are shown above the result. */
const formFields = ['text', 'seed'] as const
type FormField = (typeof formFields)[number]

interface Failure {
  form: InferenceForm
  errors: ApiError[]
}

export function LanguageModelInferenceLabPage() {
  const { t, i18n } = useTranslation('languageModelInference')
  const { integer, oneDecimal } = useLocaleFormat()
  const errorMessage = useErrorMessage()
  const ids = { text: useId(), temperature: useId(), seed: useId(), maxNewTokens: useId() }
  const language = (i18n.resolvedLanguage ?? i18n.language) === 'pt-BR' ? 'pt-BR' : 'en-US'

  // All experiment state lives here, so switching language (a re-render) never loses it or calls the API.
  const [form, setForm] = useState<InferenceForm>({
    text: '',
    selection: 'greedy',
    temperature: defaults.temperature,
    seed: defaults.seed,
    maxNewTokens: defaults.maxNewTokens,
  })
  const [isRunning, setIsRunning] = useState(false)
  const [failure, setFailure] = useState<Failure | null>(null)
  const [cancelled, setCancelled] = useState(false)
  // The last completed run, or null. Only another completed run replaces it.
  const [result, setResult] = useState<InferenceRun | null>(null)
  // The step shown in the result. It lives here, not in TraceView, so a failed or cancelled run keeps it.
  const [currentStep, setCurrentStep] = useState(0)
  const [announcement, setAnnouncement] = useState('')

  const abortRef = useRef<AbortController | null>(null)
  const runButtonRef = useRef<HTMLButtonElement>(null)
  const nextRunId = useRef(1)

  // Leaving the page aborts the request, which also stops the generation in Ollama.
  useEffect(() => () => abortRef.current?.abort(), [])

  const isStale = result !== null && !sameRequest(form, result.response.input)
  const isFormField = (field: string | null | undefined): field is FormField =>
    (formFields as readonly string[]).includes(field ?? '')
  // An error about a field disappears once that field changes; the others stay until the next run.
  const errors = failure
    ? failure.errors.filter((error) => !isFormField(error.field) || failure.form[error.field] === form[error.field])
    : []
  const fieldErrors = (field: FormField) => errors.filter((error) => error.field === field)
  const generalErrors = errors.filter((error) => !isFormField(error.field))

  async function run() {
    if (abortRef.current !== null) return
    const submitted = form
    setFailure(null)
    setCancelled(false)
    setAnnouncement('')

    const built = buildRequest(submitted)
    if ('errors' in built) {
      setFailure({ form: submitted, errors: built.errors })
      return
    }

    const controller = new AbortController()
    abortRef.current = controller
    setIsRunning(true)
    try {
      const outcome = await runInference(built.request, controller.signal)
      if (controller.signal.aborted) return
      if (outcome.ok) {
        setResult({ id: nextRunId.current++, response: outcome.response })
        setCurrentStep(0)
        setAnnouncement(t('results.announce'))
      } else setFailure({ form: submitted, errors: outcome.errors })
    } catch (error) {
      if (!controller.signal.aborted) throw error
    } finally {
      if (abortRef.current === controller) {
        abortRef.current = null
        setIsRunning(false)
      }
    }
  }

  function cancel() {
    const controller = abortRef.current
    if (controller === null) return
    abortRef.current = null
    controller.abort()
    setIsRunning(false)
    setCancelled(true)
    // The Cancel button disappears, so the keyboard focus moves to Run instead of being lost.
    runButtonRef.current?.focus()
  }

  function change(next: Partial<InferenceForm>) {
    setForm((previous) => ({ ...previous, ...next }))
    setAnnouncement('')
  }

  function fieldError(field: FormField) {
    const list = fieldErrors(field)
    return list.length > 0 ? (
      <p id={`${ids[field]}-error`} className="text-destructive">
        {list.map(errorMessage).join(' ')}
      </p>
    ) : null
  }

  const describedBy = (field: FormField) => (fieldErrors(field).length > 0 ? `${ids[field]}-error` : undefined)
  const sampling = form.selection === 'sampling'

  const experiment = (
    <TooltipProvider delayDuration={150}>
      <div className="grid gap-6 lg:grid-cols-2 lg:gap-8">
        <div className="flex min-w-0 flex-col gap-5" data-experiment-column="inputs">
          <div className="space-y-1.5">
            <label htmlFor={ids.text} className="block font-medium">
              {t('input.text')}
            </label>
            <textarea
              id={ids.text}
              value={form.text}
              onChange={(event) => change({ text: event.target.value })}
              rows={3}
              aria-invalid={fieldErrors('text').length > 0 || undefined}
              aria-describedby={describedBy('text')}
              className={`${fieldClass} w-full resize-y shadow-xs`}
            />
            <p className="text-muted-foreground">
              {t('input.length', { count: integer(form.text.length), max: integer(limits.maxTextLength) })}
            </p>
            {fieldError('text')}
            {/* Right below the input, so the learner sees which value made the result out of date. */}
            {isStale ? (
              <p role="status" className="font-medium" data-testid="stale-note">
                {t('results.stale')}
              </p>
            ) : null}
          </div>

          <div className="space-y-1.5">
            <p className="font-medium" id={`${ids.text}-examples`}>
              {t('input.examples')}
            </p>
            <div className="flex flex-wrap gap-2" role="group" aria-labelledby={`${ids.text}-examples`}>
              {examples[language].map((example) => (
                <Button
                  key={example}
                  type="button"
                  variant="outline"
                  size="sm"
                  className="text-base"
                  onClick={() => change({ text: example })}
                >
                  {example}
                </Button>
              ))}
            </div>
          </div>

          <fieldset className="space-y-1.5">
            <legend className="flex items-center gap-1.5 font-medium">
              {t('input.selection')}
              <InfoTip topic={t('input.fixedOptionsLabel')}>{t('input.fixedOptions')}</InfoTip>
            </legend>
            <div className="flex flex-wrap gap-4">
              {selections.map((selection: Selection) => (
                <label key={selection} className="inline-flex items-center gap-2">
                  <input
                    type="radio"
                    name={`${ids.text}-selection`}
                    value={selection}
                    checked={form.selection === selection}
                    onChange={() => change({ selection })}
                  />
                  {t(`input.${selection}`)}
                </label>
              ))}
            </div>
          </fieldset>

          {/* Temperature and seed belong to sampling only, so they are shown only when it is selected. */}
          {sampling ? (
            <div className="flex flex-wrap gap-4" data-testid="sampling-settings">
              <div className="space-y-1.5">
                <label htmlFor={ids.temperature} className="block font-medium">
                  {t('input.temperature')}
                </label>
                <select
                  id={ids.temperature}
                  value={form.temperature}
                  onChange={(event) => change({ temperature: Number(event.target.value) })}
                  className={fieldClass}
                >
                  {temperatures.map((value) => (
                    <option key={value} value={value}>
                      {oneDecimal(value)}
                    </option>
                  ))}
                </select>
              </div>
              <div className="space-y-1.5">
                <label htmlFor={ids.seed} className="block font-medium">
                  {t('input.seed')}
                </label>
                <input
                  id={ids.seed}
                  type="text"
                  inputMode="numeric"
                  value={form.seed}
                  onChange={(event) => change({ seed: event.target.value })}
                  aria-invalid={fieldErrors('seed').length > 0 || undefined}
                  aria-describedby={describedBy('seed')}
                  className={`${fieldClass} w-40`}
                />
                {fieldError('seed')}
              </div>
            </div>
          ) : null}

          <div className="space-y-1.5">
            <label htmlFor={ids.maxNewTokens} className="block font-medium">
              {t('input.maxNewTokens')}
            </label>
            <select
              id={ids.maxNewTokens}
              value={form.maxNewTokens}
              onChange={(event) => change({ maxNewTokens: Number(event.target.value) })}
              className={fieldClass}
            >
              {Array.from({ length: limits.maxNewTokens - limits.minNewTokens + 1 }, (_, i) => i + limits.minNewTokens).map((value) => (
                <option key={value} value={value}>
                  {integer(value)}
                </option>
              ))}
            </select>
          </div>

          <div className="flex flex-wrap gap-3">
            {/* aria-disabled instead of disabled keeps the keyboard focus on the button during a run. */}
            <Button
              ref={runButtonRef}
              type="button"
              size="sm"
              className="text-base aria-disabled:cursor-not-allowed aria-disabled:opacity-50 aria-disabled:hover:bg-primary"
              aria-disabled={isRunning}
              onClick={() => void run()}
            >
              {t('input.run')}
            </Button>
            {isRunning ? (
              <Button type="button" variant="outline" size="sm" className="text-base" onClick={cancel}>
                {t('input.cancel')}
              </Button>
            ) : null}
          </div>
        </div>

        <div className="flex min-w-0 flex-col gap-5" data-experiment-column="results">
          <p className="sr-only" aria-live="polite" data-testid="run-announcement">
            {announcement}
          </p>
          {isRunning ? (
            <p role="status" aria-live="polite" className="rounded-md border border-dashed border-foreground/30 p-6 text-center">
              {t('input.running')}
            </p>
          ) : result ? (
            <TraceView key={result.id} run={result} current={currentStep} onCurrentChange={setCurrentStep} />
          ) : (
            <div className="flex min-h-32 flex-col items-center justify-center rounded-md border border-dashed border-foreground/30 p-6 text-center">
              <EmptyState message={t('results.empty')} />
            </div>
          )}
          {generalErrors.length > 0 ? (
            <ErrorState
              message={
                <>
                  <ul className="list-disc pl-5">
                    {generalErrors.map((error, i) => (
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
          {cancelled ? (
            <p role="status" className="text-muted-foreground" data-testid="cancelled">
              {t('results.cancelled')} {result ? t('results.keptPrevious') : null}
            </p>
          ) : null}
        </div>
      </div>
    </TooltipProvider>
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
            <InferencePathFigure language={language} />
            <p>{t('about.introduction.p3')}</p>
            <ul className="list-disc space-y-2 pl-6">
              {selections.map((selection) => (
                <li key={selection} data-about-alternative={selection}>
                  <strong>{t(`input.${selection}`)}:</strong>{' '}
                  <span>
                    <Trans t={t} i18nKey={`about.introduction.${selection}`} components={emphasis} />
                  </span>
                  {selection === 'greedy' ? <GreedyFigure language={language} /> : <SamplingFigure language={language} />}
                </li>
              ))}
            </ul>
          </>
        ),
        usage: t('about.usage'),
        conclusion: (
          <>
            <p>{t('about.conclusion.p1')}</p>
            <p>{t('about.conclusion.p2')}</p>
            <p>{t('about.conclusion.p3')}</p>
          </>
        ),
      }}
      experiment={experiment}
      resultKind="measured"
      underTheHood={underTheHood}
    />
  )
}
