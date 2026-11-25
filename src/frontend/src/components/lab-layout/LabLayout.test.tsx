import { screen } from '@testing-library/react'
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
        learn={{ concept: 'concept text', whyItMatters: 'why text', example: 'example text' }}
        experiment={{
          question: 'question text',
          whatToChange: 'change text',
          whatToObserve: 'observe text',
          limitations: 'limitations text',
        }}
        input={
          <label>
            Fixture input
            <textarea value={text} onChange={(event) => setText(event.target.value)} />
          </label>
        }
        configuration={
          <button type="button" onClick={() => setResult(`length=${text.length}`)}>
            Run fixture
          </button>
        }
        results={result ? <output>{result}</output> : null}
        resultKind={resultKind}
        underTheHood="code reference"
        questions="question list"
      />
    </>
  )
}

const sectionHeadings = () => screen.getAllByRole('heading', { level: 2 }).map((heading) => heading.textContent)

describe('LabLayout', () => {
  it('shows the educational sections before the controls, in English', () => {
    stubBrowserLanguages('en-US')

    renderWithProviders(<FixtureLab />)

    expect(sectionHeadings()).toEqual([
      'What you will learn',
      'The experiment',
      'Input',
      'Configuration',
      'Processing and results',
      'Under the hood',
      'Questions to explore',
    ])
    expect(screen.getByText('In everyday words')).toBeInTheDocument()
    expect(screen.getByText('Why it matters')).toBeInTheDocument()
    expect(screen.getByText('A small example')).toBeInTheDocument()
    expect(screen.getByText('What this experiment cannot prove')).toBeInTheDocument()
    expect(screen.getByText(/^Real measurement/)).toBeInTheDocument()
  })

  it('shows the same section order in Brazilian Portuguese', () => {
    stubBrowserLanguages('pt-BR')

    renderWithProviders(<FixtureLab />)

    expect(sectionHeadings()).toEqual([
      'O que você vai aprender',
      'O experimento',
      'Entrada',
      'Configuração',
      'Processamento e resultados',
      'Por dentro do código',
      'Perguntas para explorar',
    ])
    expect(screen.getByText('O que este experimento não consegue provar')).toBeInTheDocument()
  })

  it('labels simulated results clearly', () => {
    stubBrowserLanguages('en-US')

    renderWithProviders(<FixtureLab resultKind="simulated" />)

    expect(screen.getByText(/^Simulation: illustrative values/)).toBeInTheDocument()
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

    expect(screen.getByRole('heading', { name: 'O que você vai aprender' })).toBeInTheDocument()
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
