import { Fragment } from 'react'

// LAB-006's display convention, in this feature's own copy (features do not import each other): a space inside a token
// is shown as ·, so a token that starts with a space (" blue") can be told apart from one that does not ("ul"). Only the
// display changes; the text itself is never modified.
export const spaceMarker = '·'

export function TokenText({ text }: { text: string }) {
  return (
    <>
      {Array.from(text).map((char, i) =>
        char === ' ' ? (
          // slate-600 keeps at least 4.5:1 on the boxes' backgrounds, as in LAB-007.
          <span key={i} className="text-slate-600">
            {spaceMarker}
          </span>
        ) : (
          <Fragment key={i}>{char}</Fragment>
        ),
      )}
    </>
  )
}
