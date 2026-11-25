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

  const dotColor = { checking: 'bg-slate-400', online: 'bg-emerald-500', offline: 'bg-red-500' }[status]

  return (
    <p className="flex items-center gap-2 text-sm group-data-[collapsible=icon]:justify-center" role="status" aria-live="polite">
      <span aria-hidden="true" className={`inline-block size-2 shrink-0 rounded-full ${dotColor}`} />
      {/* In the collapsed side menu only the colored dot is visible; the text stays available to screen readers. */}
      <span className="group-data-[collapsible=icon]:sr-only">
        {t('apiStatus.label')}: {t(`apiStatus.${status}`)}
      </span>
    </p>
  )
}
