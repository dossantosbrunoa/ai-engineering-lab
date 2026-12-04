import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react'
import { Trans, useTranslation } from 'react-i18next'
import { LabLayout } from '@/components/lab-layout/LabLayout'
import { EmptyState, ErrorState, LoadingState } from '@/components/lab-layout/LabStates'
import { Button } from '@/components/ui/button'
import { TooltipProvider } from '@/components/ui/tooltip'
import { findTextErrors, getStatus, prepareDatabase, search, seedBatch } from './api'
import { CollectionSection } from './components/CollectionSection'
import { IndexesSection } from './components/IndexesSection'
import { ExactSearchFigure, HnswFigure, IvfflatFigure } from './components/AboutFigures'
import { ResultTabs } from './components/ResultTabs'
import { SearchSection, type SearchForm } from './components/SearchSection'
import { useErrorMessage } from './format'
import {
  limits,
  methods,
  type ApiError,
  type Method,
  type SearchRequest,
  type SearchResponse,
  type StatusResponse,
} from './types'

// "Under the hood" lists only the backend files: that is where vectors are stored, indexed and searched.
const backend = 'src/backend/AiEngineeringLab.Api/Features/VectorDatabase/'
const sourceFiles = [
  { key: 'migration', path: `${backend}Migrations/20261203215112_InitialVectorDatabase.cs`, symbol: 'InitialVectorDatabase.Up' },
  { key: 'collection', path: `${backend}VectorCollection.cs`, symbol: 'VectorCollection.PrepareAsync, SeedBatchAsync, EmbedQueryAsync' },
  { key: 'corpus', path: `${backend}CorpusReader.cs`, symbol: 'CorpusReader.LoadAsync' },
  { key: 'ollama', path: `${backend}VectorDatabaseOllamaClient.cs`, symbol: 'EmbedDocumentsAsync, EmbedQueryAsync, GetModelDigestAsync, DocumentPrefix, QueryPrefix' },
  { key: 'indexes', path: `${backend}VectorIndexes.cs`, symbol: 'VectorIndexes.CreateIndexSql, EnsureBuiltAsync' },
  { key: 'search', path: `${backend}VectorSearch.cs`, symbol: 'VectorSearch.SearchSql, PlannerSettings, SearchAsync' },
  { key: 'metrics', path: `${backend}SearchMetrics.cs`, symbol: 'SearchMetrics.Recall, HasBoundaryTie, Median; SearchPlanReader.MethodUsed' },
] as const

type Busy = 'prepare' | 'seed' | 'search' | null
type Area = 'status' | 'collection' | 'search'

interface SearchRun {
  /** What was sent, so the result shows the inputs it actually used even after the form changes. */
  request: SearchRequest
  response: SearchResponse
}

const initialForm: SearchForm = { k: 10, choice: 'all', efSearch: limits.defaultEfSearch, probes: limits.defaultProbes }

function requestFor(text: string, form: SearchForm): SearchRequest {
  const chosen: Method[] = form.choice === 'all' ? [...methods] : [form.choice]
  return {
    text,
    k: form.k,
    methods: chosen,
    ...(chosen.includes('hnsw') ? { efSearch: form.efSearch } : {}),
    ...(chosen.includes('ivfflat') ? { probes: form.probes } : {}),
  }
}

