import { useTranslation } from 'react-i18next'
import { Card } from '@/components/ui/card'
import { useLocaleFormat } from '../format'
import type { SearchResponse } from '../types'
import { InfoLabel } from './Common'

/**
 * The collection, the fixed settings and the times of the search shown, in small cards (the style of LAB-001's summary
 * cards), across the whole Experiment card, below the search and its lists. Every value comes from the API response.
 */
type SummaryKey = 'passages' | 'k1' | 'b' | 'candidates' | 'rrfConstant' | 'notInCollection' | 'lexical' | 'embedding' | 'vector' | 'fusion'

export function ResultSummary({ response }: { response: SearchResponse }) {
  const { t } = useTranslation('hybridSearch')
  const { integer, setting, milliseconds } = useLocaleFormat()
  const { settings, timings } = response

  // Each card's label has an information button whose tooltip says what the value is (refinement of 2026-12-10).
  // Only the measured values (the passage count and the times) are highlighted; fixed settings and words use the body size.
  const card = (key: SummaryKey, label: string, value: string, highlighted = false) => (
    <li key={key}>
      <Card className="h-full gap-1 px-4 py-3 shadow-none">
        <span className="text-muted-foreground" data-summary-label={key}>
          <InfoLabel label={label} help={t(`results.summary.help.${key}`)} />
        </span>
        <span className={highlighted ? 'text-2xl font-semibold tabular-nums' : 'font-semibold break-words tabular-nums'} data-summary={key}>
          {value}
        </span>
      </Card>
    </li>
  )

  const collection = [
    card('passages', t('results.summary.passages'), integer(response.passages), true),
    card('k1', t('results.summary.k1'), setting(settings.k1)),
    card('b', t('results.summary.b'), setting(settings.b)),
    card('candidates', t('results.summary.candidates'), integer(settings.candidates)),
    card('rrfConstant', t('results.summary.constant'), integer(settings.rrfConstant)),
  ]
  if (response.lexical.notInCollection.length > 0) {
    collection.push(card('notInCollection', t('results.summary.notInCollection'), response.lexical.notInCollection.join(', ')))
  }
  const times = (['lexical', 'embedding', 'vector', 'fusion'] as const).map((step) =>
    card(step, t(`results.times.${step}`), t('results.times.value', { value: milliseconds(timings[step]) }), true),
  )

  return (
    <div className="space-y-4 border-t pt-4" data-testid="result-summary">
      <div className="space-y-2">
        <h4 className="font-semibold">{t('results.summary.title')}</h4>
        <ul className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-6" data-testid="summary-collection">
          {collection}
        </ul>
      </div>
      <div className="space-y-2">
        <h4 className="font-semibold">
          <InfoLabel label={t('results.summary.times')} help={t('results.metrics.times')} />
        </h4>
        <ul className="grid grid-cols-2 gap-3 lg:grid-cols-4" data-testid="summary-times">
          {times}
        </ul>
      </div>
      <p data-testid="results-attribution">{t('results.attribution')}</p>
      <p className="text-muted-foreground">{t('results.hint')}</p>
    </div>
  )
}
