import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterEach, vi } from 'vitest'

// jsdom does not implement matchMedia, which the sidebar uses to detect small screens.
// The stub reports "no match"; jsdom's default window width (1024px) is treated as desktop.
if (!window.matchMedia) {
  window.matchMedia = (query: string): MediaQueryList => ({
    matches: false,
    media: query,
    onchange: null,
    addEventListener: () => {},
    removeEventListener: () => {},
    addListener: () => {},
    removeListener: () => {},
    dispatchEvent: () => false,
  })
}

// jsdom does not implement ResizeObserver, which the tooltip positioning (Radix/floating-ui) uses.
if (typeof globalThis.ResizeObserver === 'undefined') {
  class ResizeObserverStub {
    observe() {}
    unobserve() {}
    disconnect() {}
  }
  globalThis.ResizeObserver = ResizeObserverStub as unknown as typeof ResizeObserver
}

afterEach(() => {
  cleanup()
  window.localStorage.clear()
  document.cookie = 'sidebar_state=; path=/; max-age=0'
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
})
