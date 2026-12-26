import { StrictMode, useEffect, useRef, useState } from 'react'
import { createRoot } from 'react-dom/client'
import { AuthDialog } from './components/AuthDialog'
import { Header } from './components/Header'
import { Welcome } from './components/Welcome'
import { Line } from './components/Sketch'
import { Link, navigate, useLocation } from './hooks/navigation'
import { AccountPage, ListingPage } from './pages/AccountPage'
import { Catalog } from './pages/Catalog'
import { FavoritesPage, ResetPasswordPage } from './pages/Marketplace'
import { ProductPage } from './pages/ProductPage'
import { ApiError, lostSessionEvent, request } from './services/api'
import type { Account } from './types/catalog'
import './styles/site.css'

function App() {
  const { pathname } = useLocation()
  const [account, setAccount] = useState<Account | null>(null)
  const [auth, setAuth] = useState(false)
  const [restoring, setRestoring] = useState(true)
  const [notice, setNotice] = useState('')
  const continuation = useRef<((user: Account) => void) | null>(null)
  const openAuth = (resume?: (user: Account) => void) => {
    continuation.current = resume ?? null
    setAuth(true)
  }

  useEffect(() => {
    const controller = new AbortController()
    const expire = () => { setAccount(null); setNotice('Сессия истекла. Войдите снова.') }
    window.addEventListener(lostSessionEvent, expire)
    request<Account>('/auth/me', { signal: controller.signal }).then(
      result => { if (!controller.signal.aborted) setAccount(result.data) },
      error => {
        if (!controller.signal.aborted && !(error instanceof ApiError && error.status === 401))
          setNotice('Не удалось проверить сессию.')
      },
    ).finally(() => { if (!controller.signal.aborted) setRestoring(false) })
    return () => { controller.abort(); window.removeEventListener(lostSessionEvent, expire) }
  }, [])


  const product = /^\/products\/(\d+)\/?$/.exec(pathname)
  const listing = /^\/sell(?:\/(\d+))?\/?$/.exec(pathname)

  let page = <main className="frame inner-page"><h1>Страница не найдена</h1><Link href="/">К каталогу</Link></main>
  if (pathname === '/') page = <Catalog />
  else if (product) page = <ProductPage key={product[1]} id={product[1]} account={account} openAuth={openAuth} />
  else if (pathname === '/reset-password') page = <ResetPasswordPage openAuth={() => openAuth()} />
  else if (restoring && (listing || pathname === '/account' || pathname === '/favorites'))
    page = <main className="frame inner-page"><p role="status">Проверяем сессию…</p></main>
  else if (pathname === '/favorites') page = <FavoritesPage account={account} openAuth={() => openAuth()} />
  else if (listing) page = <ListingPage key={pathname} id={listing[1]} account={account} openAuth={() => openAuth()} />
  else if (pathname === '/account') page = <AccountPage account={account} openAuth={() => openAuth()} updated={setAccount}
    signedOut={() => { setAccount(null); setNotice(''); navigate('/') }} />
  else if (pathname === '/about') page = <main className="frame inner-page">
    <h1>О магазине</h1><p>Независимый маркетплейс новых вещей и вещей с историей.</p><Link href="/">К каталогу</Link>
  </main>

  return <>
    <Header account={account} onAccount={() => {
      navigate('/account')
      if (!restoring && !account) openAuth()
    }} />
    {notice && <p className="frame session-notice" role="status">{notice}</p>}
    {page}
    <footer><Line wide /><img src="/assets/branding/signature.png" alt="by tokseed" /></footer>
    <Welcome />
    {auth && <AuthDialog close={() => { continuation.current = null; setAuth(false) }} signedIn={(user, registered) => {
      setAccount(user)
      setNotice(registered ? 'Аккаунт создан. Вы вошли.' : '')
      setAuth(false)
      const resume = continuation.current
      continuation.current = null
      resume?.(user)
    }} />}

  </>
}

createRoot(document.getElementById('root')!).render(<StrictMode><App /></StrictMode>)
