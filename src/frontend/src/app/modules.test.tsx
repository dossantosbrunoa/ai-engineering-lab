import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { renderWithProviders, stubBrowserLanguages } from '@/test/render'
import { App } from './App'
import { labs, modules, modulesWithLabs } from './labs'

const moduleOnePaths = ['/labs/chunking', '/labs/vectorization', '/labs/text-embeddings', '/labs/vector-search', '/labs/hybrid-search']
const moduleTwoPaths = ['/labs/tokenization', '/labs/token-embeddings', '/labs/language-model-inference']

const copy = {
  'en-US': {
    navigation: 'Main navigation',
    moduleOne: 'Module 01 — Information Retrieval',
    moduleOneDescription: 'Explore how to prepare, represent and retrieve text, from chunking to hybrid search.',
    moduleTwo: 'Module 02 — Language Model Foundations',
    moduleTwoDescription: 'Explore how language models process text, represent information internally and produce outputs.',
    upcoming: 'Upcoming',
    cards: ['LAB-001 — Introduction to Chunking', 'LAB-002 — Text Vectorization', 'LAB-003 — Text Embeddings', 'LAB-004 — Vector Search', 'LAB-005 — Hybrid Search'],
    links: ['Introduction to Chunking', 'Text Vectorization', 'Text Embeddings', 'Vector Search', 'Hybrid Search'],
    moduleTwoCards: ['LAB-006 — Tokenization', 'LAB-007 — Token Embeddings and Contextualization', 'LAB-008 — Language Model Inference'],
    moduleTwoLinks: ['Tokenization', 'Token Embeddings and Contextualization', 'Language Model Inference'],
  },
  'pt-BR': {
    navigation: 'Navegação principal',
    moduleOne: 'Módulo 01 — Recuperação de Informações',
    moduleOneDescription: 'Explore como preparar, representar e recuperar textos, da divisão em fragmentos à busca híbrida.',
    moduleTwo: 'Módulo 02 — Fundamentos dos Modelos de Linguagem',
    moduleTwoDescription:
      'Explore como modelos de linguagem processam textos, representam informações internamente e produzem suas saídas.',
    upcoming: 'Em breve',
    cards: ['LAB-001 — Introdução ao Chunking', 'LAB-002 — Text Vectorization', 'LAB-003 — Text Embeddings', 'LAB-004 — Vector Search', 'LAB-005 — Hybrid Search'],
    links: ['Introdução ao Chunking', 'Text Vectorization', 'Text Embeddings', 'Vector Search', 'Hybrid Search'],
    moduleTwoCards: ['LAB-006 — Tokenização', 'LAB-007 — Token Embeddings and Contextualization', 'LAB-008 — Language Model Inference'],
    moduleTwoLinks: ['Tokenização', 'Token Embeddings and Contextualization', 'Language Model Inference'],
  },
} as const

/** The home page section of a module; its accessible name is its heading. */
const homeSection = (name: string | RegExp) => within(within(screen.getByRole('main')).getByRole('region', { name }))

describe('module registry (app/labs.ts)', () => {
  it('derives the modules from the single list of visible labs', () => {
    expect(modules.map((module) => module.id)).toEqual(['informationRetrieval', 'languageModelFoundations'])
    expect(modulesWithLabs.flatMap((module) => module.labs)).toEqual(labs)
    for (const lab of labs) expect(lab.module, lab.id).toBeDefined()
  })

  it('puts LAB-001 to LAB-005 in Module 01, in order, and LAB-006 to LAB-008 in Module 02', () => {
    const [informationRetrieval, languageModelFoundations] = modulesWithLabs
    expect(informationRetrieval?.labs.map((lab) => lab.path)).toEqual(moduleOnePaths)
    expect(languageModelFoundations?.labs.map((lab) => lab.path)).toEqual(moduleTwoPaths)
    for (const module of modulesWithLabs) expect(module.upcoming, module.id).toBeUndefined()
  })
})

