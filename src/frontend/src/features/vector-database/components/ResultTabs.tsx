import { Tabs } from 'radix-ui'
import { useTranslation } from 'react-i18next'
import { useLocaleFormat } from '../format'
import type { Method, MethodResult, SearchResponse, SearchResultItem } from '../types'
import { MetricLabel, ResultLink } from './Common'

/**
 * The main visualization: one tab per method that ran, so a single table is shown at a time, with the whole width of
 * the results column. The page places these blocks in the grid it shares with the search settings: the method names
 * (the tabs, or the name of the only method) in row 1, beside the label of the text field; the selected method's
 * table, its measurements and the inputs the search actually used in row 2, beside the text field. Every value comes
 * from the API response and from the request that was sent; the page calculates nothing.
 */
export function ResultTabs({
  response,
  searchedText,
  active,
  onActiveChange,
}: {
  response: SearchResponse
  /** The text that was sent, unchanged; the form may have changed since. */
  searchedText: string
  active: Method
  onActiveChange: (method: Method) => void
}) {
  const { t } = useTranslation('vectorDatabase')
  const { integer } = useLocaleFormat()
  const selected = response.methods.find((method) => method.method === active) ?? response.methods[0]!
  const single = response.methods.length === 1

  const notes = (
    <div className="min-w-0 space-y-1.5 border-t pt-4" data-results-row="notes">
      <p data-testid="searched-inputs">
        {t('results.searchedText')} <span className="font-medium break-words whitespace-pre-wrap">{searchedText}</span>
        {' · '}
        {t('labels.k')}: <span className="font-medium tabular-nums">{integer(response.k)}</span>
        {' · '}
        {t('results.passagesSearched')}: <span className="font-medium tabular-nums">{integer(response.records)}</span>
      </p>
      <p>
        {t('results.profile')} <code className="font-mono break-all">{response.queryProfile}</code>
      </p>
      <p data-testid="results-attribution">{t('results.attribution')}</p>
      <p className="text-muted-foreground">{t('results.hint')}</p>
    </div>
  )

  if (single) {
    return (
      <>
        <div className="flex min-w-0 items-end xl:col-start-2 xl:row-start-1" data-results-row="header">
          <h4 className="font-semibold">{t(`labels.methods.${selected.method}`)}</h4>
        </div>
        <div className="min-w-0 space-y-4 xl:col-start-2 xl:row-start-2" data-results-row="body">
          <MethodPanel method={selected} response={response} />
          {notes}
        </div>
      </>
    )
  }

  // display: contents, so the tab list and the panel are items of the page grid (rows 1 and 2).
  return (
    <Tabs.Root value={selected.method} onValueChange={(value) => onActiveChange(value as Method)} className="contents">
      <div className="flex min-w-0 items-end xl:col-start-2 xl:row-start-1" data-results-row="header">
        <Tabs.List className="flex flex-wrap gap-1 border-b" aria-label={t('results.tabsLabel')}>
          {response.methods.map((method) => (
            <Tabs.Trigger
              key={method.method}
              value={method.method}
              className="-mb-px rounded-t-md border border-transparent px-4 py-1.5 font-semibold text-muted-foreground hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none data-[state=active]:border-border data-[state=active]:border-b-background data-[state=active]:bg-background data-[state=active]:text-foreground"
              data-tab={method.method}
            >
              {t(`labels.methods.${method.method}`)}
            </Tabs.Trigger>
          ))}
        </Tabs.List>
      </div>
      <div className="min-w-0 space-y-4 xl:col-start-2 xl:row-start-2" data-results-row="body">
        {response.methods.map((method) => (
          <Tabs.Content key={method.method} value={method.method} className="focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none">
            <MethodPanel method={method} response={response} />
          </Tabs.Content>
        ))}
        {notes}
      </div>
    </Tabs.Root>
  )
}

