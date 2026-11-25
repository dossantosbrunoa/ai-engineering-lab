import { describe, expect, it } from 'vitest'
import { resources } from './index'
import { supportedLanguages } from './languages'

type Json = string | number | boolean | null | Json[] | { [key: string]: Json }

/** Flattens nested JSON into dotted keys, e.g. { a: { b: "x" } } -> { "a.b": "x" }. */
function flatten(value: Json, prefix = ''): Record<string, Json> {
  if (value === null || typeof value !== 'object' || Array.isArray(value)) return { [prefix]: value }
  return Object.entries(value).reduce<Record<string, Json>>(
    (acc, [key, child]) => ({ ...acc, ...flatten(child, prefix ? `${prefix}.${key}` : key) }),
    {},
  )
}

const namespacesOf = (language: (typeof supportedLanguages)[number]) => Object.keys(resources[language]).sort()

describe('translation resources', () => {
  it('every supported language has the same namespaces', () => {
    const reference = namespacesOf('en-US')
    for (const language of supportedLanguages) {
      expect(namespacesOf(language), language).toEqual(reference)
    }
  })

  for (const namespace of namespacesOf('en-US')) {
    describe(`namespace "${namespace}"`, () => {
      const english = flatten(resources['en-US'][namespace as keyof (typeof resources)['en-US']] as Json)

      for (const language of supportedLanguages) {
        const translated = flatten(resources[language][namespace as keyof (typeof resources)['en-US']] as Json)

        it(`${language} has exactly the same keys as en-US`, () => {
          expect(Object.keys(translated).sort()).toEqual(Object.keys(english).sort())
        })

        it(`${language} has no empty or non-string values`, () => {
          for (const [key, text] of Object.entries(translated)) {
            expect(typeof text, key).toBe('string')
            expect((text as string).trim(), key).not.toBe('')
          }
        })

        it(`${language} uses the same {{interpolation}} placeholders as en-US`, () => {
          const placeholders = (text: Json) => String(text).match(/{{\s*\w+\s*}}/g)?.sort() ?? []
          for (const key of Object.keys(english)) {
            expect(placeholders(translated[key] ?? ''), key).toEqual(placeholders(english[key] ?? ''))
          }
        })
      }
    })
  }
})
