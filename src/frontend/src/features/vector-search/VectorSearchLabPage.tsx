import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react'
import { Trans, useTranslation } from 'react-i18next'
import { LabLayout } from '@/components/lab-layout/LabLayout'
import { EmptyState, ErrorState, LoadingState } from '@/components/lab-layout/LabStates'
import { Button } from '@/components/ui/button'
import { TooltipProvider } from '@/components/ui/tooltip'
import { cancelSeed as requestSeedCancel, findTextErrors, getSeedProgress, getStatus, prepareDatabase, search, seedPolling, startSeed } from './api'
import { CollectionSection } from './components/CollectionSection'
import { corpusCommands } from './corpusCommands'
import { IndexesSection } from './components/IndexesSection'
import { ExactSearchFigure, HnswFigure, IvfflatFigure } from './components/AboutFigures'
import { ResultTabs } from './components/ResultTabs'
import { SearchSection, type SearchForm } from './components/SearchSection'
import { corpusReasonKey, useErrorMessage } from './format'
import {
  limits,
  methods,
  type ApiError,
  type Method,
  type SearchRequest,
  type SearchResponse,
  type SeedProgress,
  type StatusResponse,
} from './types'

// "Under the hood" lists only the backend files: that is where vectors are stored, indexed and searched.
const backend = 'src/backend/AiEngineeringLab.'
const sourceFiles = [
  { key: 'migration', path: `${backend}Infrastructure/PostgreSql/VectorSearch/Migrations/20261203215112_InitialVectorSearch.cs`, symbol: 'InitialVectorSearch.Up' },
  { key: 'status', path: `${backend}Application/UseCases/VectorSearch/StatusUseCase.cs`, symbol: 'StatusUseCase.GetAsync, PrepareDatabaseAsync' },
  { key: 'seedRunner', path: `${backend}Application/UseCases/VectorSearch/SeedUseCase.cs`, symbol: 'SeedUseCase.PrepareAsync, RunAsync' },
  { key: 'records', path: `${backend}Infrastructure/PostgreSql/VectorSearch/Repositories/VectorRecordsRepository.cs`, symbol: 'VectorRecordsRepository.InsertBatchAsync, SearchSql, PlannerSettings, SearchAsync' },
  { key: 'seedJob', path: `${backend}Application/UseCases/VectorSearch/SeedJob.cs`, symbol: 'SeedJob.Start, Cancel, Progress' },
  { key: 'corpus', path: `${backend}Infrastructure/Files/Wikipedia/VectorSearch/CorpusReader.cs`, symbol: 'CorpusReader.LoadAsync' },
  { key: 'ollama', path: `${backend}Infrastructure/Ollama/VectorSearchOllamaClient.cs`, symbol: 'EmbedDocumentsAsync, EmbedQueryAsync, GetModelDigestAsync' },
  { key: 'formats', path: `${backend}Domain/Embeddings/EmbeddingFormats.cs`, symbol: 'EmbeddingFormats.DocumentPrefix, QueryPrefix' },
  { key: 'indexes', path: `${backend}Application/UseCases/VectorSearch/VectorIndexService.cs`, symbol: 'VectorIndexService.BuildPendingAsync, GetStatusAsync' },
  { key: 'vectorIndex', path: `${backend}Domain/VectorSearch/VectorIndex.cs`, symbol: 'VectorIndex.For, IvfflatListsFor, IsCurrent' },
  { key: 'indexBuilds', path: `${backend}Infrastructure/PostgreSql/VectorSearch/Repositories/VectorIndexBuildsRepository.cs`, symbol: 'VectorIndexBuildsRepository.CreateIndexSql, BuildAsync, DropAllAsync' },
  { key: 'search', path: `${backend}Application/UseCases/VectorSearch/VectorSearchUseCase.cs`, symbol: 'VectorSearchUseCase.SearchAsync' },
  { key: 'plan', path: `${backend}Infrastructure/PostgreSql/VectorSearch/SearchPlanReader.cs`, symbol: 'SearchPlanReader.MethodUsed' },
  { key: 'metrics', path: `${backend}Domain/VectorSearch/SearchRun.cs`, symbol: 'SearchRun.Recall, HasBoundaryTie, Median' },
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

export function VectorSearchLabPage() {
  const { t, i18n } = useTranslation('vectorSearch')
  const errorMessage = useErrorMessage()
  const language = i18n.resolvedLanguage ?? i18n.language

  // All experiment state lives here, so switching language (a re-render) never loses it.
  const [status, setStatus] = useState<StatusResponse | null>(null)
  const [checking, setChecking] = useState(true)
  const [busy, setBusy] = useState<Busy>(null)
  const [errors, setErrors] = useState<{ area: Area; list: ApiError[] } | null>(null)
  // The background loading as last read from the API (with the status, or by following a running loading).
  const [seed, setSeed] = useState<SeedProgress | null>(null)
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
    if (outcome.ok) {
      setStatus(outcome.response)
      setSeed(outcome.response.seed)
    } else setErrors({ area: 'status', list: outcome.errors })
  }, [])

  // Reads the status again. "checking" is set by the caller that starts a new check.
  const refresh = useCallback(async () => applyStatus(await getStatus()), [applyStatus])

  // The first check, when the page opens; later checks follow the learner's actions.
  useEffect(() => {
    void getStatus().then(applyStatus)
  }, [applyStatus])

  // While a loading runs (even one started before this page was opened), the page follows it: it reads the progress
  // again after a short wait, each time a new answer arrives, until the loading stops. Then the status is read again.
  // A failed read is retried at the next tick; the loading itself goes on in the API.
  const seedRunning = seed?.running === true
  useEffect(() => {
    if (!seedRunning) return
    let active = true
    const timer = setTimeout(() => {
      void getSeedProgress().then((outcome) => {
        if (!active || !mounted.current) return
        if (!outcome.ok) {
          setSeed((previous) => (previous === null ? previous : { ...previous }))
          return
        }
        setSeed(outcome.response)
        if (!outcome.response.running) void refresh()
      })
    }, seedPolling.intervalMs)
    return () => {
      active = false
      clearTimeout(timer)
    }
  }, [seedRunning, seed, refresh])

  // While the loading runs, searches and the other actions wait: the API refuses them until it ends.
  const activeBusy: Busy = busy ?? (seedRunning ? 'seed' : null)
  // The error that stopped the last loading, kept by the API until the next start.
  const seedError = seed !== null && !seed.running ? seed.error : null

  // There is no size to choose: the loading stores every passage of the corpus. A running loading keeps its own
  // target. Without a usable corpus, the stored passages are the whole collection.
  const targetSize =
    seedRunning && seed.targetSize !== null
      ? seed.targetSize
      : status?.corpus.available
        ? status.corpus.count
        : (status?.seedRecords ?? 0)

  async function run(kind: Exclude<Busy, null>, area: Area, action: () => Promise<boolean>) {
    if (activeBusy !== null) return
    setBusy(kind)
    setErrors(null)
    try {
      await action()
    } finally {
      if (mounted.current) {
        setBusy(null)
        // A started loading is followed instead: the status is read again when it stops.
        if (area !== 'search' && kind !== 'seed') await refresh()
      }
    }
  }

  const prepare = () =>
    run('prepare', 'collection', async () => {
      const outcome = await prepareDatabase()
      if (!outcome.ok) setErrors({ area: 'collection', list: outcome.errors })
      return outcome.ok
    })

  // Starts the background loading; the page then follows it (see above). The passages and indexes it finishes stay
  // in the database whatever happens to this page.
  const seedCollection = () =>
    run('seed', 'collection', async () => {
      const outcome = await startSeed()
      if (!mounted.current) return false
      if (!outcome.ok) {
        setErrors({ area: 'collection', list: outcome.errors })
        return false
      }
      setSeed(outcome.response)
      return true
    })

  async function cancelLoading() {
    setSeed((previous) => (previous === null ? previous : { ...previous, cancelRequested: true }))
    const outcome = await requestSeedCancel()
    if (outcome.ok && mounted.current) setSeed(outcome.response)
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

  const errorList = (list: ApiError[]): ReactNode =>
    list.length > 0 ? (
      <ErrorState
        message={
          <ul className="list-disc pl-5">
            {list.map((error, i) => (
              <li key={`${error.code}-${i}`} data-error-code={error.code}>
                {errorMessage(error)}
              </li>
            ))}
          </ul>
        }
      />
    ) : null
  const errorBox = (area: Area): ReactNode => (errors?.area === area ? errorList(errors.list) : null)

  // A failed search shows its error where the result goes, at the top of the column, instead of an earlier result.
  const searchError = errorBox('search')
  const showResult = result !== null && activeBusy !== 'search' && searchError === null
  const ivfflatIndex = status?.indexes.find((index) => index.method === 'ivfflat')
  const ivfflatLists = ivfflatIndex?.ready ? ivfflatIndex.lists : null

  // How to generate the missing corpus: the page cannot do it, since the app never downloads data (ADR-007).
  const command = (text: string) => (
    <pre className="mt-1 rounded-md bg-muted p-2 font-mono text-base break-all whitespace-pre-wrap">
      <code>{text}</code>
    </pre>
  )
  const corpusSteps = (
    <div className="space-y-2" data-testid="corpus-steps">
      <p className="font-medium">{t('dependencies.corpusSteps.title')}</p>
      <ol className="list-decimal space-y-2 pl-6">
        <li>{t('dependencies.corpusSteps.node')}</li>
        <li>
          {t('dependencies.corpusSteps.install')}
          {command(corpusCommands.install)}
        </li>
        <li>
          {t('dependencies.corpusSteps.generate')}
          {command(corpusCommands.generate)}
        </li>
        <li>{t('dependencies.corpusSteps.done')}</li>
      </ol>
    </div>
  )

  function dependencyMessage(): ReactNode {
    if (checking && status === null) return <LoadingState />
    if (errors?.area === 'status') return errorBox('status')
    if (!status) return null
    const notes: string[] = []
    if (!status.databaseReachable) notes.push(t('dependencies.databaseUnavailable'))
    // A collection that is complete does not need the corpus (the search does not read it), so nothing is asked.
    const corpusNeeded = !status.corpus.available && !collectionDone
    if (corpusNeeded) {
      const reasonKey = corpusReasonKey(status.corpus.reason)
      notes.push(
        status.corpus.errorCode === 'CORPUS_INVALID'
          ? t('dependencies.corpusInvalid', { reason: reasonKey ? t(reasonKey) : (status.corpus.reason ?? '—') })
          : t('dependencies.corpusMissing'),
      )
    }
    if (notes.length === 0) return null
    return (
      <div role="alert" className="space-y-2 rounded-md border border-destructive/50 p-3" data-testid="dependencies">
        {notes.map((note) => (
          <p key={note}>{note}</p>
        ))}
        {corpusNeeded ? corpusSteps : null}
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
  // The search appears only once a loading is complete: no loading runs, no stored passage comes from another corpus,
  // every passage of the corpus is stored (or, without a usable corpus, some passages are stored) and both indexes are
  // ready, which the loading builds only after its last passage. While the collection is partial (a cancelled or failed
  // loading, or one that is still running), it is hidden; its text, settings and last result stay in this page's state.
  const searchReady =
    ready &&
    status.databasePrepared &&
    !status.storedCorpusMismatch &&
    (status.corpus.available
      ? status.corpus.count > 0 && status.seedRecordsInTarget >= status.corpus.count
      : status.seedRecordsInTarget > 0) &&
    status.indexes.length > 0 &&
    status.indexes.every((index) => index.ready) &&
    activeBusy !== 'seed'
  // Once the collection is complete, there is nothing left to do in the Collection section.
  const collectionDone = searchReady && seedError === null && errors?.area !== 'collection'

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
            {/* Once every passage is loaded and both indexes are built, there is nothing left to do here: the section
                and the Search heading, which only separated the search from it, are not shown. */}
            {collectionDone ? null : (
              <section className="space-y-3" aria-labelledby="vector-collection" data-section="collection">
                <h3 id="vector-collection" className="font-semibold">
                  {t('labels.sections.collection')}
                </h3>
                {errorBox('collection')}
                {errors?.area === 'collection' || seedError === null ? null : (
                  <div data-testid="seed-error">{errorList([seedError])}</div>
                )}
                <CollectionSection
                  status={status}
                  targetSize={targetSize}
                  seed={seed}
                  busy={activeBusy}
                  onPrepare={() => void prepare()}
                  onSeed={() => void seedCollection()}
                  onCancelSeed={() => void cancelLoading()}
                />
              </section>
            )}

            {status.databasePrepared ? (
              <>
                {/* On wide screens, a grid of two columns and two rows: row 1 holds the label of the text field beside the
                    method names (the tabs of Compare all, or the name of the only method); row 2 the text field, settings
                    and Search button beside the selected method's result and the inputs that search used. The left
                    column has a fixed width and its content never changes size, so changing the method moves nothing.
                    On narrow screens everything follows in one column. */}
                {searchReady ? (
                  <section className="space-y-3" aria-label={t('labels.sections.search')} data-section="search">
                    {collectionDone ? null : <h3 className="font-semibold">{t('labels.sections.search')}</h3>}
                    <div className="flex flex-col gap-4 xl:grid xl:grid-cols-[17rem_minmax(0,1fr)] xl:grid-rows-[minmax(2.5rem,auto)_auto] xl:gap-x-8">
                      <SearchSection
                        form={form}
                        onFormChange={setForm}
                        text={text}
                        textErrors={textErrors}
                        onTextChange={changeText}
                        ivfflatLists={ivfflatLists}
                        busy={activeBusy}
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
                            {activeBusy === 'search' ? <LoadingState /> : <EmptyState message={t('search.empty')} />}
                          </div>
                        </div>
                      )}
                    </div>
                  </section>
                ) : null}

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
