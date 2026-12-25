import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react'
import { Trans, useTranslation } from 'react-i18next'
import { LabLayout } from '@/components/lab-layout/LabLayout'
import { EmptyState, ErrorState, LoadingState } from '@/components/lab-layout/LabStates'
import { Button } from '@/components/ui/button'
import { TooltipProvider } from '@/components/ui/tooltip'
import { aboutExamples } from './aboutExamples'
import { cancelSeed as requestSeedCancel, findTextErrors, getSeedProgress, getStatus, prepareDatabase, search, seedPolling, startSeed } from './api'
import { CollectionSection } from './components/CollectionSection'
import { IdfFormula, RrfFormula, WordScoreFormula } from './components/Formulas'
import { ResultSummary } from './components/ResultSummary'
import { ResultTabs } from './components/ResultTabs'
import { RrfFigure } from './components/RrfFigure'
import { SearchSection } from './components/SearchSection'
import { corpusCommands } from './corpusCommands'
import { corpusReasonKey, ollamaMissingCodes, useErrorMessage, useLocaleFormat } from './format'
import { limits, type ApiError, type ExampleSummary, type Method, type SearchRequest, type SearchResponse, type SeedProgress, type StatusResponse } from './types'

// "Under the hood" lists only the backend files: that is where the passages are stored and the searches run.
const backend = 'src/backend/AiEngineeringLab.'
const sourceFiles = [
  { key: 'migration', path: `${backend}Infrastructure/PostgreSql/HybridSearch/Migrations/20261209163842_InitialHybridSearch.cs`, symbol: 'InitialHybridSearch.Up' },
  { key: 'lexical', path: `${backend}Domain/HybridSearch/LexicalSearch.cs`, symbol: 'LexicalSearch.Score, Idf, WordScore' },
  { key: 'fusion', path: `${backend}Domain/HybridSearch/ReciprocalRankFusion.cs`, symbol: 'ReciprocalRankFusion.Fuse, Contribution' },
  { key: 'search', path: `${backend}Application/UseCases/HybridSearch/HybridSearchUseCase.cs`, symbol: 'HybridSearchUseCase.SearchAsync' },
  { key: 'passages', path: `${backend}Infrastructure/PostgreSql/HybridSearch/Repositories/PassagesRepository.cs`, symbol: 'PassagesRepository.LexicalSql, VectorSql, ReadAllAsync, NearestAsync, InsertBatchAsync' },
  { key: 'measures', path: `${backend}Domain/HybridSearch/SearchMeasures.cs`, symbol: 'SearchMeasures.PrecisionAt, RecallAt, ReciprocalRankAt' },
  { key: 'examples', path: `${backend}Infrastructure/Files/Wikipedia/HybridSearch/ExampleSearchesReader.cs`, symbol: 'ExampleSearchesReader.LoadAsync, Parse' },
  { key: 'status', path: `${backend}Application/UseCases/HybridSearch/StatusUseCase.cs`, symbol: 'StatusUseCase.GetAsync, PrepareDatabaseAsync' },
  { key: 'collection', path: `${backend}Application/UseCases/HybridSearch/CollectionService.cs`, symbol: 'CollectionService.GetStoredAsync, GetCompleteAsync, GetUsableExamplesAsync' },
  { key: 'storedCollection', path: `${backend}Domain/HybridSearch/StoredCollection.cs`, symbol: 'StoredCollection.Complete, ComesFromAnotherCorpus, AcceptsModel' },
  { key: 'exampleSet', path: `${backend}Domain/HybridSearch/ExampleSearchSet.cs`, symbol: 'ExampleSearchSet.ProblemWith' },
  { key: 'seedRunner', path: `${backend}Application/UseCases/HybridSearch/SeedUseCase.cs`, symbol: 'SeedUseCase.PrepareAsync, RunAsync' },
  { key: 'seedJob', path: `${backend}Application/UseCases/HybridSearch/SeedJob.cs`, symbol: 'SeedJob.Start, Cancel, Progress' },
  { key: 'corpus', path: `${backend}Infrastructure/Files/Wikipedia/HybridSearch/CorpusReader.cs`, symbol: 'CorpusReader.LoadAsync, Parse' },
  { key: 'ollama', path: `${backend}Infrastructure/Ollama/HybridSearchOllamaClient.cs`, symbol: 'EmbedDocumentsAsync, EmbedQueryAsync, GetModelDigestAsync' },
  { key: 'formats', path: `${backend}Domain/Embeddings/EmbeddingFormats.cs`, symbol: 'EmbeddingFormats.DocumentPrefix, QueryPrefix' },
] as const

