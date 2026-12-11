import { Tabs } from 'radix-ui'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { useLocaleFormat } from '../format'
import { methods, type AnyResult, type HybridResult, type LexicalResult, type Method, type SearchResponse, type VectorResult } from '../types'
import { InfoLabel, ResultLink } from './Common'

const cell = 'px-2 py-1.5 align-top'
const head = `${cell} text-left font-semibold`

/**
 * The main visualization: one tab per method, in the About text's order, so one list is shown at a time with the whole
 * width of the results column. Below the tabs: the measures (judged examples only). The collection, settings and times
 * are in ResultSummary, below the whole search. Every value comes from the API response; the page calculates nothing,
 * and never compares or combines the scores of different methods.
 */
export function ResultTabs({
  response,
  outdated,
  active,
  onActiveChange,
}: {
  response: SearchResponse
  /** True when the text or K in the form differ from the ones this search used. */
  outdated: boolean
  active: Method
  onActiveChange: (method: Method) => void
}) {
  const { t } = useTranslation('hybridSearch')

  return (
    <Tabs.Root value={active} onValueChange={(value) => onActiveChange(value as Method)} className="contents">
      <div className="flex min-w-0 items-end xl:col-start-2 xl:row-start-1" data-results-row="header">
        <Tabs.List className="flex flex-wrap gap-1 border-b" aria-label={t('results.tabsLabel')}>
          {methods.map((method) => (
            <Tabs.Trigger
              key={method}
              value={method}
              className="-mb-px rounded-t-md border border-transparent px-4 py-1.5 font-semibold text-muted-foreground hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none data-[state=active]:border-border data-[state=active]:border-b-background data-[state=active]:bg-background data-[state=active]:text-foreground"
              data-tab={method}
            >
              {t(`labels.methods.${method}`)}
            </Tabs.Trigger>
          ))}
        </Tabs.List>
      </div>
      <div className="min-w-0 space-y-4 xl:col-start-2 xl:row-start-2" data-results-row="body">
        {outdated ? (
          <p className="rounded-md border border-dashed px-3 py-2" role="status" data-testid="outdated">
            {t('results.outdated')}
          </p>
        ) : null}
        {methods.map((method) => (
          <Tabs.Content key={method} value={method} className="focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none">
            <MethodTable method={method} response={response} />
          </Tabs.Content>
        ))}

        {response.evaluation ? <Measures response={response} /> : null}

      </div>
    </Tabs.Root>
  )
}

