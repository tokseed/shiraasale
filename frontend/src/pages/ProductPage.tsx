import { useEffect, useState } from 'react'
import { Artwork } from '../components/Artwork'
import { ApiError, mutate } from '../services/api'
import { ProductImage } from '../components/ProductCard'
import { Icon, Line } from '../components/Sketch'
import { Link } from '../hooks/navigation'
import { useRequest } from '../hooks/useRequest'
import { conditionLabel, priceLabel, type Account, type Product } from '../types/catalog'

type OpenAuth = (resume?: (user: Account) => void) => void

export function ProductPage({ id, account, openAuth }: { id: string; account: Account | null; openAuth: OpenAuth }) {
  const { result, retry } = useRequest<Product>('/products/' + id)
  return <main className="frame inner-page">
    <Link href="/" className="back"><Icon kind="back" /> К каталогу</Link>
    {result.state === 'loading' && <p role="status">Загружаем товар…</p>}
    {result.state === 'error' && <section role="alert"><p>{result.error instanceof Error && result.error.message}</p>
      <button className="outlined" onClick={retry}>Повторить</button></section>}
    {result.state === 'ready' && <div className="product-detail">
      <ProductImage product={result.data} eager />
      <section>
        <p className="muted">{result.data.categoryName} · {conditionLabel(result.data.condition)}</p>
        <h1>{result.data.name}</h1>
        <p className="detail-price">{priceLabel(result.data.price)}</p>
        <Line wide />
        <p className="product-description">{result.data.description}</p>
        {result.data.sellerId && <Seller id={id} />}
        <ProductActions product={result.data} account={account} openAuth={openAuth} />
      </section>
    </div>}
  </main>
}


function Seller({ id }: { id: string }) {
  const { result } = useRequest<{ name: string }>('/products/' + id + '/seller')
  return result.state === 'ready' ? <p className="muted">Продавец · {result.data.name}</p> : null
}

function ProductActions({ product, account, openAuth }: { product: Product; account: Account | null; openAuth: OpenAuth }) {
  const [favoriteRevision, setFavoriteRevision] = useState(0)
  const [busy, setBusy] = useState(false)
  const [confirm, setConfirm] = useState(false)
  const [sent, setSent] = useState(false)
  const [error, setError] = useState('')
  const path = '/marketplace/favorites/' + product.id

  useEffect(() => {
    setSent(false)
  }, [account?.id, product.id])

  const purchase = product.status === 'Active' && product.sellerId && product.sellerId !== account?.id

  async function saveFavorite(value: boolean) {
    setBusy(true)
    setError('')
    try { await mutate(path, value ? 'PUT' : 'DELETE'); setFavoriteRevision(revision => revision + 1) }
    catch (failure) { setError((failure as Error).message) }
    finally { setBusy(false) }
  }

  function purchaseIntent() {
    if (account) { setConfirm(true); return }
    openAuth(user => { if (user.id !== product.sellerId) setConfirm(true) })
  }

  async function send() {
    setBusy(true)
    setError('')
    try {
      await mutate('/marketplace/purchase-requests/' + product.id, 'PUT')
      setConfirm(false)
      setSent(true)
    } catch (failure) {
      if (failure instanceof ApiError && failure.status === 409) setError('Этот товар сейчас недоступен для покупки.')
      else setError((failure as Error).message)
    } finally { setBusy(false) }
  }

  return <div className="product-actions">
    {account ? <FavoriteButton key={account.id} path={path} busy={busy} revision={favoriteRevision} onChange={saveFavorite} /> :
      <button className="outlined" disabled={busy} onClick={() => openAuth(() => { void saveFavorite(true) })}>В избранное</button>}
    {purchase && !sent && <button className="outlined purchase-button" aria-label="Купить" disabled={busy} onClick={purchaseIntent}>
      <Artwork name="action-bye" label="Купить" />
    </button>}
    {purchase && confirm && !sent && <div>
      <p>Продавец увидит ваше имя и электронную почту, чтобы связаться с вами.</p>
      <button className="solid" disabled={busy} onClick={() => void send()}>Отправить запрос</button>{' '}
      <button className="text-button" onClick={() => setConfirm(false)}>Отмена</button>
    </div>}
    {sent && <p role="status">Запрос отправлен продавцу.</p>}
    {error && <p role="alert">{error}</p>}
  </div>
}

function FavoriteButton({ path, busy, revision, onChange }: {
  path: string; busy: boolean; revision: number; onChange: (value: boolean) => Promise<void>
}) {
  const { result, retry } = useRequest<boolean>(path, revision)
  return <button className="outlined" disabled={busy || result.state === 'loading'}
    aria-pressed={result.state === 'ready' && result.data}
    onClick={() => result.state === 'error' ? retry() : void onChange(!(result.state === 'ready' && result.data))}>
    {result.state === 'error' ? 'Проверить избранное' : result.state === 'ready' && result.data ? 'Убрать из избранного' : 'В избранное'}
  </button>
}
