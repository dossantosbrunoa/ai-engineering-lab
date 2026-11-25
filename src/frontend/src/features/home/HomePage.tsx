import { useTranslation } from 'react-i18next'
import { Card, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'

const loopSteps = ['learn', 'build', 'break', 'measure'] as const

// Status is "planned" until a lab is implemented and tested. Do not mark a lab available early.
const labs = [{ id: 'chunking', status: 'planned' }] as const

export function HomePage() {
  const { t } = useTranslation()

  return (
    <div className="space-y-10">
      <section aria-labelledby="home-title" className="space-y-3">
        <h1 id="home-title" className="text-3xl font-bold tracking-tight">
          {t('home.title')}
        </h1>
        <p className="max-w-3xl text-lg text-muted-foreground">{t('home.intro')}</p>
      </section>

      <section aria-labelledby="loop-title" className="space-y-4">
        <h2 id="loop-title" className="text-xl font-semibold">
          {t('home.loop.title')}
        </h2>
        <ol className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {loopSteps.map((step, index) => (
            <li key={step}>
              <Card className="h-full">
                <CardHeader>
                  <CardTitle>
                    <span className="text-muted-foreground">{index + 1}. </span>
                    {t(`home.loop.${step}.title`)}
                  </CardTitle>
                  <CardDescription>{t(`home.loop.${step}.description`)}</CardDescription>
                </CardHeader>
              </Card>
            </li>
          ))}
        </ol>
      </section>

      <section aria-labelledby="labs-title" className="space-y-4">
        <h2 id="labs-title" className="text-xl font-semibold">
          {t('home.labs.title')}
        </h2>
        <p className="text-muted-foreground">{t('home.labs.description')}</p>
        <ul className="grid gap-4 sm:grid-cols-2">
          {labs.map((lab) => (
            <li key={lab.id}>
              <Card>
                <CardHeader>
                  <CardTitle className="flex flex-wrap items-center justify-between gap-2">
                    <span>{t(`home.labs.items.${lab.id}.title`)}</span>
                    <span className="rounded-full border px-2 py-0.5 text-xs font-medium text-muted-foreground">
                      {t(`home.labs.status.${lab.status}`)}
                    </span>
                  </CardTitle>
                  <CardDescription>{t(`home.labs.items.${lab.id}.description`)}</CardDescription>
                </CardHeader>
              </Card>
            </li>
          ))}
        </ul>
      </section>
    </div>
  )
}
