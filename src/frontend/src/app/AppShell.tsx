import { useTranslation } from 'react-i18next'
import { Outlet, useLocation } from 'react-router'
import { Separator } from '@/components/ui/separator'
import { SidebarProvider, SidebarTrigger } from '@/components/ui/sidebar'
import { AppSidebar } from './AppSidebar'
import { LanguageSelector } from './LanguageSelector'
import { labs } from './labs'

/** The sidebar component writes its state to the "sidebar_state" cookie; read it back on load. */
function readSidebarOpen(): boolean {
  try {
    const match = /(?:^|;\s*)sidebar_state=(true|false)/.exec(document.cookie)
    return match ? match[1] === 'true' : true
  } catch {
    return true
  }
}

function usePageTitle(): string {
  const { t } = useTranslation()
  const { pathname } = useLocation()

  if (pathname === '/') return t('nav.home')
  const lab = labs.find((entry) => pathname.startsWith(entry.path))
  return lab ? t(`nav.${lab.id}`) : t('notFound.title')
}

export function AppShell() {
  const { t } = useTranslation()
  const pageTitle = usePageTitle()

  return (
    <SidebarProvider
      defaultOpen={readSidebarOpen()}
      labels={{ toggle: t('nav.sidebar.toggle'), title: t('nav.sidebar.title'), description: t('nav.sidebar.description') }}
    >
      <a
        href="#main-content"
        className="sr-only focus:not-sr-only focus:fixed focus:top-2 focus:left-2 focus:z-50 focus:rounded-md focus:bg-card focus:px-3 focus:py-2 focus:ring-2 focus:ring-ring"
      >
        {t('nav.skipToContent')}
      </a>

      <AppSidebar />

      <div className="flex min-h-svh min-w-0 flex-1 flex-col bg-background">
        <header className="sticky top-0 z-10 flex h-14 items-center gap-3 border-b bg-card/85 px-4 backdrop-blur supports-[backdrop-filter]:bg-card/70">
          <SidebarTrigger className="-ml-1" />
          <Separator orientation="vertical" className="data-[orientation=vertical]:h-5" />
          <p className="truncate font-semibold">{pageTitle}</p>
          <div className="ml-auto">
            <LanguageSelector />
          </div>
        </header>

        <main id="main-content" tabIndex={-1} className="mx-auto w-full max-w-6xl flex-1 px-4 py-8 focus:outline-none md:px-8">
          <Outlet />
        </main>
      </div>
    </SidebarProvider>
  )
}
