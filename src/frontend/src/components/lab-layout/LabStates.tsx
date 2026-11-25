import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'

export function LoadingState() {
  const { t } = useTranslation()
  return (
    <p role="status" aria-live="polite" className="text-muted-foreground">
      {t('states.loading')}
    </p>
  )
}

export function EmptyState({ message }: { message?: ReactNode }) {
  const { t } = useTranslation()
  return <p className="text-muted-foreground">{message ?? t('states.empty')}</p>
}

/** Shows an already-localized error message. Raw technical details stay available to the learner. */
export function ErrorState({ message, onRetry }: { message: ReactNode; onRetry?: () => void }) {
  const { t } = useTranslation()
  return (
    <div role="alert" className="space-y-2 rounded-md border border-destructive/50 p-3">
      <p className="font-medium text-destructive">{t('states.errorTitle')}</p>
      <p>{message}</p>
      {onRetry ? (
        <Button type="button" variant="outline" size="sm" onClick={onRetry}>
          {t('states.retry')}
        </Button>
      ) : null}
    </div>
  )
}
