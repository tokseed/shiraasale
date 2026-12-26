import { PurchaseInbox } from './Marketplace'
import { Icon } from '../components/Sketch'
import { Link } from '../hooks/navigation'
import { useRequest } from '../hooks/useRequest'
import { mutate } from '../services/api'
import { priceLabel, type Account, type Category, type Product } from '../types/catalog'
import { useState, type FormEvent } from 'react'

export function AccountPage({ account, openAuth, signedOut, updated }: {
  account: Account | null; openAuth: () => void; signedOut: () => void; updated: (user: Account) => void
}) {
  if (!account) return <main className="frame inner-page">
    <h1>Личный кабинет</h1><button className="solid" onClick={openAuth}>Войти</button>
  </main>
  return <Listings account={account} signedOut={signedOut} updated={updated} />
}

function Listings({ account, signedOut, updated }: { account: Account; signedOut: () => void; updated: (user: Account) => void }) {
  const { result, retry } = useRequest<Product[]>('/products/mine')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [profileSaved, setProfileSaved] = useState(false)

  async function change(action: () => Promise<unknown>) {
    setError('')
    setBusy(true)
    try { await action() }
    catch (failure) { setError(failure instanceof Error ? failure.message : 'Повторите попытку.') }
    finally { setBusy(false) }
  }

  return <main className="frame inner-page">
    <div className="page-heading"><div><h1>Мои объявления</h1><p className="muted">{account.email}</p></div>
      <button className="outlined" disabled={busy} onClick={() => void change(async () => {
        await mutate('/auth/logout', 'POST')
        signedOut()
      })}>Выйти</button></div>
    <form className="form" onSubmit={event => {
      event.preventDefault()
      const name = String(new FormData(event.currentTarget).get('name') ?? '').trim()
      setProfileSaved(false)
      void change(async () => {
        updated(await mutate<Account>('/auth/me', 'PUT', { name }))
        setProfileSaved(true)
      })
    }}>
      <label>Имя профиля<input name="name" defaultValue={account.name} required maxLength={60} /></label>
      <button className="outlined" disabled={busy}>Сохранить имя</button>
      {profileSaved && <p role="status">Имя обновлено.</p>}
    </form>
    <p><Link href="/favorites">Избранное</Link></p>
    <Link href="/sell" className="back"><Icon kind="plus" /> Новое объявление</Link>
    {error && <p role="alert">{error}</p>}
    {result.state === 'loading' && <p role="status">Загружаем объявления…</p>}
    {result.state === 'error' && <p role="alert">Объявления не загрузились. <button onClick={retry}>Повторить</button></p>}
    {result.state === 'ready' && (result.data.length === 0 ? <p>У вас пока нет объявлений.</p> :
      <ul className="listing-list">{result.data.map(item => <li key={item.id}>
        <Link href={'/products/' + item.id}>{item.name}</Link>
        <span>{priceLabel(item.price)} · {item.status === 'Sold' ? 'Продано' : 'Активно'}</span>
        <Link href={'/sell/' + item.id}>Редактировать</Link>
        <button className="text-button" disabled={busy} onClick={() => {
          if (window.confirm('Удалить объявление?')) void change(async () => {
            await mutate('/products/' + item.id, 'DELETE')
            retry()
          })
        }}>Удалить</button>
      </li>)}</ul>)}
    <PurchaseInbox />
    {account.administrator && <CategoryManager />}
  </main>
}

function CategoryManager() {
  const { result, retry } = useRequest<Category[]>('/categories')
  const [selected, setSelected] = useState<Category>()
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  async function change(method: 'POST' | 'PUT' | 'DELETE', id?: number, data?: Record<string, FormDataEntryValue>) {
    setError('')
    setBusy(true)
    try {
      await mutate('/categories' + (id ? '/' + id : ''), method, data)
      setSelected(undefined)
      retry()
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : 'Повторите попытку.')
    } finally { setBusy(false) }
  }

  return <section className="category-manager">
    <h2>Категории</h2>
    <form className="form" key={selected?.id ?? 'new'} onSubmit={event => {
      event.preventDefault()
      const form = event.currentTarget
      const data = Object.fromEntries(new FormData(form))
      void change(selected ? 'PUT' : 'POST', selected?.id, data).then(() => form.reset())
    }}>
      <label>Название<input name="name" required maxLength={100} defaultValue={selected?.name} /></label>
      <label>Описание<input name="description" maxLength={500} defaultValue={selected?.description ?? ''} /></label>
      <button className="solid" disabled={busy}>{selected ? 'Сохранить категорию' : 'Добавить категорию'}</button>
      {selected && <button type="button" className="text-button" onClick={() => setSelected(undefined)}>Отмена</button>}
    </form>
    {error && <p role="alert">{error}</p>}
    {result.state === 'error' && <p role="alert">Категории не загрузились. <button onClick={retry}>Повторить</button></p>}
    {result.state === 'ready' && <ul className="listing-list">{result.data.map(category => <li key={category.id}>
      <span>{category.name}</span>
      <button className="text-button" onClick={() => setSelected(category)}>Редактировать</button>
      <button className="text-button" disabled={busy} onClick={() => {
        if (window.confirm('Удалить категорию?')) void change('DELETE', category.id)
      }}>Удалить</button>
    </li>)}</ul>}
  </section>
}

