import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { useLocaleFormat } from '../format'
import type { SeedProgress, StatusResponse } from '../types'

export interface CollectionSectionProps {
  status: StatusResponse
  /** The passages being loaded or about to be loaded: every passage of the corpus. */
  targetSize: number
  /** The background loading, as last read from the API. */
  seed: SeedProgress | null
  busy: string | null
  onPrepare: () => void
  onSeed: () => void
  onCancelSeed: () => void
}

const buttonClass = 'self-start text-base aria-disabled:cursor-not-allowed aria-disabled:opacity-50'

/**
 * Preparing the database and loading every passage of the corpus. The loading runs in the background on the API;
 * this section starts it, shows its progress and cancels it. After the last passages are stored, the same loading
 * builds the indexes; when the passages are loaded but an index is missing (for example after a cancelled build),
 * continuing the loading builds it. Nothing can be loaded when the stored passages come from another corpus (they must
 * be reset) or when the corpus files are missing (there is nothing to load from); the section then says so.
 */
export function CollectionSection(props: CollectionSectionProps) {
  const { t } = useTranslation('vectorSearch')
  const { integer } = useLocaleFormat()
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

  // Outside a running loading, two states leave nothing to load: passages of another corpus, which must be reset, and
  // missing corpus files, without which the stored passages cannot be compared or completed.
  if (!seeding && status.storedCorpusMismatch) {
    return (
      <p role="status" data-testid="seed-progress">
        {t('collection.corpusMismatch', { stored: integer(status.seedRecords) })}
      </p>
    )
  }
  if (!seeding && !status.corpus.available) {
    return (
      <p role="status" data-testid="seed-progress">
        {t('collection.storedWithoutCorpus', { stored: integer(status.seedRecords) })}
      </p>
    )
  }

  return (
    <div className="space-y-3">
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
