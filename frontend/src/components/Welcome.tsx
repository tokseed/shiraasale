import { useEffect, useRef, useState } from 'react'
import blunt from '../../../images/originals/hero-single-blunt.png'
import lighterClosed from '../artwork/intro-lighter-closed.png'
import lighterOpen from '../artwork/intro-lighter-open.png'

const key = 'tokseed.lighter-intro-shown'

function shouldOpen() {
  if (matchMedia('(prefers-reduced-motion: reduce)').matches) return false
  try { return sessionStorage.getItem(key) !== 'true' } catch { return true }
}

export function Welcome() {
  const [visible, setVisible] = useState(shouldOpen)
  const dialog = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    if (!visible) return
    dialog.current?.showModal()
    try { sessionStorage.setItem(key, 'true') } catch { /* Storage can be disabled. */ }
    const timer = window.setTimeout(() => setVisible(false), 3400)
    return () => window.clearTimeout(timer)
  }, [visible])

  if (!visible) return null
  return <dialog ref={dialog} className="welcome-overlay" aria-label="Приветствие"
    onCancel={event => { event.preventDefault(); setVisible(false) }}>
    <div className="welcome-artwork">
      <img className="welcome-blunt" src={blunt} width={1486} height={888} alt="" />
      <svg className="welcome-effects" viewBox="0 0 1486 888" aria-hidden="true">
        <g className="welcome-lighter">
          <g transform="translate(1090 700) scale(2.7945) translate(-1090 -700)">
            <image className="welcome-lighter-closed" href={lighterClosed} x="1018" y="669" width="216" height="241" />
            <image className="welcome-lighter-open" href={lighterOpen} x="1008" y="603" width="231" height="305" />
          </g>
        </g>
        <g transform="translate(1090 700) scale(1.5) translate(-1090 -700)">
          <path className="welcome-flame" d="M1090 700c-24-11-25-30-10-49 10-12 20-23 23-45 21 21 22 42 13 54 11-2 17-11 20-21 7 30-12 59-46 61Z" />
        </g>
        <path className="welcome-ember" d="M1130 636q15 9 23 25" />
        <path className="welcome-smoke" d="M1142 643c47-45 31-87-15-116s-79-70-34-119 54-91 22-131" />
        <path className="welcome-smoke welcome-smoke-late" d="M1152 646c-25-45-3-79 32-108s31-77 0-108-27-70 5-105" />
      </svg>
    </div>
  </dialog>
}