describe('modules in the home page and the side menu', () => {
  beforeEach(() => {
    vi.stubGlobal('fetch', vi.fn(() => Promise.resolve(new Response(JSON.stringify({ status: 'ok' }), { status: 200 }))))
  })

  it.each(['en-US', 'pt-BR'] as const)('groups the lab cards under Module 01 with its description (%s)', (language) => {
    stubBrowserLanguages(language)
    const text = copy[language]

    renderWithProviders(<App />)

    const section = homeSection(text.moduleOne)
    expect(section.getByText(text.moduleOneDescription)).toBeInTheDocument()
    const cards = section.getAllByRole('link')
    expect(cards.map((card) => card.getAttribute('href'))).toEqual(moduleOnePaths)
    for (const [index, title] of text.cards.entries()) expect(cards[index]).toHaveAccessibleName(title)
  })

  it.each(['en-US', 'pt-BR'] as const)('groups LAB-006 to LAB-008 under Module 02, which is no longer upcoming (%s)', (language) => {
    stubBrowserLanguages(language)
    const text = copy[language]

    renderWithProviders(<App />)

    const section = homeSection(text.moduleTwo)
    expect(section.getByRole('heading', { level: 2 })).toHaveTextContent(new RegExp(`^${text.moduleTwo}$`))
    expect(section.getByText(text.moduleTwoDescription)).toBeInTheDocument()
    expect(section.queryByText(text.upcoming)).not.toBeInTheDocument()
    // Exactly the LAB-006, LAB-007 and LAB-008 cards.
    const cards = section.getAllByRole('link')
    expect(cards.map((card) => card.getAttribute('href'))).toEqual(moduleTwoPaths)
    for (const [index, title] of text.moduleTwoCards.entries()) expect(cards[index]).toHaveAccessibleName(title)
  })

  it.each(['en-US', 'pt-BR'] as const)('lists the labs under their module headings in the side menu (%s)', (language) => {
    stubBrowserLanguages(language)
    const text = copy[language]

    renderWithProviders(<App />)

    const nav = within(screen.getByRole('navigation', { name: text.navigation }))
    const group = within(nav.getByRole('group', { name: text.moduleOne }))
    expect(group.getAllByRole('link').map((link) => link.textContent)).toEqual(text.links)
    expect(group.getAllByRole('link').map((link) => link.getAttribute('href'))).toEqual(moduleOnePaths)
    const groupTwo = within(nav.getByRole('group', { name: text.moduleTwo }))
    expect(groupTwo.getAllByRole('link').map((link) => link.textContent)).toEqual(text.moduleTwoLinks)
    expect(groupTwo.getAllByRole('link').map((link) => link.getAttribute('href'))).toEqual(moduleTwoPaths)
  })

  it.each([
    ...moduleOnePaths.map((path) => [path, copy['en-US'].moduleOne] as const),
    ...moduleTwoPaths.map((path) => [path, copy['en-US'].moduleTwo] as const),
  ])('marks %s as the current page inside its module when opened directly', (path, moduleName) => {
    stubBrowserLanguages('en-US')

    renderWithProviders(<App />, { route: path })

    const group = within(screen.getByRole('group', { name: moduleName }))
    const current = group.getAllByRole('link').filter((link) => link.getAttribute('aria-current') === 'page')
    expect(current.map((link) => link.getAttribute('href'))).toEqual([path])
    expect(screen.getByRole('heading', { level: 1 })).toBeInTheDocument()
  })

  it('translates the module headings without losing the text typed in a lab', async () => {
    stubBrowserLanguages('en-US')
    const user = userEvent.setup()
    renderWithProviders(<App />, { route: '/labs/chunking' })
    const textarea = screen.getByRole('textbox', { name: 'Text to split' })
    await user.clear(textarea)
    await user.type(textarea, 'A text typed before switching the language.')

    await user.selectOptions(screen.getByLabelText('Language'), 'pt-BR')

    expect(screen.getByRole('group', { name: copy['pt-BR'].moduleOne })).toBeInTheDocument()
    expect(screen.queryByText(copy['en-US'].moduleOne)).not.toBeInTheDocument()
    expect(screen.getByRole('textbox')).toHaveValue('A text typed before switching the language.')
  })

  describe('on a small screen', () => {
    const desktopWidth = window.innerWidth

    beforeEach(() => {
      Object.defineProperty(window, 'innerWidth', { configurable: true, value: 500 })
    })

    afterEach(() => {
      Object.defineProperty(window, 'innerWidth', { configurable: true, value: desktopWidth })
    })

    it('shows the module heading and its links in the menu drawer, and opens a lab from it', async () => {
      stubBrowserLanguages('pt-BR')
      const user = userEvent.setup()
      renderWithProviders(<App />)

      await user.click(screen.getByRole('button', { name: 'Recolher ou expandir o menu lateral (Ctrl+B)' }))

      const drawer = within(await screen.findByRole('dialog', { name: 'Menu lateral' }))
      const group = within(drawer.getByRole('group', { name: copy['pt-BR'].moduleOne }))
      expect(group.getAllByRole('link').map((link) => link.getAttribute('href'))).toEqual(moduleOnePaths)

      await user.click(group.getByRole('link', { name: 'Text Embeddings' }))

      // The drawer stays open after the click (behavior before the modules too), so the page behind it is hidden
      // from the accessibility tree while it is open.
      expect(group.getByRole('link', { name: 'Text Embeddings' })).toHaveAttribute('aria-current', 'page')
      expect(screen.getByRole('heading', { level: 1, name: /LAB-003/, hidden: true })).toBeInTheDocument()
    })
  })
})
