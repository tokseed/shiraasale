// Run with Playwright available and frontend plus backend running. See README.
import { chromium, request } from 'playwright'
import assert from 'node:assert/strict'
import { mkdir } from 'node:fs/promises'

const origin = process.env.TOKSEED_UI_URL || 'http://localhost:5173'
const browser = await chromium.launch()
try {
  const page = await browser.newPage({ viewport: { width: 1440, height: 900 }, reducedMotion: 'reduce' })
  const screenshots = process.env.TOKSEED_SCREENSHOTS
  if (screenshots) await mkdir(screenshots, { recursive: true })
  const shot = async name => { if (screenshots) await page.screenshot({ path: screenshots + '/' + name + '.png', fullPage: true }) }
  const header = async () => {
    await page.locator('.site-header').waitFor()
    assert.equal(await page.locator('.site-header').count(), 1)
    assert.equal(await page.locator('.site-header .logo').count(), 1)
    assert.equal(await page.getByRole('button', { name: 'Меню', exact: true }).count(), 1)
    assert.equal(await page.locator('.heart-button').count(), 1)
    assert.equal(await page.locator('.touch-bar').count(), 0)
  }

  await page.goto(origin)
  await header()
  await page.locator('.product-card').first().waitFor()
  await shot('home')
  for (let index = 0; index < 3; index++) { await page.reload(); await header() }
  await page.locator('.site-header').evaluate(node => { node.dataset.qaMounted = 'original' })
  await page.getByRole('link', { name: 'Новые', exact: true }).click()
  assert.match(page.url(), /condition=New/)
  await page.getByRole('link', { name: 'Б/у', exact: true }).click()
  await page.goBack()
  await page.waitForURL(/condition=New/)
  await page.getByRole('link', { name: 'Все вещи' }).click()
  await page.getByRole('button', { name: 'Меню', exact: true }).click()
  await page.getByRole('link', { name: 'Избранное', exact: true }).waitFor()
  await page.keyboard.press('Escape')
  await page.getByRole('link', { name: 'Избранное', exact: true }).waitFor({ state: 'hidden' })
  await page.getByRole('link', { name: 'Продать', exact: true }).click()
  assert.equal(await page.locator('.site-header').getAttribute('data-qa-mounted'), 'original')
  await header()
  await page.getByRole('button', { name: 'Войти', exact: true }).click()
  await shot('login')
  await page.getByRole('button', { name: 'Создать аккаунт' }).click()
  await shot('register')
  const mail = 'ui-' + Date.now() + '@example.test'
  const password = 'ExampleBuyer123'
  await page.getByLabel('Имя', { exact: true }).fill('QA')
  await page.getByLabel('Эл. почта').fill(mail)
  await page.getByLabel('Пароль', { exact: true }).fill(password)
  await page.getByLabel('Повторите пароль').fill(password)
  await page.getByRole('button', { name: 'Зарегистрироваться' }).click()
  await page.getByRole('button', { name: 'Опубликовать' }).waitFor()
  await page.reload()
  await header()
  await page.getByRole('button', { name: 'Опубликовать' }).waitFor()
  const seller = await request.newContext({ baseURL: origin })
  try {
    let csrf = (await (await seller.get('/api/auth/csrf')).json()).token
    const signedUp = await seller.post('/api/auth/register', {
      headers: { 'X-CSRF-TOKEN': csrf },
      data: { name: 'Visual QA seller', email: 'seller-' + mail, password, confirmPassword: password },
    })
    assert.equal(signedUp.status(), 201)
    csrf = (await (await seller.get('/api/auth/csrf')).json()).token
    const categories = await (await seller.get('/api/categories')).json()
    const listing = await seller.post('/api/products', {
      headers: { 'X-CSRF-TOKEN': csrf },
      data: { name: 'QA listing', description: 'Browser test listing', price: 10, categoryId: categories[0].id, condition: 'Used' },
    })
    assert.equal(listing.status(), 201)
    const { id } = await listing.json()
    await page.goto(origin + '/products/' + id)
    await header()
    await page.locator('button[aria-pressed=false]').filter({ hasText: 'В избранное' }).click()
    await page.getByRole('button', { name: 'Убрать из избранного' }).waitFor()
    await page.getByRole('button', { name: 'Купить', exact: true }).click()
    await page.getByRole('button', { name: 'Отправить запрос' }).click()
    await page.getByText('Запрос отправлен продавцу.').waitFor()
    const inquiries = await (await seller.get('/api/marketplace/purchase-requests')).json()
    assert.equal(inquiries.filter(item => item.id === id).length, 1)
  } finally { await seller.dispose() }
  await page.getByRole('button', { name: 'Личный кабинет' }).click()
  await page.getByRole('button', { name: 'Выйти' }).click()
  await header()
  await page.setViewportSize({ width: 360, height: 800 })
  await page.locator('.product-card').first().waitFor()
  assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true)
  await header()
  await shot('mobile')
} finally { await browser.close() }
