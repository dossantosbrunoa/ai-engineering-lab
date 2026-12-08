import { ArrowRight } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { modulesWithLabs } from '@/app/labs'
import { Card, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'

export function HomePage() {
  const { t } = useTranslation()

  return (
    <div className="space-y-10">
      <section
        aria-labelledby="home-title"
        className="space-y-3 rounded-2xl border border-primary/15 bg-gradient-to-br from-accent to-card p-6 shadow-sm md:p-8"
      >
        <p className="text-sm font-semibold tracking-wide text-primary uppercase">{t('app.tagline')}</p>
        <h1 id="home-title" className="text-3xl font-bold tracking-tight">
          {t('home.title')}
        </h1>
        <p className="max-w-3xl text-lg text-muted-foreground">{t('home.intro')}</p>
      </section>

      {/* One section per module (app/labs.ts), in order. An upcoming module shows its description only: no cards or links. */}
      {modulesWithLabs.map((module) => {
        const headingId = `module-${module.id}-title`
        return (
          <section key={module.id} aria-labelledby={headingId} className="space-y-4">
            <div className="space-y-1">
              <h2 id={headingId} className="flex flex-wrap items-center gap-x-3 gap-y-1 text-xl font-semibold">
                {t(`modules.${module.id}.title`)}
                {module.upcoming && (
                  <span className="rounded-full border border-primary/30 bg-accent px-2.5 py-0.5 text-sm font-medium text-primary">
                    {t('modules.upcoming')}
                  </span>
                )}
              </h2>
              <p className="max-w-3xl text-muted-foreground">{t(`modules.${module.id}.description`)}</p>
            </div>
            {/* Every visible lab in app/labs.ts gets a card that is one link as a whole. */}
            {module.labs.length > 0 && (
              <ul className="grid gap-4 sm:grid-cols-2">
                {module.labs.map((lab) => {
                  const Icon = lab.icon
                  const titleId = `lab-card-${lab.id}-title`
                  const descriptionId = `lab-card-${lab.id}-description`
                  return (
                    <li key={lab.id}>
                      {/* Accessible name = title only; the description is read as its description. */}
                      <Link
                        to={lab.path}
                        aria-labelledby={titleId}
                        aria-describedby={descriptionId}
                        className="group block h-full rounded-xl focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background focus-visible:outline-none"
                      >
                        <Card className="h-full transition group-hover:border-primary/40 group-hover:shadow-md">
                          <CardHeader>
                            <CardTitle>
                              <span id={titleId} className="flex items-center gap-2">
                                <Icon className="size-5 text-primary" aria-hidden="true" />
                                {t(`home.labs.items.${lab.id}.title`)}
                              </span>
                            </CardTitle>
                            <CardDescription id={descriptionId} className="flex items-end justify-between gap-4">
                              <span>{t(`home.labs.items.${lab.id}.description`)}</span>
                              <ArrowRight
                                className="size-4 shrink-0 text-primary transition-transform group-hover:translate-x-1"
                                aria-hidden="true"
                              />
                            </CardDescription>
                          </CardHeader>
                        </Card>
                      </Link>
                    </li>
                  )
                })}
              </ul>
            )}
          </section>
        )
      })}
    </div>
  )
}
