export type Condition = 'New' | 'Used'
export type ListingStatus = 'Active' | 'Sold'

export interface Category {
  id: number
  name: string
  description: string | null
}

export interface Product {
  id: number
  name: string
  description: string
  price: number
  categoryId: number
  categoryName: string
  condition: Condition
  imageUrl: string | null
  sellerId: string | null
  status: ListingStatus
}

export interface Account {
  id: string
  name: string
  email: string
  administrator: boolean
}

export const priceLabel = (price: number) => new Intl.NumberFormat('en-IE', {
  style: 'currency', currency: 'EUR', minimumFractionDigits: Number.isInteger(price) ? 0 : 2,
}).format(price)

export const conditionLabel = (condition: Condition) => condition === 'New' ? 'Новые' : 'Б/у'