export function ListingPage({ id, account, openAuth }: { id?: string; account: Account | null; openAuth: () => void }) {
  return <main className="frame inner-page">
    <h1>{id ? 'Редактировать объявление' : 'Продать вещь'}</h1>
    {!account ? <button className="solid" onClick={openAuth}>Войти</button>
      : id ? <ExistingListing id={id} account={account} /> : <ListingEditor />}
  </main>
}

function ExistingListing({ id, account }: { id: string; account: Account }) {
  const { result } = useRequest<Product>('/products/' + id)
  if (result.state === 'loading') return <p role="status">Загружаем объявление…</p>
  if (result.state === 'error') return <p role="alert">Объявление недоступно.</p>
  if (result.data.sellerId !== account.id) return <p role="alert">Это объявление принадлежит другому продавцу.</p>
  return <ListingEditor item={result.data} />
}

function ListingEditor({ item }: { item?: Product }) {
  const { result: categories } = useRequest<Category[]>('/categories')
  const [id, setId] = useState(item?.id)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [saved, setSaved] = useState(false)

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBusy(true)
    setSaved(false)
    setError('')
    const data = new FormData(event.currentTarget)
    const photo = data.get('file')
    data.delete('file')
    const values = { ...Object.fromEntries(data), categoryId: Number(data.get('categoryId')), price: Number(data.get('price')) }
    if (photo instanceof File && photo.size > 5 * 1024 * 1024) {
      setError('Фото должно быть не больше 5 МиБ.')
      setBusy(false)
      return
    }

    try {
      let productId = id
      if (productId) await mutate('/products/' + productId, 'PUT', values)
      else {
        const created = await mutate<Product>('/products', 'POST', values)
        productId = created.id
        setId(productId)
      }
      if (photo instanceof File && photo.size) {
        const upload = new FormData()
        upload.set('file', photo)
        await mutate('/products/' + productId + '/photo', 'POST', upload)
      }
      setSaved(true)
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : 'Повторите попытку.')
    } finally { setBusy(false) }
  }

  return <form className="form listing-form" onSubmit={save}>
    <label>Название<input name="name" required maxLength={100} defaultValue={item?.name} /></label>
    <label>Описание<textarea name="description" required maxLength={2000} rows={5} defaultValue={item?.description} /></label>
    <label>Цена, €<input name="price" type="number" required min=".01" max="9999999999.99" step=".01" defaultValue={item?.price} /></label>
    <label>Категория<select name="categoryId" required defaultValue={item?.categoryId ?? ''}>
      <option value="">Выберите категорию</option>
      {categories.state === 'ready' && categories.data.map(category => <option value={category.id} key={category.id}>{category.name}</option>)}
    </select></label>
    {categories.state === 'error' && <p role="alert">Список категорий недоступен.</p>}
    <label>Состояние<select name="condition" defaultValue={item?.condition ?? 'Used'}>
      <option value="Used">Б/у</option><option value="New">Новое</option>
    </select></label>
    <label>Статус<select name="status" defaultValue={item?.status ?? 'Active'}>
      <option value="Active">Активно</option><option value="Sold">Продано</option>
    </select></label>
    <label>Фото<input name="file" type="file" accept="image/jpeg,image/png,image/webp" /></label>
    {error && <p role="alert">{id && 'Объявление доступно в личном кабинете. '}{error}</p>}
    {saved && <p role="status">Объявление сохранено. <Link href={'/products/' + id}>Посмотреть</Link></p>}
    <button className="solid" disabled={busy || categories.state !== 'ready'}>{id ? 'Сохранить' : 'Опубликовать'}</button>
  </form>
}
