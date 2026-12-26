import { Artwork } from './Artwork'
import { useEffect, useRef, useState } from 'react'
import { Link, useLocation } from '../hooks/navigation'
import type { Account } from '../types/catalog'

const destinations = [['Избранное', '/favorites'], ['О магазине', '/about']]

export function Header({ account, onAccount }: { account: Account | null; onAccount: () => void }) {
  const [openAt, setOpenAt] = useState<string | null>(null)
  const area = useRef<HTMLDivElement>(null)
  const button = useRef<HTMLButtonElement>(null)
  const location = useLocation()
  const current = location.pathname
  const url = current + location.search
  const open = openAt === url

  useEffect(() => { setOpenAt(null) }, [url])

  useEffect(() => {
    if (!open) return
    const handleClick = (event: PointerEvent) => {
      if (event.target instanceof Node && !area.current?.contains(event.target)) setOpenAt(null)
    }
    const handleKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setOpenAt(null)
        button.current?.focus()
      }
    }
    document.addEventListener('pointerdown', handleClick)
    document.addEventListener('keydown', handleKey)
    return () => {
      document.removeEventListener('pointerdown', handleClick)
      document.removeEventListener('keydown', handleKey)
    }
  }, [open])

  return <header className="site-header frame">
    <div ref={area} className="menu-area" onBlur={event => {
      if (event.relatedTarget instanceof Node && !event.currentTarget.contains(event.relatedTarget)) setOpenAt(null)
    }}>
      <button ref={button} className="image-button menu-button" aria-label="Меню" aria-expanded={open}
        aria-controls="site-menu" onClick={() => setOpenAt(open ? null : url)}>
        <img src="/assets/icons/menu.png" alt="" />
      </button>
      <nav id="site-menu" aria-label="Разделы" className={'site-menu' + (open ? ' open' : '')} inert={!open}>
        {destinations.map(([label, href]) => <Link key={href} href={href} aria-current={current === href ? 'page' : undefined}
          onClick={() => setOpenAt(null)}>{href === '/about' ? <Artwork name="nav-about" label={label} /> : label}</Link>)}
      </nav>
    </div>
    <Link href="/" className="logo" aria-label="tokseed — каталог">
      <img src="/assets/branding/tokseed.png" alt="tokseed" />
    </Link>
    <button className="image-button heart-button" aria-label="Личный кабинет" onClick={onAccount}>
      <img src="/assets/icons/heart.png" alt="" />
      {account && <span className="account-dot" aria-hidden="true" />}
    </button>
  </header>
}