export function VectorDatabaseLabPage() {
  const { t, i18n } = useTranslation('vectorDatabase')
  const errorMessage = useErrorMessage()
  const language = i18n.resolvedLanguage ?? i18n.language

  // All experiment state lives here, so switching language (a re-render) never loses it.
  const [status, setStatus] = useState<StatusResponse | null>(null)
  const [checking, setChecking] = useState(true)
  const [busy, setBusy] = useState<Busy>(null)
  const [errors, setErrors] = useState<{ area: Area; list: ApiError[] } | null>(null)
  const [seedProgress, setSeedProgress] = useState<number | null>(null)
  const [cancelRequested, setCancelRequested] = useState(false)
  const cancelRef = useRef(false)
  const [text, setText] = useState('')
  const [textErrors, setTextErrors] = useState<ApiError[]>([])
  const [form, setForm] = useState<SearchForm>(initialForm)
  const [result, setResult] = useState<SearchRun | null>(null)
  // The tab shown when Compare all ran; kept across searches and language switches.
  const [activeMethod, setActiveMethod] = useState<Method>('exact')
  const [announcement, setAnnouncement] = useState('')
  const mounted = useRef(true)

  useEffect(() => {
    mounted.current = true
    return () => {
      mounted.current = false
      cancelRef.current = true
    }
  }, [])

  // The announcement is news only once; it is emptied on a language switch so it is not read again.
  const [announcementLanguage, setAnnouncementLanguage] = useState(language)
  if (announcementLanguage !== language) {
    setAnnouncementLanguage(language)
    setAnnouncement('')
  }

  // Shows a status answer.
  const applyStatus = useCallback((outcome: Awaited<ReturnType<typeof getStatus>>) => {
    if (!mounted.current) return
    setChecking(false)
    if (outcome.ok) setStatus(outcome.response)
    else setErrors({ area: 'status', list: outcome.errors })
  }, [])

  // Reads the status again. "checking" is set by the caller that starts a new check.
  const refresh = useCallback(async () => applyStatus(await getStatus()), [applyStatus])

  // The first check, when the page opens; later checks follow the learner's actions.
  useEffect(() => {
    void getStatus().then(applyStatus)
  }, [applyStatus])

  const targetSize = status?.targetSizes[0] ?? 100

  async function run(kind: Exclude<Busy, null>, area: Area, action: () => Promise<boolean>) {
    if (busy !== null) return
    setBusy(kind)
    setErrors(null)
    try {
      await action()
    } finally {
      if (mounted.current) {
        setBusy(null)
        if (area !== 'search') await refresh()
      }
    }
  }

  const prepare = () =>
    run('prepare', 'collection', async () => {
      const outcome = await prepareDatabase()
      if (!outcome.ok) setErrors({ area: 'collection', list: outcome.errors })
      return outcome.ok
    })

  // One request per batch, so cancelling only stops the next batch: committed batches stay in the database.
  const seed = () =>
    run('seed', 'collection', async () => {
      cancelRef.current = false
      setCancelRequested(false)
      setSeedProgress(status?.seedRecordsInTarget ?? 0)
      let changed = false
      while (!cancelRef.current) {
        const outcome = await seedBatch(targetSize)
        if (!mounted.current) return changed
        if (!outcome.ok) {
          setErrors({ area: 'collection', list: outcome.errors })
          break
        }
        changed ||= outcome.response.inserted > 0
        setSeedProgress(outcome.response.committed)
        if (outcome.response.remaining === 0) break
      }
      setSeedProgress(null)
      setCancelRequested(false)
      return changed
    })

  function cancelSeed() {
    cancelRef.current = true
    setCancelRequested(true)
  }

  // The text is checked here first, with the API's own rules, so an empty text never waits for Ollama.
  const runSearch = () =>
    run('search', 'search', async () => {
      const clientErrors = findTextErrors(text)
      setTextErrors(clientErrors)
      if (clientErrors.length > 0) return false
      const request = requestFor(text, form)
      setAnnouncement('')
      const outcome = await search(request)
      if (!mounted.current) return false
      if (outcome.ok) {
        setResult({ request, response: outcome.response })
        setAnnouncement(t('results.announce'))
      } else {
        setTextErrors(outcome.errors.filter((error) => error.field === 'text'))
        const others = outcome.errors.filter((error) => error.field !== 'text')
        if (others.length > 0) setErrors({ area: 'search', list: others })
      }
      return false
    })

  function changeText(next: string) {
    setText(next)
    setTextErrors([])
  }

  const errorBox = (area: Area): ReactNode =>
    errors?.area === area && errors.list.length > 0 ? (
      <ErrorState
        message={
          <ul className="list-disc pl-5">
            {errors.list.map((error, i) => (
              <li key={`${error.code}-${i}`} data-error-code={error.code}>
                {errorMessage(error)}
              </li>
            ))}
          </ul>
        }
      />
    ) : null

  // A failed search shows its error where the result goes, at the top of the column, instead of an earlier result.
  const searchError = errorBox('search')
  const showResult = result !== null && busy !== 'search' && searchError === null
  const ivfflatIndex = status?.indexes.find((index) => index.method === 'ivfflat')
  const ivfflatLists = ivfflatIndex?.ready ? ivfflatIndex.lists : null

  function dependencyMessage(): ReactNode {
    if (checking && status === null) return <LoadingState />
    if (errors?.area === 'status') return errorBox('status')
    if (!status) return null
    const notes: string[] = []
    if (!status.databaseReachable) notes.push(t('dependencies.databaseUnavailable'))
    if (!status.corpus.available) {
      notes.push(
        status.corpus.errorCode === 'CORPUS_INVALID'
          ? t('dependencies.corpusInvalid', { reason: status.corpus.reason ?? '—' })
          : t('dependencies.corpusMissing'),
      )
    }
    if (notes.length === 0) return null
    return (
      <div role="alert" className="space-y-2 rounded-md border border-destructive/50 p-3" data-testid="dependencies">
        {notes.map((note) => (
          <p key={note}>{note}</p>
        ))}
        <Button
          type="button"
          variant="outline"
          size="sm"
          className="text-base"
          onClick={() => {
            setChecking(true)
            void refresh()
          }}
        >
          {t('dependencies.recheck')}
        </Button>
      </div>
    )
  }

  const ready = status !== null && status.databaseReachable

  const experiment = (
    <TooltipProvider delayDuration={150}>
      <div className="space-y-6">
        {/* Always mounted, so screen readers announce the change when a search completes. */}
        <p className="sr-only" aria-live="polite" data-testid="run-announcement">
          {announcement}
        </p>
        {dependencyMessage()}

        {ready ? (
          <>
            <section className="space-y-3" aria-labelledby="vector-collection">
              <h3 id="vector-collection" className="font-semibold">
                {t('labels.sections.collection')}
              </h3>
              {errorBox('collection')}
              <CollectionSection
                status={status}
                targetSize={targetSize}
                busy={busy}
                seedProgress={seedProgress}
                cancelRequested={cancelRequested}
                onPrepare={() => void prepare()}
                onSeed={() => void seed()}
                onCancelSeed={cancelSeed}
              />
            </section>

            {status.databasePrepared ? (
              <>
                {/* On wide screens, a grid of two columns and two rows: row 1 holds the label of the text field beside the
                    method names (the tabs of Compare all, or the name of the only method); row 2 the text field, settings
                    and Search button beside the selected method's result and the inputs that search used. The left
                    column has a fixed width and its content never changes size, so changing the method moves nothing.
                    On narrow screens everything follows in one column. */}
                <section className="space-y-3" aria-labelledby="vector-search">
                  <h3 id="vector-search" className="font-semibold">
                    {t('labels.sections.search')}
                  </h3>
                  <div className="flex flex-col gap-4 xl:grid xl:grid-cols-[17rem_minmax(0,1fr)] xl:grid-rows-[minmax(2.5rem,auto)_auto] xl:gap-x-8">
                    <SearchSection
                      form={form}
                      onFormChange={setForm}
                      text={text}
                      textErrors={textErrors}
                      onTextChange={changeText}
                      ivfflatLists={ivfflatLists}
                      busy={busy}
                      onSearch={() => void runSearch()}
                    />
                    {/* While a search runs, the loading message takes the place of the result, inside the same box as
                        the empty state, so a result only appears once it is complete. */}
                    {showResult ? (
                      <ResultTabs
                        response={result.response}
                        searchedText={result.request.text}
                        active={activeMethod}
                        onActiveChange={setActiveMethod}
                      />
                    ) : null}
                    {showResult ? null : (
                      <div className="min-w-0 space-y-4 xl:col-start-2 xl:row-start-2" data-results-row="status">
                        {searchError}
                        <div
                          className="flex min-h-32 flex-col items-center justify-center rounded-md border border-dashed border-foreground/30 p-6 text-center"
                          data-result-placeholder=""
                        >
                          {busy === 'search' ? <LoadingState /> : <EmptyState message={t('search.empty')} />}
                        </div>
                      </div>
                    )}
                  </div>
                </section>

                <section className="space-y-3" aria-labelledby="vector-indexes">
                  <h3 id="vector-indexes" className="font-semibold">
                    {t('labels.sections.indexes')}
                  </h3>
                  <p>{t('indexes.help')}</p>
                  <IndexesSection status={status} />
                </section>
              </>
            ) : null}
          </>
        ) : null}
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

  // The bold method names come from the same keys as the method selector (labels.methods.*). Each method's figure
  // goes inside its own bullet.
  const figures = { exact: <ExactSearchFigure />, hnsw: <HnswFigure />, ivfflat: <IvfflatFigure /> } satisfies Record<Method, ReactNode>
  const bullet = (method: Method) => (
    <li key={method} data-about-alternative={method}>
      <strong>{t(`labels.methods.${method}`)}:</strong>{' '}
      <Trans t={t} i18nKey={`about.introduction.${method}`} components={{ b: <strong /> }} />
      {figures[method]}
    </li>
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
            <ul className="list-disc space-y-4 pl-6">{methods.map(bullet)}</ul>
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
