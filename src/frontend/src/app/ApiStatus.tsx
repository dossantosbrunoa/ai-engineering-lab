import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'

type Status = 'checking' | 'online' | 'offline'

/** Calls the real GET /api/health endpoint and shows whether the backend is reachable. */
export function ApiStatus() {
  const { t } = useTranslation()
  const [status, setStatus] = useState<Status>('checking')

  useEffect(() => {
    const controller = new AbortController()

    fetch('/api/health', { signal: controller.signal })
      .then((response) => setStatus(response.ok ? 'online' : 'offline'))
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          console.warn('API health check failed', error)
          setStatus('offline')
        }
      })

    return () => controller.abort()
  }, [])

  const dotColor = { checking: 'bg-muted-foreground', online: 'bg-green-600', offline: 'bg-destructive' }[status]

  return (
    <p className="flex items-center gap-2 text-sm" role="status" aria-live="polite">
      <span aria-hidden="true" className={`inline-block size-2 rounded-full ${dotColor}`} />
      <span>
        {t('apiStatus.label')}: {t(`apiStatus.${status}`)}
      </span>
    </p>
  )
}
