import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'

export function NotFoundPage() {
  const { t } = useTranslation()

  return (
    <section aria-labelledby="not-found-title" className="space-y-3">
      <h1 id="not-found-title" className="text-2xl font-semibold">
        {t('notFound.title')}
      </h1>
      <p>{t('notFound.description')}</p>
      <Link to="/" className="underline underline-offset-4">
        {t('notFound.backHome')}
      </Link>
    </section>
  )
}
