import { useId } from 'react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { useLocaleFormat } from '../format'
import type { SeedProgress, StatusResponse } from '../types'

export interface CollectionSectionProps {
  status: StatusResponse
  /** The size being loaded or about to be loaded. */
  targetSize: number
  /** The sizes that can still be chosen: never smaller than what is stored, since the collection only grows. */
  sizes: number[]
  onSizeChange: (size: number) => void
  /** The background loading, as last read from the API. */
  seed: SeedProgress | null
  busy: string | null
  onPrepare: () => void
  onSeed: () => void
  onCancelSeed: () => void
}

const buttonClass = 'self-start text-base aria-disabled:cursor-not-allowed aria-disabled:opacity-50'

/**
 * Preparing the database, choosing the size of the collection and loading the sample passages. The loading runs in
 * the background on the API; this section starts it, shows its progress and cancels it. Each size is the first
 * passages of the corpus, so 100 passages can grow to 10,000. After the last passages are stored, the same loading
 * builds the indexes; when the passages are loaded but an index is missing (for example after a cancelled build),
 * continuing the loading builds it.
 */
export function CollectionSection(props: CollectionSectionProps) {
  const { t } = useTranslation('vectorDatabase')
  const { integer } = useLocaleFormat()
  const sizeId = useId()
  const { status, busy } = props
  const isBusy = busy !== null
  const seeding = busy === 'seed'
  const running = props.seed?.running === true
  const committed = Math.min(running ? props.seed!.committed : status.seedRecordsInTarget, props.targetSize)
  const loaded = committed >= props.targetSize
  const indexesReady = status.indexes.length > 0 && status.indexes.every((index) => index.ready)
  const complete = loaded && indexesReady
  const target = integer(props.targetSize)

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
    <div className="space-y-3">
      {props.sizes.length > 1 ? (
        <div className="space-y-1.5">
          <label htmlFor={sizeId} className="block font-medium">
            {t('collection.size')}
          </label>
          <select
            id={sizeId}
            value={props.targetSize}
            disabled={seeding}
            onChange={(event) => props.onSizeChange(Number(event.target.value))}
            className="block rounded-md border border-input bg-background px-3 py-1.5 text-base focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none disabled:opacity-50"
          >
            {props.sizes.map((size) => (
              <option key={size} value={size}>
                {t('collection.sizeOption', { size: integer(size) })}
              </option>
            ))}
          </select>
        </div>
      ) : null}
      <p data-testid="seed-progress">
        {running && props.seed!.phase === 'indexing'
          ? props.seed!.indexBuilding
            ? t('collection.building', { target, method: t(`labels.methods.${props.seed!.indexBuilding}`) })
            : t('collection.checkingIndexes', { target })
          : seeding
            ? t('collection.seeding', { committed: integer(committed), target })
            : complete
              ? t('collection.seedComplete', { target })
              : loaded
                ? t('collection.indexesPending', { target })
                : t('collection.progress', { committed: integer(committed), target })}
      </p>
      {complete && !seeding ? null : <p className="text-muted-foreground">{t('collection.seedHelp')}</p>}
      {seeding ? (
        props.seed?.cancelRequested ? (
          <p role="status">{t('collection.cancelling')}</p>
        ) : running ? (
          <Button type="button" variant="outline" size="sm" className={buttonClass} onClick={props.onCancelSeed}>
            {t('collection.cancel')}
          </Button>
        ) : null
      ) : complete ? null : (
        <Button type="button" size="sm" className={buttonClass} aria-disabled={isBusy} onClick={() => !isBusy && props.onSeed()}>
          {committed > 0 ? t('collection.seedResume') : t('collection.seed')}
        </Button>
      )}
    </div>
  )
}
