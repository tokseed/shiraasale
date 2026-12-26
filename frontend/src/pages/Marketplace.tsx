import { useState, type FormEvent } from 'react'
import { Link } from '../hooks/navigation'
import { useRequest } from '../hooks/useRequest'
import { mutate } from '../services/api'
import type { Account } from '../types/catalog'

type Item = { id: number; name: string }

export function FavoritesPage({ account, openAuth }: { account: Account | null; openAuth: () => void }) {
  return <main className="frame inner-page"><h1>Избранное</h1>
    {account ? <Favorites /> : <button className="solid" onClick={openAuth}>Войти</button>}
  </main>
}

function Favorites() {
  const { result, retry } = useRequest<Item[]>('/marketplace/favorites')
  const [error, setError] = useState('')
  const [pending, setPending] = useState(false)
  return <>
    {result.state === 'loading' && <p role="status">Загружаем избранное…</p>}
    {result.state === 'error' && <p role="alert">Избранное недоступно. <button onClick={retry}>Повторить</button></p>}
    {error && <p role="alert">{error}</p>}
    {result.state === 'ready' && (result.data.length === 0 ? <p>В избранном пока ничего нет.</p> :
      <ul className="listing-list">{result.data.map(item => <li key={item.id}>
        <Link href={'/products/' + item.id}>{item.name}</Link>
        <button className="text-button" disabled={pending} onClick={async () => {
          setPending(true)
          setError('')
          try { await mutate('/marketplace/favorites/' + item.id, 'DELETE'); retry() }
          catch (failure) { setError((failure as Error).message) }
          finally { setPending(false) }
        }}>Убрать</button>
      </li>)}</ul>)}
  </>
}

export function PurchaseInbox() {
  const { result, retry } = useRequest<(Item & { buyerName: string; buyerEmail: string })[]>('/marketplace/purchase-requests')
  return <section><h2>Запросы на покупку</h2>
    {result.state === 'loading' && <p role="status">Загружаем запросы…</p>}
    {result.state === 'error' && <p role="alert">Запросы недоступны. <button onClick={retry}>Повторить</button></p>}
    {result.state === 'ready' && (result.data.length ? <ul className="listing-list">{result.data.map(item =>
      <li key={item.id + ':' + item.buyerEmail}><Link href={'/products/' + item.id}>{item.name}</Link>
        <a href={'mailto:' + encodeURIComponent(item.buyerEmail)}>{item.buyerName} · {item.buyerEmail}</a></li>)}</ul>
      : <p>Запросов пока нет.</p>)}
  </section>
}

export function ResetPasswordPage({ openAuth }: { openAuth: () => void }) {
  const [notice, setNotice] = useState('')
  const [done, setDone] = useState(false)
  const [busy, setBusy] = useState(false)
  const params = new URLSearchParams(location.hash.slice(1))
  const email = params.get('email')
  const token = params.get('token')
  async function reset(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy) return
    const values = Object.fromEntries(new FormData(event.currentTarget))
    if (values.password !== values.confirmPassword) { setNotice('Пароли не совпадают.'); return }
    setNotice('')
    setBusy(true)
    try {
      await mutate('/auth/reset-password', 'POST', { ...values, email, token })
      history.replaceState(null, '', '/reset-password')
      setDone(true)
    } catch (failure) { setNotice((failure as Error).message) }
    finally { setBusy(false) }
  }
  return <main className="frame inner-page"><h1>Новый пароль</h1>
    {done ? <><p role="status">Пароль изменён.</p><button className="solid" onClick={openAuth}>Войти</button></>
      : !email || !token ? <p role="alert">Откройте ссылку из письма для восстановления пароля.</p>
      : <form className="form" onSubmit={reset}>
        <label>Новый пароль<input name="password" type="password" autoComplete="new-password" required minLength={10} maxLength={128} /></label>
        <label>Повторите пароль<input name="confirmPassword" type="password" autoComplete="new-password" required maxLength={128} /></label>
        {notice && <p role="alert">{notice}</p>}
        <button className="solid" disabled={busy}>{busy ? 'Сохраняем…' : 'Сохранить пароль'}</button>
      </form>}
  </main>
}
