import { useTranslation } from 'react-i18next'
import { useLocaleFormat } from '../format'
import { indexedMethods, type StatusResponse } from '../types'
import { MetricLabel } from './Common'

/**
 * The state of both indexes, their fixed settings and their measurements. There are no build buttons: the background
 * loading builds both indexes when the sample passages finish loading (VectorIndexService.BuildPendingAsync).
 */
export function IndexesSection({ status }: { status: StatusResponse }) {
  const { t } = useTranslation('vectorSearch')
  const { integer, kilobytes, milliseconds } = useLocaleFormat()

  return (
    <div className="grid gap-4 md:grid-cols-2">
      {indexedMethods.map((method) => {
        const index = status.indexes.find((item) => item.method === method)
        return (
          <section key={method} className="space-y-2 rounded-md border p-3" data-index={method} data-ready={index?.ready ?? false}>
            <h4 className="font-semibold">{t(`labels.methods.${method}`)}</h4>
            {index?.ready ? (
              <>
                <p>
                  {t('indexes.ready')}{' '}
                  {method === 'hnsw'
                    ? t('indexes.settingsHnsw', { m: integer(index.m ?? 0), efConstruction: integer(index.efConstruction ?? 0) })
                    : t('indexes.settingsIvfflat', { lists: integer(index.lists ?? 0) })}{' '}
                  {index.recordCountAtBuild === null ? null : t('indexes.builtWith', { count: integer(index.recordCountAtBuild) })}
                </p>
                <dl className="grid grid-cols-[auto_1fr] gap-x-3 gap-y-1">
                  <dt>
                    <MetricLabel metric="indexSize" />
                  </dt>
                  <dd className="tabular-nums" data-testid={`size-${method}`}>
                    {index.sizeBytes === null ? '—' : t('results.units.kb', { value: kilobytes(index.sizeBytes) })}
                  </dd>
                  <dt>
                    <MetricLabel metric="buildTime" />
                  </dt>
                  <dd className="tabular-nums" data-testid={`build-time-${method}`}>
                    {index.buildMilliseconds === null ? '—' : t('results.units.ms', { value: milliseconds(index.buildMilliseconds) })}
                  </dd>
                </dl>
              </>
            ) : (
              <p>{t('indexes.notBuilt')}</p>
            )}
          </section>
        )
      })}
    </div>
  )
}
