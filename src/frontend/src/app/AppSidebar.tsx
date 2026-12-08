import { FlaskConical, House } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link, NavLink, useLocation } from 'react-router'
import {
  Sidebar,
  SidebarContent,
  SidebarFooter,
  SidebarGroup,
  SidebarGroupLabel,
  SidebarHeader,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  SidebarRail,
} from '@/components/ui/sidebar'
import { ApiStatus } from './ApiStatus'
import { modulesWithLabs } from './labs'

/**
 * Side menu. On desktop it collapses to icons (labels become tooltips); on small
 * screens it opens as a drawer. The open/closed choice is remembered (see AppShell).
 */
export function AppSidebar() {
  const { t } = useTranslation()
  const { pathname } = useLocation()

  return (
    <Sidebar collapsible="icon">
      <SidebarHeader>
        <Link
          to="/"
          className="flex items-center gap-2 rounded-md p-1 focus-visible:ring-2 focus-visible:ring-sidebar-ring focus-visible:outline-none"
        >
          <span className="flex size-8 shrink-0 items-center justify-center rounded-md bg-sidebar-primary text-sidebar-primary-foreground">
            <FlaskConical className="size-4" aria-hidden="true" />
          </span>
          <span className="grid leading-tight group-data-[collapsible=icon]:sr-only">
            <span className="truncate font-semibold">{t('app.name')}</span>
            <span className="truncate text-xs text-sidebar-foreground/70">{t('app.tagline')}</span>
          </span>
        </Link>
      </SidebarHeader>

      <SidebarContent>
        <nav aria-label={t('nav.mainLabel')}>
          <SidebarGroup>
            <SidebarGroupLabel>{t('nav.groups.general')}</SidebarGroupLabel>
            <SidebarMenu>
              <SidebarMenuItem>
                <SidebarMenuButton asChild isActive={pathname === '/'} tooltip={t('nav.home')}>
                  <NavLink to="/" end>
                    <House aria-hidden="true" />
                    <span>{t('nav.home')}</span>
                  </NavLink>
                </SidebarMenuButton>
              </SidebarMenuItem>
            </SidebarMenu>
          </SidebarGroup>

          {/* One group per module that has visible labs; an upcoming module appears only on the home page. */}
          {modulesWithLabs
            .filter((module) => module.labs.length > 0)
            .map((module) => (
              <SidebarGroup key={module.id} role="group" aria-labelledby={`nav-module-${module.id}`}>
                {/* Module names can be longer than the menu is wide: they wrap instead of being cut. Collapsed to
                    icons, the label keeps the fixed height its hiding animation expects. */}
                <SidebarGroupLabel
                  id={`nav-module-${module.id}`}
                  className="h-auto min-h-8 py-1.5 leading-snug group-data-[collapsible=icon]:h-8 group-data-[collapsible=icon]:overflow-hidden"
                >
                  {t(`modules.${module.id}.title`)}
                </SidebarGroupLabel>
                <SidebarMenu>
                  {module.labs.map((lab) => {
                    const Icon = lab.icon
                    return (
                      <SidebarMenuItem key={lab.id}>
                        <SidebarMenuButton asChild isActive={pathname.startsWith(lab.path)} tooltip={t(`nav.${lab.id}`)}>
                          <NavLink to={lab.path}>
                            <Icon aria-hidden="true" />
                            <span>{t(`nav.${lab.id}`)}</span>
                          </NavLink>
                        </SidebarMenuButton>
                      </SidebarMenuItem>
                    )
                  })}
                </SidebarMenu>
              </SidebarGroup>
            ))}
        </nav>
      </SidebarContent>

      <SidebarFooter className="gap-1 px-3 pb-3 text-sidebar-foreground/80">
        <ApiStatus />
        <p className="text-xs text-sidebar-foreground/60 group-data-[collapsible=icon]:hidden">{t('footer.localFirst')}</p>
      </SidebarFooter>

      {/* Mouse-only drag/click area (not in the tab order); hidden from assistive technology so
          screen readers do not announce a second, duplicate toggle. The header button is the accessible control. */}
      <SidebarRail aria-hidden="true" />
    </Sidebar>
  )
}