function MethodTable({ method, response }: { method: Method; response: SearchResponse }) {
  const { t } = useTranslation('hybridSearch')
  const { integer, measured } = useLocaleFormat()
  const judgments = response.evaluation ? new Map(response.evaluation.judgments.map((judgment) => [judgment.sourceId, judgment.grade])) : null
  const methodName = t(`labels.methods.${method}`)
  const rank = (value: number | null) =>
    value === null ? (
      <span aria-label={t('results.notAmong20')} title={t('results.notAmong20')}>
        —
      </span>
    ) : (
      integer(value)
    )

  const columns: { key: string; label: ReactNode; value: (item: AnyResult) => ReactNode }[] =
    method === 'lexical'
      ? [{ key: 'bm25', label: <InfoLabel label={t('results.columns.bm25')} help={t('results.metrics.bm25')} />, value: (item) => measured((item as LexicalResult).score) }]
      : method === 'vector'
        ? [{ key: 'distance', label: <InfoLabel label={t('results.columns.distance')} help={t('results.metrics.distance')} />, value: (item) => measured((item as VectorResult).distance) }]
        : [
            { key: 'rrf', label: <InfoLabel label={t('results.columns.rrf')} help={t('results.metrics.rrf')} />, value: (item) => measured((item as HybridResult).rrfScore) },
            { key: 'inLexical', label: <InfoLabel label={t('results.columns.inLexical')} help={t('results.metrics.rank')} />, value: (item) => rank((item as HybridResult).lexicalRank) },
            { key: 'inVector', label: <InfoLabel label={t('results.columns.inVector')} help={t('results.metrics.rank')} />, value: (item) => rank((item as HybridResult).vectorRank) },
          ]
  const items: AnyResult[] = response[method].results

  return (
    <section className="min-w-0 space-y-3" aria-label={methodName} data-method={method}>
      <div className="overflow-x-auto">
        <table className="w-full border-collapse" data-testid={`results-${method}`}>
          <caption className="sr-only">{t('results.tableCaption', { method: methodName })}</caption>
          <thead>
            <tr className="border-b">
              <th scope="col" className={head}>
                {t('results.columns.position')}
              </th>
              <th scope="col" className={head}>
                {t('results.columns.article')}
              </th>
              {columns.map((column) => (
                <th key={column.key} scope="col" className={head}>
                  {column.label}
                </th>
              ))}
              {judgments ? (
                <th scope="col" className={head}>
                  <InfoLabel label={t('results.columns.judgment')} help={t('results.metrics.judgment')} />
                </th>
              ) : null}
            </tr>
          </thead>
          <tbody>
            {items.map((item) => {
              const grade = judgments?.get(item.sourceId)
              return (
                <tr key={item.id} className="border-b last:border-b-0" data-source-id={item.sourceId}>
                  <td className={`${cell} tabular-nums`}>{integer(item.rank)}</td>
                  <td className={cell}>
                    <ResultLink item={item} matchedWords={method === 'lexical' ? (item as LexicalResult).matchedWords : undefined} />
                  </td>
                  {columns.map((column) => (
                    <td key={column.key} className={`${cell} tabular-nums`}>
                      {column.value(item)}
                    </td>
                  ))}
                  {judgments ? (
                    <td className={cell} data-grade={grade ?? 0}>
                      {grade === 2 ? t('results.judgments.relevant') : grade === 1 ? t('results.judgments.partial') : ''}
                    </td>
                  ) : null}
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>
      {method === 'lexical' ? <LexicalNote response={response} /> : null}
    </section>
  )
}

/** Explains a lexical list shorter than K: no words to compare, no passage with them, or only a few passages. */
function LexicalNote({ response }: { response: SearchResponse }) {
  const { t } = useTranslation('hybridSearch')
  const count = response.lexical.results.length
  if (count >= response.k) return null
  const text =
    response.lexical.searchWords.length === 0
      ? t('results.lexicalNoWords')
      : count === 0
        ? t('results.lexicalNoMatch')
        : t('results.lexicalNote', { count })
  return <p data-testid="lexical-note">{text}</p>
}

/** The three measures of each method for an unedited judged example: never averaged, never highlighted. */
function Measures({ response }: { response: SearchResponse }) {
  const { t } = useTranslation('hybridSearch')
  const { measured } = useLocaleFormat()
  const evaluation = response.evaluation!
  const noRelevant = !evaluation.judgments.some((judgment) => judgment.grade === 2)
  const value = (number: number | null) => (number === null ? t('results.measures.notApplicable') : measured(number))

  return (
    <div className="space-y-2" data-testid="measures">
      {noRelevant ? <p>{t('results.measures.noRelevant')}</p> : null}
      <div className="overflow-x-auto">
        <table className="w-full border-collapse">
          <caption className="caption-bottom pt-2 text-left text-muted-foreground">{t('results.measures.caption')}</caption>
          <thead>
            <tr className="border-b">
              <th scope="col" className={head}>
                {t('results.measures.method')}
              </th>
              <th scope="col" className={head}>
                <InfoLabel label={t('results.measures.precision')} help={t('results.metrics.precision')} />
              </th>
              <th scope="col" className={head}>
                <InfoLabel label={t('results.measures.recall')} help={t('results.metrics.recall')} />
              </th>
              <th scope="col" className={head}>
                <InfoLabel label={t('results.measures.reciprocalRank')} help={t('results.metrics.reciprocalRank')} />
              </th>
            </tr>
          </thead>
          <tbody>
            {evaluation.measures.map((measure) => (
              <tr key={measure.method} className="border-b last:border-b-0" data-measure={measure.method}>
                <th scope="row" className={`${cell} text-left font-normal`}>
                  {t(`labels.methods.${measure.method}`)}
                </th>
                <td className={`${cell} tabular-nums`}>{measured(measure.precision)}</td>
                <td className={`${cell} tabular-nums`}>{value(measure.recall)}</td>
                <td className={`${cell} tabular-nums`}>{value(measure.reciprocalRank)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  )
}