type Busy = 'prepare' | 'seed' | 'search' | null

// Search errors that mean the stored collection changed while the page was open (for example after resetting this
// lab's schema): the status is read again, so the Collection section comes back with the error and its action.
const collectionStateCodes = ['DATABASE_NOT_PREPARED', 'COLLECTION_INCOMPLETE', 'CORPUS_MISMATCH', 'CORPUS_MISSING', 'CORPUS_INVALID']
// Shown once, at the top of the Experiment card, when the status says the corpus files are needed.
const corpusCodes = ['CORPUS_MISSING', 'CORPUS_INVALID']
// Out of date when the status read just after them shows a complete collection (a loading finished meanwhile). The
// corpus codes are returned only before any loading, so a complete collection contradicts them too.
const notLoadedCodes = ['DATABASE_NOT_PREPARED', 'COLLECTION_INCOMPLETE', ...corpusCodes]

/**
 * The search appears only when every expected passage is stored, the stored collection does not come from another
 * corpus, no loading runs and the last loading did not stop with an error. The page uses this one rule both to render
 * and to place an error after a search.
 */
function isCollectionDone(status: StatusResponse | null, seed: SeedProgress | null, busy: Busy): boolean {
  if (status === null || !status.databaseReachable || !status.databasePrepared) return false
  const expected = status.collection.expectedCount
  const seedError = seed !== null && !seed.running ? seed.error : null
  return (
    expected !== null &&
    status.collection.storedCount === expected &&
    !status.storedCorpusMismatch &&
    busy !== 'seed' &&
    seedError === null
  )
}
type Area = 'status' | 'collection' | 'search'

interface SearchRun {
  /** What was sent, so the result shows the inputs it actually used even after the form changes. */
  request: SearchRequest
  response: SearchResponse
}

