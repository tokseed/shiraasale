import { Link } from '../hooks/navigation'
import { conditionLabel, priceLabel, type Product } from '../types/catalog'

export function ProductImage({ product, eager = false }: { product: Product; eager?: boolean }) {
  const demo = product.imageUrl?.match(/^\/assets\/generated\/(jacket|headphones|chair|bag)\.png$/)?.[1]
  return <div className={'product-image' + (demo ? ' demo-photo demo-' + demo : '')}>
    {product.imageUrl ? <img src={product.imageUrl} alt={product.name} loading={eager ? 'eager' : 'lazy'} />
      : <span>Фото отсутствует</span>}
    {product.status === 'Sold' && <span className="sold-mark">Продано</span>}
  </div>
}

export function ProductCard({ product, accent }: { product: Product; accent?: 'left' | 'right' }) {
  return <Link href={'/products/' + product.id} className="product-card">
    {accent && <img className={'card-rays ' + accent} src={'/assets/generated/rays-' + accent + '.png'} alt="" />}
    <ProductImage product={product} />
    <div className="card-title">{product.name}</div>
    <div className="card-price">{priceLabel(product.price)}</div>
    <div className="muted">{conditionLabel(product.condition)}</div>
  </Link>
}
