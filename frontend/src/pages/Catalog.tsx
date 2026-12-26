import illustration from '../artwork/hero-three-monkeys.jpg'
import { Artwork } from '../components/Artwork'
import { ApiError } from '../services/api'
import { useEffect, useState, type FormEvent } from 'react'
import { Icon, Line } from '../components/Sketch'
import { ProductCard } from '../components/ProductCard'
import { Link, navigate, useLocation } from '../hooks/navigation'
import { useRequest } from '../hooks/useRequest'
import type { Category, Product } from '../types/catalog'

const pageSize = 12

export function Catalog() {
  const { searchParams } = useLocation()
  const [filters, setFilters] = useState(false)
  const [search, setSearch] = useState(searchParams.get('search') ?? '')
  const applied = searchParams.get('search') ?? ''
  const condition = searchParams.get('condition')
  const page = Math.max(1, Number(searchParams.get('page')) || 1)
  const query = new URLSearchParams([...searchParams].filter(([key]) =>
    ['condition', 'search', 'categoryId', 'minPrice', 'maxPrice', 'sort', 'page'].includes(key)))
  query.set('pageSize', String(pageSize))
  const { result, retry } = useRequest<Product[]>('/products?' + query)
  const categories = useRequest<Category[]>('/categories').result

  useEffect(() => setSearch(applied), [applied])
  const url = (changes: Record<string, string>, resetPage = true) => {
    const next = new URLSearchParams(searchParams)
    if (resetPage) next.delete('page')
    Object.entries(changes).forEach(([key, value]) => value ? next.set(key, value) : next.delete(key))
    return next.size ? '/?' + next : '/'
  }

  function applyFilters(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const fields = Object.fromEntries(new FormData(event.currentTarget)) as Record<string, string>
    const minimum = Number(fields.minPrice)
    const maximum = Number(fields.maxPrice)
    if (minimum && maximum && minimum > maximum) {
      const input = event.currentTarget.elements.namedItem('maxPrice') as HTMLInputElement
      input.setCustomValidity('Максимальная цена должна быть не ниже минимальной.')
      input.reportValidity()
      return
    }
    navigate(url(fields), false, false)
    setFilters(false)
  }

  return <main className="frame catalog">
    <div className="hero">
      <div className="hero-crop">
        <img className="hero-illustration" src={illustration} width={736} height={892} alt="Три мудрые обезьяны" />
      </div>
    </div>
    <nav className="catalog-nav" aria-label="Витрина">
      <Line />
      <div>
        {[['Все вещи', '', 'nav-all'], ['Новые', 'New', 'nav-new'], ['Б/у', 'Used', 'nav-used']].map(([label, value, art]) =>
          <Link href={url({ condition: value })} key={label} aria-label={label} aria-current={(condition ?? '') === value ? 'page' : undefined}><Artwork name={art} label={label} /></Link>)}
        <Link href="/sell" aria-label="Продать"><Artwork name="nav-trade" label="Продать" /></Link>
      </div>
      <Line />
    </nav>
    <div className="catalog-toolbar">
      <form role="search" className="search" onSubmit={event => {
        event.preventDefault()
        navigate(url({ search: search.trim() }), false, false)
      }}>
        <input aria-label="Название товара" placeholder="Поиск по названию" maxLength={100} value={search}
          onChange={event => setSearch(event.currentTarget.value)} />
        <button className="image-button" aria-label="Найти"><Icon kind="search" /></button>
      </form>
      <button className="filter-button" aria-controls="catalog-filters" aria-expanded={filters}
        onClick={() => setFilters(value => !value)}><Icon kind="filter" /> Фильтры</button>
    </div>
    {filters && <form className="filter-form" id="catalog-filters" onSubmit={applyFilters} key={searchParams.toString()}>
      <label>Категория<select name="categoryId" defaultValue={searchParams.get('categoryId') ?? ''}>
        <option value="">Все категории</option>
        {categories.state === 'ready' && categories.data.map(item => <option value={item.id} key={item.id}>{item.name}</option>)}
      </select></label>
      <label>От €<input name="minPrice" type="number" step=".01" min=".01" max="9999999999.99" defaultValue={searchParams.get('minPrice') ?? ''} /></label>
      <label>До €<input name="maxPrice" type="number" step=".01" min=".01" max="9999999999.99" defaultValue={searchParams.get('maxPrice') ?? ''}
        onInput={event => event.currentTarget.setCustomValidity('')} /></label>
      <label>Сортировка<select name="sort" defaultValue={searchParams.get('sort') ?? ''}>
        <option value="">По умолчанию</option><option value="price_asc">Дешевле</option><option value="price_desc">Дороже</option>
      </select></label>
      <button className="solid">Применить</button>
      <Link href={url({ categoryId: '', minPrice: '', maxPrice: '', sort: '' })}>Сбросить</Link>
    </form>}
    {result.state === 'loading' && <p className="state" role="status">Загружаем вещи…</p>}
    {result.state === 'error' && <div className="state" role="alert">
      <p>{result.error instanceof ApiError && result.error.status < 500 && result.error.status > 0
        ? 'Проверьте параметры каталога. ' : 'Каталог не загрузился. '}
      {result.error instanceof Error && result.error.message}</p>
      <button className="outlined" onClick={retry}>Повторить</button>
    </div>}
    {result.state === 'ready' && (result.data.length
      ? <div className="product-grid">{result.data.map((product, index) =>
          <ProductCard key={product.id} product={product} accent={index === 0 ? 'left' : index === 3 ? 'right' : undefined} />)}</div>
      : <p className="state">{['search', 'condition', 'categoryId', 'minPrice', 'maxPrice', 'page'].some(key => query.has(key)) ? 'По этим параметрам вещей нет.' : 'В каталоге пока нет товаров.'}</p>)}
    {result.state === 'ready' && (page > 1 || result.total > pageSize) &&
      <nav className="pagination" aria-label="Страницы каталога">
        {page > 1 && <Link href={url({ page: String(page - 1) }, false)}>← Назад</Link>}
        <span>{page} / {Math.max(1, Math.ceil(result.total / pageSize))}</span>
        {page * pageSize < result.total && <Link href={url({ page: String(page + 1) }, false)}>Далее →</Link>}
      </nav>}
  </main>
}