export function HybridSearchLabPage() {
  const { t, i18n } = useTranslation('hybridSearch')
  const errorMessage = useErrorMessage()
  const { twoDecimals, setting } = useLocaleFormat()
  const language = i18n.resolvedLanguage ?? i18n.language

  // All experiment state lives here, so switching language (a re-render) never loses it.
  const [status, setStatus] = useState<StatusResponse | null>(null)
  const [checking, setChecking] = useState(true)
  const [busy, setBusy] = useState<Busy>(null)
  const [errors, setErrors] = useState<{ area: Area; list: ApiError[] } | null>(null)
  const [seed, setSeed] = useState<SeedProgress | null>(null)
  const [text, setText] = useState('')
  const [textErrors, setTextErrors] = useState<ApiError[]>([])
  const [k, setK] = useState<number>(limits.defaultK)
  const [exampleId, setExampleId] = useState<string | null>(null)
  const [result, setResult] = useState<SearchRun | null>(null)
  // The Hybrid tab is selected after the first search; the selected tab is kept across searches and language switches.
  const [activeMethod, setActiveMethod] = useState<Method>('hybrid')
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

  const applyStatus = useCallback((outcome: Awaited<ReturnType<typeof getStatus>>) => {
    if (!mounted.current) return
    setChecking(false)
    if (outcome.ok) {
      setStatus(outcome.response)
      setSeed(outcome.response.seed)
    } else setErrors({ area: 'status', list: outcome.errors })
  }, [])

  const refresh = useCallback(async () => applyStatus(await getStatus()), [applyStatus])

  useEffect(() => {
    void getStatus().then(applyStatus)
  }, [applyStatus])

  // While a loading runs (even one started before this page was opened), the page reads its progress every 2 seconds
  // until it stops; then the status is read again. A failed read is retried at the next tick.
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

  const activeBusy: Busy = busy ?? (seedRunning ? 'seed' : null)
  const seedError = seed !== null && !seed.running ? seed.error : null

  async function run(kind: Exclude<Busy, null>, area: Area, action: () => Promise<void>) {
    if (activeBusy !== null) return
    setBusy(kind)
    setErrors(null)
    try {
      await action()
    } finally {
      if (mounted.current) {
        setBusy(null)
        if (area !== 'search' && kind !== 'seed') await refresh()
      }
    }
  }

  const prepare = () =>
    run('prepare', 'collection', async () => {
      const outcome = await prepareDatabase()
      if (!outcome.ok) setErrors({ area: 'collection', list: outcome.errors })
    })

  const seedCollection = () =>
    run('seed', 'collection', async () => {
      const outcome = await startSeed()
      if (!mounted.current) return
      if (outcome.ok) setSeed(outcome.response)
      else setErrors({ area: 'collection', list: outcome.errors })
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
      if (clientErrors.length > 0) return
      const request: SearchRequest = { text, k }
      setAnnouncement('')
      const outcome = await search(request)
      if (!mounted.current) return
      if (outcome.ok) {
        setResult({ request, response: outcome.response })
        setAnnouncement(t('results.announce'))
      } else {
        setTextErrors(outcome.errors.filter((error) => error.field === 'text'))
        const others = outcome.errors.filter((error) => error.field !== 'text')
        if (others.some((error) => collectionStateCodes.includes(error.code))) {
          // The error is shown where the learner can act on it: in the Collection section when it comes back.
          const next = await getStatus()
          applyStatus(next)
          // When the status itself cannot be read, its own error (already set) is the one to show.
          if (!mounted.current || !next.ok) return
          const seedNow = next.response.seed
          const done = isCollectionDone(next.response, seedNow, seedNow.running ? 'seed' : 'search')
          const corpusShownAbove = !next.response.corpus.available && !done
          const shown = others.filter(
            (error) => !(corpusShownAbove && corpusCodes.includes(error.code)) && !(done && notLoadedCodes.includes(error.code)),
          )
          if (shown.length > 0) setErrors({ area: done ? 'search' : 'collection', list: shown })
          else if (done) setErrors({ area: 'search', list: [{ code: 'COLLECTION_CHANGED', field: null, parameters: null }] })
        } else if (others.length > 0) setErrors({ area: 'search', list: others })
      }
    })

  function changeText(next: string) {
    setText(next)
    setTextErrors([])
  }

  function chooseExample(example: ExampleSummary) {
    setExampleId(example.id)
    changeText(example.text)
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
            {/* Each search runs the three methods together, so without the embedding no list is shown. */}
            {list.some((error) => ollamaMissingCodes.includes(error.code)) ? <li>{t('errors.lexicalNotAlone')}</li> : null}
          </ul>
        }
      />
    ) : null
  const errorBox = (area: Area): ReactNode => (errors?.area === area ? errorList(errors.list) : null)

  const searchError = errorBox('search')
  const showResult = result !== null && activeBusy !== 'search' && searchError === null

  const ready = status !== null && status.databaseReachable
  const collectionDone = isCollectionDone(status, seed, activeBusy)

  // How to generate the missing corpus: the page cannot do it, since the app never downloads data (ADR-007).
  const command = (value: string) => (
    <pre className="mt-1 rounded-md bg-muted p-2 font-mono text-base break-all whitespace-pre-wrap">
      <code>{value}</code>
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
    // A complete collection does not need the corpus files (the search does not read them).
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
            {collectionDone ? null : (
              <section className="space-y-3" aria-labelledby="hybrid-collection" data-section="collection">
                <h3 id="hybrid-collection" className="font-semibold">
                  {t('labels.sections.collection')}
                </h3>
                {errorBox('collection')}
                {errors?.area === 'collection' || seedError === null ? null : <div data-testid="seed-error">{errorList([seedError])}</div>}
                <CollectionSection
                  status={status}
                  seed={seed}
                  busy={activeBusy}
                  onPrepare={() => void prepare()}
                  onSeed={() => void seedCollection()}
                  onCancelSeed={() => void cancelLoading()}
                />
              </section>
            )}

            {collectionDone ? (
              <section className="space-y-3" aria-label={t('labels.sections.search')} data-section="search">
                <div className="flex flex-col gap-4 xl:grid xl:grid-cols-[17rem_minmax(0,1fr)] xl:grid-rows-[minmax(2.5rem,auto)_auto] xl:gap-x-8">
                  <SearchSection
                    text={text}
                    textErrors={textErrors}
                    onTextChange={changeText}
                    examples={status.examples}
                    examplesUnavailable={status.examplesUnavailable}
                    exampleId={exampleId}
                    onExampleChange={chooseExample}
                    k={k}
                    onKChange={setK}
                    busy={activeBusy}
                    onSearch={() => void runSearch()}
                  />
                  {showResult ? (
                    <ResultTabs
                      response={result.response}
                      outdated={result.request.text !== text || result.request.k !== k}
                      active={activeMethod}
                      onActiveChange={setActiveMethod}
                    />
                  ) : (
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
                {/* Below the search and the lists, across the whole card: the collection, settings and times of the
                    search shown, in small cards. */}
                {showResult ? <ResultSummary response={result.response} /> : null}
              </section>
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

  // The About text compares two alternatives: the lexical search and the hybrid search, which combines it with the
  // vector search of LAB-004 (named inside the hybrid bullet). The bold names come from the same keys as the result tabs.
  const { saturation, rrf } = aboutExamples
  const factor = (termFrequency: number) => twoDecimals(saturation.values.find((value) => value.termFrequency === termFrequency)!.factor)
  const prosAndCons = (method: 'lexical' | 'hybrid') => (
    <>
      <p className="mt-2">
        <strong>{t('about.advantages')}</strong> {t(`about.${method}.advantages`)}
      </p>
      <p className="mt-1">
        <strong>{t('about.disadvantages')}</strong> {t(`about.${method}.disadvantages`)}
      </p>
    </>
  )
  const bullets = {
    lexical: (
      <>
        {t('about.lexical.description')}
        <IdfFormula />
        <WordScoreFormula />
        <p>
          {t('about.lexical.explanation', {
            k1: setting(saturation.k1),
            b: setting(saturation.b),
            one: factor(1),
            three: factor(3),
            ten: factor(10),
          })}
        </p>
        {prosAndCons('lexical')}
      </>
    ),
    hybrid: (
      <>
        {t('about.hybrid.description')}
        <RrfFormula constant={rrf.constant} />
        <p>{t('about.hybrid.explanation')}</p>
        <RrfFigure />
        {prosAndCons('hybrid')}
      </>
    ),
  }

  return (
    <LabLayout
      title={t('title')}
      subtitle={t('subtitle')}
      about={{
        introduction: (
          <>
            <p>{t('about.introduction')}</p>
            <ul className="list-disc space-y-4 pl-6">
              {(['lexical', 'hybrid'] as const).map((method) => (
                <li key={method} data-about-alternative={method}>
                  <strong>{t(`labels.methods.${method}`)}:</strong> {bullets[method]}
                </li>
              ))}
            </ul>
          </>
        ),
        usage: t('about.usage'),
        conclusion: (
          <>
            <p>{t('about.conclusion')}</p>
            <p>
              <Trans t={t} i18nKey="about.recap" components={{ b: <strong /> }} />
            </p>
          </>
        ),
      }}
      experiment={experiment}
      resultKind="measured"
      underTheHood={underTheHood}
    />
  )
}
