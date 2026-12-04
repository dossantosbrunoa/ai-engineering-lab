import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { useLocaleFormat } from '../format'
import type { StatusResponse } from '../types'

export interface CollectionSectionProps {
  status: StatusResponse
  targetSize: number
  busy: string | null
  seedProgress: number | null
  cancelRequested: boolean
  onPrepare: () => void
  onSeed: () => void
  onCancelSeed: () => void
}

const buttonClass = 'self-start text-base aria-disabled:cursor-not-allowed aria-disabled:opacity-50'

/**
 * Preparing the database and loading the sample passages. The request that loads the last passages also builds the
 * indexes; when the passages are loaded but an index is missing (for example after a cancelled build, or an index
 * left by an earlier version of the lab), continuing the loading builds it.
 */
export function CollectionSection(props: CollectionSectionProps) {
  const { t } = useTranslation('vectorDatabase')
  const { integer } = useLocaleFormat()
  const { status, busy } = props
  const isBusy = busy !== null
  const seeding = busy === 'seed'
  const committed = props.seedProgress ?? status.seedRecordsInTarget
  const loaded = committed >= props.targetSize
  const indexesReady = status.indexes.length > 0 && status.indexes.every((index) => index.ready)
  const complete = loaded && indexesReady

  if (!status.databasePrepared) {
    return (
      <div className="space-y-3">
        <p>{t('collection.prepareHelp')}</p>
        {/* aria-disabled instead of disabled keeps the keyboard focus on the button while it works. */}
        <Button type="button" size="sm" className={buttonClass} aria-disabled={isBusy} onClick={() => !isBusy && props.onPrepare()}>
          {busy === 'prepare' ? t('collection.preparing') : t('collection.prepare')}
        </Button>
      </div>
    )
  }

  return (
    <div className="space-y-2">
      <p data-testid="seed-progress">
        {seeding
          ? t('collection.seeding', { committed: integer(committed), target: integer(props.targetSize) })
          : complete
            ? t('collection.seedComplete', { target: integer(props.targetSize) })
            : loaded
              ? t('collection.indexesPending', { target: integer(props.targetSize) })
              : t('collection.progress', { committed: integer(committed), target: integer(props.targetSize) })}
      </p>
      {complete && !seeding ? null : <p className="text-muted-foreground">{t('collection.seedHelp')}</p>}
      {seeding ? (
        props.cancelRequested ? (
          <p role="status">{t('collection.cancelling')}</p>
        ) : (
          <Button type="button" variant="outline" size="sm" className={buttonClass} onClick={props.onCancelSeed}>
            {t('collection.cancel')}
          </Button>
        )
      ) : complete ? null : (
        <Button type="button" size="sm" className={buttonClass} aria-disabled={isBusy} onClick={() => !isBusy && props.onSeed()}>
          {committed > 0 ? t('collection.seedResume') : t('collection.seed')}
        </Button>
      )}
    </div>
  )
}
