interface Problem { detail?: string; title?: string; errors?: Record<string, string[]> }

export class ApiError extends Error {
  constructor(public readonly status: number, message: string) { super(message) }
}

export const lostSessionEvent = 'tokseed:session-expired'

export async function request<T>(path: string, options: RequestInit = {}) {
  let response: Response
  try {
    response = await fetch('/api' + path, { ...options, credentials: 'same-origin', cache: 'no-store' })
  } catch (error) {
    if (options.signal?.aborted) throw error
    throw new ApiError(0, 'Нет соединения с сервером.')
  }

  const json = response.headers.get('Content-Type')?.includes('json')
  if (!response.ok) {
    const problem = json ? await response.json().catch(() => null) as Problem | null : null
    if (response.status === 401 && path !== '/auth/login' && path !== '/auth/me')
      window.dispatchEvent(new Event(lostSessionEvent))
    const messages: Record<number, string> = {
      401: path === '/auth/login' ? 'Проверьте электронную почту и пароль.' : 'Сессия истекла. Войдите снова.',
      409: path === '/auth/register' ? 'Этот адрес уже зарегистрирован.' : 'Запрос конфликтует с текущими данными.',
      429: 'Слишком много попыток. Попробуйте через минуту.',
      502: 'API недоступен. Проверьте запуск backend.',
      503: 'Сервис временно недоступен.',
    }
    const error = Object.values(problem?.errors ?? {}).flat().join(' ')
    throw new ApiError(response.status, messages[response.status] || (response.status >= 500
      ? 'Сервер не смог обработать запрос.' : error || problem?.detail || 'Запрос не выполнен.'))
  }

  if (response.status === 204) return { data: undefined as T, total: 0 }
  if (!json) throw new ApiError(502, 'Получен ответ сайта вместо JSON API. Проверьте адрес backend.')
  const data = await response.json().catch(() => { throw new ApiError(502, 'API вернул некорректный JSON.') }) as T
  if (/^\/products(?:\?|\/mine$)/.test(path) && !Array.isArray(data))
    throw new ApiError(502, 'API вернул неожиданный формат каталога.')
  return { data, total: Number(response.headers.get('X-Total-Count')) }
}

export async function mutate<T>(path: string, method: string, body?: unknown) {
  const { data } = await request<{ token: string }>('/auth/csrf')
  const headers: Record<string, string> = { 'X-CSRF-TOKEN': data.token }
  const form = body instanceof FormData
  if (body !== undefined && !form) headers['Content-Type'] = 'application/json'
  return (await request<T>(path, { method, headers, body: form ? body : JSON.stringify(body) })).data
}
