import { ArrowRight } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { labs } from '@/app/labs'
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

      <section aria-labelledby="labs-title" className="space-y-4">
        <h2 id="labs-title" className="text-xl font-semibold">
          {t('home.labs.title')}
        </h2>
        {/* Every entry in app/labs.ts gets a card that is one link as a whole. */}
        <ul className="grid gap-4 sm:grid-cols-2">
          {labs.map((lab) => {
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
      </section>
    </div>
  )
}
