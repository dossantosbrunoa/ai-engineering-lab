import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { languageStorageKey } from '@/i18n/languages'
import { renderWithProviders, stubBrowserLanguages } from '@/test/render'
import { App } from './App'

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
    expect(screen.getByText('LAB-001 — Chunking')).toBeInTheDocument()
    expect(screen.getByText('Planned')).toBeInTheDocument()
    expect(await screen.findByText(/API status: Connected/)).toBeInTheDocument()
  })

  it('renders in Brazilian Portuguese for a Portuguese browser', () => {
    stubBrowserLanguages('pt-PT')

    renderWithProviders(<App />)

    expect(screen.getByRole('heading', { level: 1, name: /aprenda engenharia de ia/i })).toBeInTheDocument()
    expect(screen.getByRole('navigation', { name: 'Navegação principal' })).toBeInTheDocument()
    expect(screen.getByText('Planejado')).toBeInTheDocument()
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

  it('shows a translated not-found page for unknown routes', () => {
    stubBrowserLanguages('en-US')

    renderWithProviders(<App />, { route: '/missing' })

    expect(screen.getByRole('heading', { name: 'Page not found' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Back to home' })).toHaveAttribute('href', '/')
  })
})
