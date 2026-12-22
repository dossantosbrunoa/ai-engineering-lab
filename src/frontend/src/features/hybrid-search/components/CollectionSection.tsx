import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { useLocaleFormat } from '../format'
import type { SeedProgress, StatusResponse } from '../types'

export interface CollectionSectionProps {
  status: StatusResponse
  /** The background loading, as last read from the API. */
  seed: SeedProgress | null
  busy: string | null
  onPrepare: () => void
  onSeed: () => void
  onCancelSeed: () => void
}

const buttonClass = 'self-start text-base aria-disabled:cursor-not-allowed aria-disabled:opacity-50'

/**
 * Preparing the database and loading the sample passages (LAB-004's pattern, without indexes). The loading runs in
 * the background on the API; this section starts it, shows its progress and cancels it. It is shown only while
 * something is left to do. Nothing can be loaded when the stored passages come from another corpus (they must be reset)
 * or when the corpus files are missing (there is nothing to load from); the section then says so, with no button.
 */
export function CollectionSection({ status, seed, busy, onPrepare, onSeed, onCancelSeed }: CollectionSectionProps) {
  const { t } = useTranslation('hybridSearch')
  const { integer } = useLocaleFormat()
  const isBusy = busy !== null
  const running = seed?.running === true
  const target = running && seed.expected !== null ? seed.expected : (status.collection.expectedCount ?? status.corpus.count)
  const committed = running ? seed.committed : status.collection.storedCount

  if (!status.databasePrepared) {
    return (
      <div className="space-y-3">
        <p>{t('collection.prepareHelp')}</p>
        {/* aria-disabled instead of disabled keeps the keyboard focus on the button while it works. */}
        <Button type="button" size="sm" className={buttonClass} aria-disabled={isBusy} onClick={() => !isBusy && onPrepare()}>
          {busy === 'prepare' ? t('collection.preparing') : t('collection.prepare')}
        </Button>
      </div>
    )
  }

  // Outside a running loading, two states leave nothing to load: passages of another corpus, which must be reset, and
  // missing corpus files, which must be generated before the loading can continue.
  if (!running && status.storedCorpusMismatch) {
    return (
      <p role="status" data-testid="seed-progress">
        {t('collection.corpusMismatch', { stored: integer(status.collection.storedCount) })}
      </p>
    )
  }
  if (!running && !status.corpus.available) {
    const expected = status.collection.expectedCount
    return (
      <p role="status" data-testid="seed-progress">
        {expected === null
          ? t('collection.storedWithoutCorpusNoTarget', { stored: integer(status.collection.storedCount) })
          : t('collection.storedWithoutCorpus', { stored: integer(status.collection.storedCount), target: integer(expected) })}
      </p>
    )
  }

  return (
    <div className="space-y-3">
      <p data-testid="seed-progress">
        {running
          ? t('collection.seeding', { committed: integer(committed), target: integer(target) })
          : t('collection.progress', { committed: integer(committed), target: integer(target) })}
      </p>
      <p className="text-muted-foreground">{t('collection.seedHelp')}</p>
      {running ? (
        seed.cancelRequested ? (
          <p role="status">{t('collection.cancelling')}</p>
        ) : (
          <Button type="button" variant="outline" size="sm" className={buttonClass} onClick={onCancelSeed}>
            {t('collection.cancel')}
          </Button>
        )
      ) : (
        <Button type="button" size="sm" className={buttonClass} aria-disabled={isBusy} onClick={() => !isBusy && onSeed()}>
          {committed > 0 ? t('collection.seedResume') : t('collection.seed')}
        </Button>
      )}
    </div>
  )
}
