import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useState } from 'react'
import { describe, expect, it } from 'vitest'
import { LanguageSelector } from '@/app/LanguageSelector'
import { renderWithProviders, stubBrowserLanguages } from '@/test/render'
import { LabLayout, type LabLayoutProps } from './LabLayout'
import { ErrorState, LoadingState } from './LabStates'

// Test-only fixture. It is not a real lab and is never rendered by the app.
function FixtureLab({ resultKind = 'measured' }: { resultKind?: LabLayoutProps['resultKind'] }) {
  const [text, setText] = useState('')
  const [result, setResult] = useState<string | null>(null)

  return (
    <>
      <LanguageSelector />
      <LabLayout
        title="Fixture lab"
        subtitle="Fixture question?"
        about={{ introduction: 'introduction text', usage: 'usage text', conclusion: 'conclusion text' }}
        experiment={
          <>
            <label>
              Fixture input
              <textarea value={text} onChange={(event) => setText(event.target.value)} />
            </label>
            <button type="button" onClick={() => setResult(`length=${text.length}`)}>
              Run fixture
            </button>
            {result ? <output>{result}</output> : null}
          </>
        }
        resultKind={resultKind}
        underTheHood="code reference"
      />
    </>
  )
}

const sectionHeadings = () => screen.getAllByRole('heading', { level: 2 }).map((heading) => heading.textContent)

describe('LabLayout', () => {
  it('shows the educational sections before the controls, in English', () => {
    stubBrowserLanguages('en-US')

    renderWithProviders(<FixtureLab />)

    // The introductory text has no visible heading; then come exactly two cards: Experiment and Under the hood.
    expect(sectionHeadings()).toEqual(['Experiment', 'Under the hood'])
    // "About this lab" is one continuous text: introduction, usage, conclusion — no subtopics, no card.
    // It keeps an accessible name so screen readers can still find it as a region.
    const about = screen.getByRole('region', { name: 'About this lab' })
    // Every lab has a one-sentence subtitle right below the title and before the About text,
    // in the same size as the body text.
    const title = screen.getByRole('heading', { level: 1, name: 'Fixture lab' })
    const subtitle = screen.getByTestId('lab-subtitle')
    expect(subtitle).toHaveTextContent('Fixture question?')
    expect(title.nextElementSibling).toBe(subtitle)
    expect(subtitle.compareDocumentPosition(about) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    expect(subtitle).toHaveClass('text-base')
    expect(about).not.toHaveClass('border')
    const experimentCard = screen.getByRole('region', { name: 'Experiment' })
    expect(about.compareDocumentPosition(experimentCard) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    // Everything needed for the experiment (input, controls, results) is in that one card.
    expect(within(experimentCard).getByLabelText('Fixture input')).toBeInTheDocument()
    expect(within(experimentCard).getByRole('button', { name: 'Run fixture' })).toBeInTheDocument()
    const paragraphs = [...screen.getByTestId('lab-about-text').querySelectorAll('p')].map((p) => p.textContent)
    expect(paragraphs).toEqual(['introduction text', 'usage text', 'conclusion text'])
    expect(within(about).queryAllByRole('heading', { level: 3 })).toHaveLength(0)
    expect([...about.querySelectorAll('[data-about-part]')].map((el) => el.getAttribute('data-about-part'))).toEqual([
      'introduction',
      'usage',
      'conclusion',
    ])
  })

  it('shows the same section order in Brazilian Portuguese', () => {
    stubBrowserLanguages('pt-BR')

    renderWithProviders(<FixtureLab />)

    expect(sectionHeadings()).toEqual(['Experimento', 'Por dentro do código'])
    expect(within(screen.getByRole('region', { name: 'Sobre este lab' })).getByText('usage text')).toBeInTheDocument()
  })

  it('renders rich content (paragraph + bullet list) in a part of "About this lab" without nesting it in a <p>', () => {
    stubBrowserLanguages('en-US')

    renderWithProviders(
      <LabLayout
        title="Rich fixture"
        subtitle="Rich question?"
        about={{
          introduction: (
            <>
              <p>lead sentence</p>
              <ul>
                <li>
                  <strong>Option A</strong>: pros and cons
                </li>
              </ul>
            </>
          ),
          usage: 'usage text',
          conclusion: 'conclusion text',
        }}
        experiment={null}
        resultKind="measured"
        underTheHood={null}
      />,
    )

    const introduction = screen.getByTestId('lab-about-text').querySelector('[data-about-part="introduction"]')!
    expect(introduction.querySelector('p ul, p p')).toBeNull()
    expect(within(introduction as HTMLElement).getByRole('listitem')).toHaveTextContent('Option A: pros and cons')
  })

  it.each([
    ['en-US', 'Experiment', 'Simulation: illustrative values, not a real measurement.'],
    ['pt-BR', 'Experimento', 'Simulação: valores ilustrativos, não uma medição real.'],
  ] as const)('labels only simulations, so a result without a label is real (%s)', (language, card, label) => {
    stubBrowserLanguages(language)

    const { unmount } = renderWithProviders(<FixtureLab resultKind="simulated" />)
    expect(within(screen.getByRole('region', { name: card })).getByText(label)).toBeInTheDocument()
    unmount()

    renderWithProviders(<FixtureLab resultKind="measured" />)
    expect(document.querySelector('[data-result-kind]')).toBeNull()
    expect(document.body).not.toHaveTextContent(/measurement|medição|simula/i)
    // The experiment comes right after the title of the card.
    const heading = within(screen.getByRole('region', { name: card })).getByRole('heading', { level: 2 })
    expect(heading.nextElementSibling).toContainElement(screen.getByLabelText('Fixture input'))
  })

  it('keeps the learner input and results when the language changes', async () => {
    stubBrowserLanguages('en-US')
    const user = userEvent.setup()
    renderWithProviders(<FixtureLab />)

    const rawInput = 'Olá, mundo!\n  Raw text with   spaces 🙂'
    await user.type(screen.getByLabelText('Fixture input'), rawInput)
    await user.click(screen.getByRole('button', { name: 'Run fixture' }))
    const resultBefore = screen.getByRole('status').textContent

    await user.selectOptions(screen.getByLabelText('Language'), 'pt-BR')

    expect(screen.getByRole('region', { name: 'Sobre este lab' })).toBeInTheDocument()
    expect(screen.getByLabelText('Fixture input')).toHaveValue(rawInput)
    expect(screen.getByRole('status').textContent).toBe(resultBefore)
  })
})

describe('Lab states', () => {
  it('renders translated loading and error states', async () => {
    stubBrowserLanguages('pt-BR')
    const user = userEvent.setup()
    let retried = false

    renderWithProviders(
      <>
        <LoadingState />
        <ErrorState message="REQUEST_FAILED" onRetry={() => (retried = true)} />
      </>,
    )

    expect(screen.getByRole('status')).toHaveTextContent('Carregando…')
    expect(screen.getByRole('alert')).toHaveTextContent('Algo deu errado')
    expect(screen.getByRole('alert')).toHaveTextContent('REQUEST_FAILED')
    await user.click(screen.getByRole('button', { name: 'Tentar novamente' }))
    expect(retried).toBe(true)
  })
})
