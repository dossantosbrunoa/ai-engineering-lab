// React renders MathML, but its types do not include these elements. Only the ones the project uses are here.
import type { DetailedHTMLProps, HTMLAttributes } from 'react'

type MathMLProps = DetailedHTMLProps<HTMLAttributes<MathMLElement>, MathMLElement>

declare module 'react' {
  namespace JSX {
    interface IntrinsicElements {
      /** `displaystyle="true"` keeps the numbers in a fraction at the same size as the text around it. */
      math: MathMLProps & { displaystyle?: 'true' | 'false' }
      mrow: MathMLProps
      mfrac: MathMLProps
      mn: MathMLProps
      mo: MathMLProps
      mtext: MathMLProps
      /** An identifier (a variable such as N or b), in italics. */
      mi: MathMLProps
      /** A base with a subscript, as in k1. */
      msub: MathMLProps
    }
  }
}
