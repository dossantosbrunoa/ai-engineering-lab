import { useEffect, useId, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { LabLayout } from '@/components/lab-layout/LabLayout'
import { EmptyState, ErrorState, LoadingState } from '@/components/lab-layout/LabStates'
import { Button } from '@/components/ui/button'
import { findTextErrors, runTextEmbeddings } from './api'
import { CosineSimilarityFigure, TextToEmbeddingsFigure, VectorSpaceFigure } from './components/AboutFigures'
import { ResultView } from './components/ResultView'
import { useErrorMessage, useLocaleFormat } from './format'
import { findSampleId, initialSampleId, sampleIds, samplesFor, type SampleId } from './samples'
import {
  limits,
  modelName,
  textFields,
  type TextEmbeddingsFailure,
  type TextEmbeddingsRequest,
  type TextEmbeddingsRun,
  type TextField,
} from './types'

// "Under the hood" lists only the backend files: that is where the embeddings are requested and compared.
const sourceFiles = [
  {
    key: 'client',
    path: 'src/backend/AiEngineeringLab.Api/Features/TextEmbeddings/Infrastructure/Ollama/TextEmbeddingsOllamaClient.cs',
    symbol: 'TextEmbeddingsOllamaClient.EmbedAsync',
  },
  {
    key: 'formats',
    path: 'src/backend/AiEngineeringLab.Api/Features/TextEmbeddings/Domain/EmbeddingFormats.cs',
    symbol: 'EmbeddingFormats.SimilarityPrefix',
  },
  {
    key: 'runner',
    path: 'src/backend/AiEngineeringLab.Api/Features/TextEmbeddings/Application/TextEmbeddingsRunner.cs',
    symbol: 'TextEmbeddingsRunner.RunAsync',
  },
  {
    key: 'cosine',
    path: 'src/backend/AiEngineeringLab.Api/Features/TextEmbeddings/Domain/CosineSimilarity.cs',
    symbol: 'CosineSimilarity.Calculate',
  },
  {
    key: 'validator',
    path: 'src/backend/AiEngineeringLab.Api/Features/TextEmbeddings/Application/TextEmbeddingsValidator.cs',
    symbol: 'TextEmbeddingsValidator.Validate',
  },
  {
    key: 'endpoint',
    path: 'src/backend/AiEngineeringLab.Api/Features/TextEmbeddings/Endpoints/TextEmbeddingsEndpoints.cs',
    symbol: 'TextEmbeddingsEndpoints.RunAsync',
  },
] as const

const sameTexts = (a: TextEmbeddingsRequest, b: TextEmbeddingsRequest) => a.textA === b.textA && a.textB === b.textB

export function TextEmbeddingsLabPage() {
  const { t, i18n } = useTranslation('textEmbeddings')
  const { integer } = useLocaleFormat()
  const errorMessage = useErrorMessage()
  const ids = { sample: useId(), textA: useId(), textB: useId() }
  const language = i18n.resolvedLanguage ?? i18n.language

  // All experiment state lives here, so switching language (a re-render) never loses it. The first sample
  // follows the language of the first visit only; a later language switch does not replace the texts.
  const [form, setForm] = useState<TextEmbeddingsRequest>(() => {
    const { textA, textB } = samplesFor(language).find((sample) => sample.id === initialSampleId)!
    return { textA, textB }
  })
  const [isRunning, setIsRunning] = useState(false)
  const [failure, setFailure] = useState<TextEmbeddingsFailure | null>(null)
  // The last successful run, or null. Only another successful run replaces it.
  const [result, setResult] = useState<TextEmbeddingsRun | null>(null)
  // What the live region says. It is filled only when a run succeeds, already translated, so a later language
  // switch does not change it (a change would be announced again). It is emptied when a run starts, when a text
  // changes and when the language changes, because the announcement is no longer news then.
  const [announcement, setAnnouncement] = useState('')

  // The request in progress, or null. Also prevents a second request before the page shows "Comparing…".
  const abortRef = useRef<AbortController | null>(null)
  const nextRunId = useRef(1)
  // The texts as they are now, read when a run ends (the run itself only sees the texts it started with).
  const formRef = useRef(form)

  useEffect(() => () => abortRef.current?.abort(), [])
  // React's pattern for adjusting state when a value changes, without an effect: on a language switch the
  // announcement is emptied before this render is shown.
  const [announcementLanguage, setAnnouncementLanguage] = useState(language)
  if (announcementLanguage !== language) {
    setAnnouncementLanguage(language)
    setAnnouncement('')
  }

  const isStale = result !== null && !sameTexts(result.request, form)
  // Errors about a text disappear once that text changes; the others stay until the next run.
  const isTextField = (field: string | null | undefined): field is TextField => field === 'textA' || field === 'textB'
  const errors = failure
    ? failure.errors.filter((error) => !isTextField(error.field) || failure.request[error.field] === form[error.field])
    : []
  const fieldErrors = (field: TextField) => errors.filter((error) => error.field === field)
  const generalErrors = errors.filter((error) => !isTextField(error.field))
  const selectedSample = findSampleId(language, form) ?? ''

  async function run() {
    if (abortRef.current !== null) return
    const request = form
    setFailure(null)
    setAnnouncement('')

    const clientErrors = findTextErrors(request)
    if (clientErrors.length > 0) {
      setFailure({ request, errors: clientErrors })
      return
    }

    const controller = new AbortController()
    abortRef.current = controller
    setIsRunning(true)

    try {
      const outcome = await runTextEmbeddings(request, controller.signal)
      // Leaving the page aborted this request. An abort while the answer was being read looks like an error,
      // so this check comes before anything changes on the page.
      if (controller.signal.aborted) return
      if (outcome.ok) {
        setResult({ id: nextRunId.current++, request, response: outcome.response })
        // If a text was edited during the run, the result is shown as out of date; announcing it as complete
        // would contradict that note.
        if (sameTexts(formRef.current, request)) setAnnouncement(t('results.announce'))
      } else setFailure({ request, errors: outcome.errors })
    } catch (error) {
      if (!controller.signal.aborted) throw error
    } finally {
      if (abortRef.current === controller) {
        abortRef.current = null
        setIsRunning(false)
      }
    }
  }

  function changeForm(next: TextEmbeddingsRequest) {
    formRef.current = next
    setForm(next)
    setAnnouncement('')
  }

  function loadSample(id: SampleId) {
    const sample = samplesFor(language).find((item) => item.id === id)
    if (sample) changeForm({ textA: sample.textA, textB: sample.textB })
  }

  function renderTextField(field: TextField) {
    const id = ids[field]
    const list = fieldErrors(field)
    const errorId = `${id}-error`
    return (
      <div key={field} className="flex min-w-0 flex-col gap-1.5 lg:flex-auto">
        <label htmlFor={id} className="block font-medium">
          {t(`input.${field}`)}
        </label>
        <textarea
          id={id}
          value={form[field]}
          onChange={(event) => changeForm({ ...form, [field]: event.target.value })}
          rows={3}
          aria-invalid={list.length > 0 || undefined}
          aria-describedby={list.length > 0 ? errorId : undefined}
          className="block w-full resize-y rounded-md lg:flex-auto border border-input bg-background px-3 py-2 text-base shadow-xs focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none aria-invalid:border-destructive"
        />
        <p className="text-muted-foreground">
          {t('input.length', { length: integer(form[field].length), max: integer(limits.maxTextLength) })}
        </p>
        {list.length > 0 ? (
          <p id={errorId} className="text-destructive">
            {list.map(errorMessage).join(' ')}
          </p>
        ) : null}
      </div>
    )
  }

  // Two columns on wide screens: the inputs on the left (Text A, Text B, sample, model, run) and everything the
  // run produces on the right. Both columns take the height of the taller one and line up at the top and the
  // bottom: the text areas grow when the result is taller, and the result spreads out when it is shorter.
  // On narrow screens the right column follows the left one.
  const experiment = (
    <div className="grid gap-6 lg:grid-cols-2 lg:gap-8">
      <div className="flex min-w-0 flex-col gap-5" data-experiment-column="inputs">
        {textFields.map(renderTextField)}

        <div className="space-y-1.5">
          <label htmlFor={ids.sample} className="block font-medium">
            {t('input.sample.label')}
          </label>
          <select
            id={ids.sample}
            value={selectedSample}
            onChange={(event) => {
              if (event.target.value !== '') loadSample(event.target.value as SampleId)
            }}
            className="block w-full rounded-md border border-input bg-background px-3 py-2 text-base focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
          >
            <option value="">{t('input.sample.placeholder')}</option>
            {sampleIds.map((id) => (
              <option key={id} value={id}>
                {t(`samples.${id}`)}
              </option>
            ))}
          </select>
        </div>

        <p>
          {t('input.model')} <code className="font-mono">{modelName}</code>
        </p>

        {/* aria-disabled instead of disabled keeps the keyboard focus on the button during a run. */}
        <Button
          type="button"
          size="sm"
          className="self-start text-base aria-disabled:cursor-not-allowed aria-disabled:opacity-50 aria-disabled:hover:bg-primary"
          aria-disabled={isRunning}
          onClick={() => void run()}
        >
          {isRunning ? t('input.running') : t('input.run')}
        </Button>
      </div>

      <div className="flex min-w-0 flex-col gap-5" data-experiment-column="results">
        {/* Always mounted, so screen readers announce the change when a run completes. */}
        <p className="sr-only" aria-live="polite" data-testid="run-announcement">
          {announcement}
        </p>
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

        {/* While a run is in progress, the loading message takes the place of the result, inside the same box as
            the empty state, so the result (with its title) only appears once it is complete. */}
        {result && !isRunning ? (
          <ResultView key={result.id} run={result} isStale={isStale} />
        ) : (
          <div
            className="flex min-h-32 flex-col items-center justify-center rounded-md border border-dashed border-foreground/30 p-6 text-center lg:flex-1"
            data-result-placeholder=""
          >
            {isRunning ? <LoadingState /> : <EmptyState message={t('results.empty')} />}
          </div>
        )}
      </div>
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
            <p>{t('about.introduction.p1')}</p>
            <p>{t('about.introduction.p2')}</p>
            <TextToEmbeddingsFigure />
            <p>{t('about.introduction.p3')}</p>
            <VectorSpaceFigure />
            <p>{t('about.introduction.p4')}</p>
            <CosineSimilarityFigure />
            <p>{t('about.introduction.p5')}</p>
          </>
        ),
        usage: t('about.usage'),
        conclusion: t('about.conclusion'),
      }}
      experiment={experiment}
      resultKind="measured"
      underTheHood={underTheHood}
    />
  )
}
