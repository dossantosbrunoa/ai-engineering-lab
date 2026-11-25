import { useTranslation } from 'react-i18next'
import { NavLink, Outlet } from 'react-router'
import { ApiStatus } from './ApiStatus'
import { LanguageSelector } from './LanguageSelector'

const navLinkClass = ({ isActive }: { isActive: boolean }) =>
  `rounded-md px-3 py-2 text-sm font-medium hover:bg-accent focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none ${
    isActive ? 'bg-accent' : ''
  }`

export function AppShell() {
  const { t } = useTranslation()

  return (
    <div className="flex min-h-screen flex-col">
      <a
        href="#main-content"
        className="sr-only focus:not-sr-only focus:absolute focus:top-2 focus:left-2 focus:rounded-md focus:bg-background focus:px-3 focus:py-2 focus:ring-2 focus:ring-ring"
      >
        {t('nav.skipToContent')}
      </a>

      <header className="border-b">
        <div className="mx-auto flex max-w-5xl flex-wrap items-center justify-between gap-4 px-4 py-3">
          <div>
            <p className="text-lg font-semibold">{t('app.name')}</p>
            <p className="text-sm text-muted-foreground">{t('app.tagline')}</p>
          </div>
          <nav aria-label={t('nav.mainLabel')}>
            <ul className="flex gap-1">
              <li>
                <NavLink to="/" end className={navLinkClass}>
                  {t('nav.home')}
                </NavLink>
              </li>
            </ul>
          </nav>
          <LanguageSelector />
        </div>
      </header>

      <main id="main-content" tabIndex={-1} className="mx-auto w-full max-w-5xl flex-1 px-4 py-8 focus:outline-none">
        <Outlet />
      </main>

      <footer className="border-t">
        <div className="mx-auto flex max-w-5xl flex-wrap items-center justify-between gap-2 px-4 py-4 text-muted-foreground">
          <p className="text-sm">{t('footer.localFirst')}</p>
          <ApiStatus />
        </div>
      </footer>
    </div>
  )
}
