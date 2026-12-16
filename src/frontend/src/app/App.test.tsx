import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { languageStorageKey } from '@/i18n/languages'
import { renderWithProviders, stubBrowserLanguages } from '@/test/render'
import i18nResources from '@/i18n/locales/en-US/common.json'
import { App } from './App'
import { labs } from './labs'

function stubHealth(response: Promise<Response>) {
  const fetchMock = vi.fn(() => response)
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

describe('App shell and home page', () => {
  beforeEach(() => {
    stubHealth(Promise.resolve(new Response(JSON.stringify({ status: 'ok' }), { status: 200 })))
  })

  it('renders the home page and navigation in English for an English browser', async () => {
    stubBrowserLanguages('en-US')

    renderWithProviders(<App />)

    expect(screen.getByRole('heading', { level: 1, name: /learn ai engineering/i })).toBeInTheDocument()
    const nav = screen.getByRole('navigation', { name: 'Main navigation' })
    expect(within(nav).getByRole('link', { name: 'Home' })).toHaveAttribute('aria-current', 'page')
    expect(within(nav).getByRole('link', { name: 'Introduction to Chunking' })).toHaveAttribute('href', '/labs/chunking')
    expect(screen.getByText('LAB-001 — Introduction to Chunking')).toBeInTheDocument()
    // Lab status badges and the status explanation were removed (2026-11-26), on the home page and in the side menu.
    expect(screen.queryByText(/^(In review|Available|Planned)$/)).not.toBeInTheDocument()
    expect(screen.queryByText(/Labs are added one at a time/)).not.toBeInTheDocument()
    expect(screen.queryByText(/Open lab/)).not.toBeInTheDocument()
    expect(await screen.findByText(/API status: Connected/)).toBeInTheDocument()
  })

  it('renders in Brazilian Portuguese for a Portuguese browser', () => {
    stubBrowserLanguages('pt-PT')

    renderWithProviders(<App />)

    expect(screen.getByRole('heading', { level: 1, name: /aprenda engenharia de ia/i })).toBeInTheDocument()
    expect(screen.getByRole('navigation', { name: 'Navegação principal' })).toBeInTheDocument()
    expect(screen.queryByText(/^(Em revisão|Disponível|Planejado)$/)).not.toBeInTheDocument()
    expect(screen.queryByText(/Os labs são adicionados um de cada vez/)).not.toBeInTheDocument()
    expect(within(screen.getByRole('main')).getByText('LAB-001 — Introdução ao Chunking')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Introdução ao Chunking' })).toHaveAttribute('href', '/labs/chunking')
    expect(screen.getByLabelText('Idioma')).toHaveValue('pt-BR')
  })

  it('switches language from the visible selector without reload and remembers the choice', async () => {
    stubBrowserLanguages('en-US')
    const user = userEvent.setup()
    const { unmount } = renderWithProviders(<App />)

    await user.selectOptions(screen.getByLabelText('Language'), 'pt-BR')

    expect(screen.getByRole('heading', { level: 1, name: /aprenda engenharia de ia/i })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Pular para o conteúdo principal' })).toBeInTheDocument()
    expect(document.documentElement.lang).toBe('pt-BR')
    expect(window.localStorage.getItem(languageStorageKey)).toBe('pt-BR')

    unmount()
    renderWithProviders(<App />)
    expect(screen.getByLabelText('Idioma')).toHaveValue('pt-BR')
  })

  it('shows a translated message when the API is not reachable', async () => {
    stubBrowserLanguages('pt-BR')
    vi.spyOn(console, 'warn').mockImplementation(() => {})
    stubHealth(Promise.reject(new TypeError('Failed to fetch')))

    renderWithProviders(<App />)

    expect(await screen.findByText(/Status da API: Inacessível/)).toBeInTheDocument()
  })

  it.each(labs.map((lab) => [lab.id, lab] as const))('renders the %s card on the home page as one link', (_id, lab) => {
    stubBrowserLanguages('en-US')

    renderWithProviders(<App />)

    // Applies to every lab in app/labs.ts, so new labs are covered automatically.
    const main = within(screen.getByRole('main'))
    const title = i18nResources.home.labs.items[lab.id].title
    const card = main.getByRole('link', { name: title })
    expect(card).toHaveAttribute('href', lab.path)
    expect(card).toHaveAccessibleDescription(i18nResources.home.labs.items[lab.id].description)
    expect(within(card).getByText(i18nResources.home.labs.items[lab.id].description)).toBeInTheDocument()
  })

  it('opens the lab when any part of its card is clicked', async () => {
    stubBrowserLanguages('pt-BR')
    const user = userEvent.setup()
    renderWithProviders(<App />)

    // Click the description text, not the title: the whole card is the link.
    await user.click(within(screen.getByRole('main')).getByText(/Como dividir um texto longo/))

    expect(screen.getByRole('heading', { level: 1, name: 'LAB-001 — Introdução ao Chunking' })).toBeInTheDocument()
    expect(screen.getByRole('region', { name: 'Sobre este lab' })).toBeInTheDocument()
  })

  it.each([
    ['en-US', ['Module 01 — Information Retrieval', 'Module 02 — Language Model Foundations'], /How every lab works/],
    ['pt-BR', ['Módulo 01 — Recuperação de Informações', 'Módulo 02 — Fundamentos dos Modelos de Linguagem'], /Como cada lab funciona/],
  ] as const)('shows only the introduction and the modules on the home page (%s)', (language, moduleHeadings, removedSection) => {
    stubBrowserLanguages(language)

    renderWithProviders(<App />)

    // The "How every lab works" section was removed (2026-11-26), and the "Labs" heading gave way to the modules (2026-12-08).
    const main = within(screen.getByRole('main'))
    const headings = main.getAllByRole('heading', { level: 2 })
    expect(headings).toHaveLength(moduleHeadings.length)
    for (const [index, heading] of moduleHeadings.entries()) expect(headings[index]).toHaveTextContent(heading)
    expect(main.queryByRole('heading', { level: 2, name: 'Labs' })).not.toBeInTheDocument()
    expect(main.queryByText(removedSection)).not.toBeInTheDocument()
  })

  it('collapses the side menu with a translated button and remembers the choice', async () => {
    stubBrowserLanguages('en-US')
    const user = userEvent.setup()
    const { unmount } = renderWithProviders(<App />)
    const sidebar = () => document.querySelector('[data-slot="sidebar"]')
    const toggle = screen.getByRole('button', { name: 'Collapse or expand the side menu (Ctrl+B)' })

    expect(sidebar()).toHaveAttribute('data-state', 'expanded')
    expect(toggle).toHaveAttribute('aria-expanded', 'true')

    await user.click(toggle)

    expect(sidebar()).toHaveAttribute('data-state', 'collapsed')
    expect(toggle).toHaveAttribute('aria-expanded', 'false')
    expect(document.cookie).toContain('sidebar_state=false')
    // Collapsed: links keep their accessible names (the labels become tooltips).
    expect(screen.getByRole('link', { name: 'Introduction to Chunking' })).toBeInTheDocument()

    unmount()
    renderWithProviders(<App />)
    expect(document.querySelector('[data-slot="sidebar"]')).toHaveAttribute('data-state', 'collapsed')
  })

  it('translates the side menu groups and the toggle button', () => {
    stubBrowserLanguages('pt-BR')

    renderWithProviders(<App />, { route: '/labs/chunking' })

    const nav = screen.getByRole('navigation', { name: 'Navegação principal' })
    expect(within(nav).getByText('Geral')).toBeInTheDocument()
    expect(within(nav).getByText('Módulo 01 — Recuperação de Informações')).toBeInTheDocument()
    expect(within(nav).queryByText('Labs')).not.toBeInTheDocument()
    expect(within(nav).getByRole('link', { name: 'Introdução ao Chunking' })).toHaveAttribute('aria-current', 'page')
    expect(screen.getByRole('button', { name: 'Recolher ou expandir o menu lateral (Ctrl+B)' })).toBeInTheDocument()
    // The first banner is the application top bar (page title); the lab page has its own <header> inside <article>.
    expect(screen.getAllByRole('banner')[0]).toHaveTextContent('Introdução ao Chunking')
  })

  it.each([
    [
      'en-US',
      'Main navigation',
      ['Introduction to Chunking', 'Text Vectorization', 'Text Embeddings', 'Vector Search', 'Hybrid Search', 'Tokenization', 'Token Embeddings and Contextualization', 'Language Model Inference'],
      [
        'LAB-001 — Introduction to Chunking',
        'LAB-002 — Text Vectorization',
        'LAB-003 — Text Embeddings',
        'LAB-004 — Vector Search',
        'LAB-005 — Hybrid Search',
        'LAB-006 — Tokenization',
        'LAB-007 — Token Embeddings and Contextualization',
        'LAB-008 — Language Model Inference',
      ],
    ],
    [
      'pt-BR',
      'Navegação principal',
      ['Introdução ao Chunking', 'Text Vectorization', 'Text Embeddings', 'Vector Search', 'Hybrid Search', 'Tokenização', 'Token Embeddings and Contextualization', 'Language Model Inference'],
      [
        'LAB-001 — Introdução ao Chunking',
        'LAB-002 — Text Vectorization',
        'LAB-003 — Text Embeddings',
        'LAB-004 — Vector Search',
        'LAB-005 — Hybrid Search',
        'LAB-006 — Tokenização',
        'LAB-007 — Token Embeddings and Contextualization',
        'LAB-008 — Language Model Inference',
      ],
    ],
  ] as const)('shows only LAB-001 to LAB-008, in this order, in the menu and on the home page (%s)', (language, navigation, names, titles) => {
    stubBrowserLanguages(language)

    renderWithProviders(<App />)

    const labLinks = (container: HTMLElement) =>
      within(container).getAllByRole('link').filter((link) => link.getAttribute('href')?.startsWith('/labs/'))
    const menu = labLinks(screen.getByRole('navigation', { name: navigation }))
    const cards = labLinks(screen.getByRole('main'))
    expect(menu.map((link) => link.textContent)).toEqual(names)
    for (const [index, title] of titles.entries()) expect(cards[index]).toHaveAccessibleName(title)
    // Exactly these labs.
    for (const links of [menu, cards]) {
      expect(links.map((link) => link.getAttribute('href'))).toEqual([
        '/labs/chunking',
        '/labs/vectorization',
        '/labs/text-embeddings',
        '/labs/vector-search',
        '/labs/hybrid-search',
        '/labs/tokenization',
        '/labs/token-embeddings',
        '/labs/language-model-inference',
      ])
    }
  })

  it.each([
    ['en-US', 'Main navigation', 'Tokenization', 'LAB-006 — Tokenization'],
    ['pt-BR', 'Navegação principal', 'Tokenização', 'LAB-006 — Tokenização'],
  ] as const)('opens LAB-006 Tokenization at its address (%s)', (language, navigation, link, title) => {
    stubBrowserLanguages(language)

    renderWithProviders(<App />, { route: '/labs/tokenization' })

    expect(screen.getByRole('heading', { level: 1, name: title })).toBeInTheDocument()
    expect(within(screen.getByRole('navigation', { name: navigation })).getByRole('link', { name: link })).toHaveAttribute(
      'aria-current',
      'page',
    )
  })

  it.each([
    ['en-US', 'Main navigation', 'How does a language model choose what to write next?'],
    ['pt-BR', 'Navegação principal', 'Como um modelo de linguagem escolhe o que escrever a seguir?'],
  ] as const)('opens LAB-008 Language Model Inference at its address (%s)', (language, navigation, subtitle) => {
    stubBrowserLanguages(language)

    renderWithProviders(<App />, { route: '/labs/language-model-inference' })

    expect(screen.getByRole('heading', { level: 1, name: 'Language Model Inference' })).toBeInTheDocument()
    expect(screen.getByTestId('lab-subtitle')).toHaveTextContent(subtitle)
    expect(within(screen.getByRole('navigation', { name: navigation })).getByRole('link', { name: 'Language Model Inference' })).toHaveAttribute(
      'aria-current',
      'page',
    )
  })

  it.each([
    ['en-US', 'Main navigation'],
    ['pt-BR', 'Navegação principal'],
  ] as const)('opens LAB-007 Token Embeddings and Contextualization at its address (%s)', (language, navigation) => {
    stubBrowserLanguages(language)

    renderWithProviders(<App />, { route: '/labs/token-embeddings' })

    expect(screen.getByRole('heading', { level: 1, name: 'Token Embeddings and Contextualization' })).toBeInTheDocument()
    expect(within(screen.getByRole('navigation', { name: navigation })).getByRole('link', { name: 'Token Embeddings and Contextualization' })).toHaveAttribute(
      'aria-current',
      'page',
    )
  })

  it('shows a translated not-found page for unknown routes', () => {
    stubBrowserLanguages('en-US')

    renderWithProviders(<App />, { route: '/missing' })

    expect(screen.getByRole('heading', { name: 'Page not found' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Back to home' })).toHaveAttribute('href', '/')
  })
})
