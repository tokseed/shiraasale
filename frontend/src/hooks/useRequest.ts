import { useEffect, useState } from 'react'
import { request } from '../services/api'

type Result<T> = { state: 'loading' } | { state: 'error'; error: unknown } | { state: 'ready'; data: T; total: number }

export function useRequest<T>(path: string, revision = 0) {
  const [attempt, setAttempt] = useState(0)
  const [result, setResult] = useState<Result<T>>({ state: 'loading' })

  useEffect(() => {
    const controller = new AbortController()
    setResult({ state: 'loading' })
    request<T>(path, { signal: controller.signal }).then(
      value => { if (!controller.signal.aborted) setResult({ state: 'ready', ...value }) },
      error => { if (!controller.signal.aborted) setResult({ state: 'error', error }) },
    )
    return () => controller.abort()
  }, [path, attempt, revision])

  return { result, retry: () => setAttempt(value => value + 1) }
}