function MethodPanel({ method, response }: { method: MethodResult; response: SearchResponse }) {
  const { t } = useTranslation('vectorDatabase')
  const { integer, measured, milliseconds } = useLocaleFormat()
  const isApproximate = method.method !== 'exact'
  // Where the exact search placed each neighbor, for the "In exact search" column of the approximate methods.
  const exactRanks = new Map(response.exactNeighbors.map((neighbor) => [neighbor.id, neighbor.rank]))
  const missed = response.exactNeighbors.filter((neighbor) => method.missedExactIds.includes(neighbor.id))
  const { lists, probes, efSearch } = method.settings
  const checksAll = method.method === 'ivfflat' && lists !== undefined && probes !== undefined && (lists === 1 || probes >= lists)
  const methodName = t(`labels.methods.${method.method}`)

  return (
    <section className="min-w-0 space-y-4" aria-label={methodName} data-method={method.method} data-plan-matches={method.planMatches}>
      <ResultTable
        caption={t('results.tableCaption', { method: methodName })}
        items={method.results}
        testId={`results-${method.method}`}
        firstColumn="rank"
        exactRanks={isApproximate ? exactRanks : null}
      />

      <div className="min-w-0 space-y-2" data-results-row="details">
        <p data-method-used={method.methodUsed}>{t(`results.methodUsed.${method.methodUsed}`)}</p>
        {method.method === 'hnsw' && efSearch !== undefined ? (
          <p data-testid="used-setting-hnsw">
            {t('labels.searchEffort')}: <span className="font-medium tabular-nums">{integer(efSearch)}</span>
          </p>
        ) : null}
        {method.method === 'ivfflat' && probes !== undefined ? (
          <p data-testid="used-setting-ivfflat">
            {t('labels.listsSearched')}: <span className="font-medium tabular-nums">{integer(probes)}</span>
          </p>
        ) : null}
        {method.planMatches ? null : (
          <p role="note" className="font-medium text-destructive" data-testid="plan-mismatch">
            {t('results.planMismatch')}
          </p>
        )}
        {checksAll ? <p className="text-muted-foreground">{t('search.ivfflatChecksAll')}</p> : null}

        <dl className="grid grid-cols-[auto_1fr] items-baseline gap-x-3 gap-y-1">
          <dt>
            <MetricLabel metric="searchTime" />
          </dt>
          <dd className="text-2xl font-semibold tabular-nums" data-testid={`time-${method.method}`}>
            {t('results.units.ms', { value: milliseconds(method.medianMilliseconds) })}
          </dd>
          {isApproximate && method.recall !== null ? (
            <>
              <dt>
                <MetricLabel metric="recall" />
              </dt>
              <dd className="text-2xl font-semibold tabular-nums" data-testid={`recall-${method.method}`}>
                {measured(method.recall)}
              </dd>
            </>
          ) : null}
        </dl>
        {isApproximate && method.boundaryTie ? <p className="text-muted-foreground">{t('results.tie')}</p> : null}
        {method.results.length < response.k ? (
          <p>{t('results.fewer', { count: integer(method.results.length), k: integer(response.k) })}</p>
        ) : null}

        {isApproximate ? (
          missed.length === 0 ? (
            <p className="text-muted-foreground">{t('results.noneMissed')}</p>
          ) : (
            <div className="space-y-1" data-testid={`missed-${method.method}`}>
              <p className="font-medium">{t('results.missed')}</p>
              <ResultTable
                caption={t('results.missedCaption', { method: methodName })}
                items={missed}
                testId={`missed-table-${method.method}`}
                firstColumn="exactRank"
                exactRanks={null}
              />
            </div>
          )
        ) : null}
      </div>
    </section>
  )
}

/**
 * A table of passages. The first column is the position in this method's list, or, for the missed exact neighbors,
 * the position in the exact search. With exactRanks, a last column shows where the exact search placed each passage.
 * The headers are short; the full names are their accessible names and tooltips.
 */
function ResultTable({
  caption,
  items,
  testId,
  firstColumn,
  exactRanks,
}: {
  caption: string
  items: SearchResultItem[]
  testId: string
  firstColumn: 'rank' | 'exactRank'
  exactRanks: Map<number, number> | null
}) {
  const { t } = useTranslation('vectorDatabase')
  const { integer, measured } = useLocaleFormat()
  const header = 'px-2 py-1.5 text-left align-bottom font-semibold whitespace-nowrap'
  const cell = 'px-2 py-1.5 align-top'

  return (
    <div className="overflow-x-auto">
      <table className="w-full border-collapse" data-testid={testId}>
        <caption className="sr-only">{caption}</caption>
        <thead>
          <tr className="border-b">
            {firstColumn === 'rank' ? (
              <th scope="col" className={header} aria-label={t('results.columns.rank')}>
                {t('results.columns.rankShort')}
              </th>
            ) : (
              <th scope="col" className={header}>
                <MetricLabel metric="exactRank" short />
              </th>
            )}
            <th scope="col" className={header}>
              {t('results.columns.article')}
            </th>
            <th scope="col" className={`${header} text-right`}>
              <MetricLabel metric="distance" short />
            </th>
            {exactRanks ? (
              <th scope="col" className={`${header} text-right`}>
                <MetricLabel metric="exactRank" short />
              </th>
            ) : null}
          </tr>
        </thead>
        <tbody>
          {items.map((item) => {
            const exactRank = exactRanks?.get(item.id)
            return (
              <tr key={item.id} className="border-b last:border-b-0" data-record-id={item.id}>
                <td className={`${cell} w-16 tabular-nums`}>{integer(item.rank)}</td>
                <td className={`${cell} break-words`}>
                  <ResultLink item={item} />
                </td>
                <td className={`${cell} text-right whitespace-nowrap tabular-nums`} data-distance="">
                  {measured(item.distance)}
                </td>
                {exactRanks ? (
                  <td className={`${cell} text-right whitespace-nowrap tabular-nums`} data-exact-rank={exactRank ?? ''}>
                    {exactRank === undefined ? (
                      <>
                        <span aria-hidden="true">—</span>
                        <span className="sr-only">{t('results.details.notInExact')}</span>
                      </>
                    ) : (
                      integer(exactRank)
                    )}
                  </td>
                ) : null}
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}
