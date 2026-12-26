import { useEffect, useRef, useState, type FormEvent } from 'react'
import { mutate } from '../services/api'
import { Icon } from './Sketch'
import type { Account } from '../types/catalog'

export function AuthDialog({ close, signedIn }: { close: () => void; signedIn: (user: Account, registered: boolean) => void }) {
  const dialog = useRef<HTMLDialogElement>(null)
  const submitting = useRef(false)
  const [mode, setMode] = useState<'login' | 'register' | 'forgot'>('login')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const register = mode === 'register'

  useEffect(() => {
    const element = dialog.current
    element?.showModal()
    return () => element?.close()
  }, [])

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (submitting.current) return
    setError('')
    setNotice('')
    const data = Object.fromEntries(new FormData(event.currentTarget))
    if (register && (!String(data.name).trim() || !/[A-Z]/.test(String(data.password)) ||
        !/[a-z]/.test(String(data.password)) || !/[0-9]/.test(String(data.password)))) {
      setError('Укажите имя и пароль с прописной и строчной латинской буквой и цифрой.')
      return
    }
    if (register && data.password !== data.confirmPassword) {
      setError('Пароли не совпадают.')
      return
    }
    submitting.current = true
    setBusy(true)
    try {
      if (mode === 'forgot') {
        const result = await mutate<{ message: string }>('/auth/forgot-password', 'POST', data)
        setNotice(result.message)
      } else {
        signedIn(await mutate<Account>('/auth/' + mode, 'POST', data), register)
      }
    } catch (failure) { setError(failure instanceof Error ? failure.message : 'Повторите попытку.') }
    finally { submitting.current = false; setBusy(false) }
  }

  const title = register ? 'Регистрация' : mode === 'forgot' ? 'Восстановление пароля' : 'Вход'
  function change(next: typeof mode) { setMode(next); setError(''); setNotice('') }

  return <dialog ref={dialog} className="auth-dialog" aria-label={title} aria-busy={busy}
    onCancel={event => { event.preventDefault(); if (!busy) close() }}
    onClick={event => { if (!busy && event.target === event.currentTarget) close() }}>
    <div className="auth-content">
      <button className="close-button image-button" disabled={busy} aria-label="Закрыть" onClick={close}><Icon kind="close" /></button>
      <img className="hello" src="/assets/handwritten/hello.png" alt="" />
      <h2>{title}</h2>
      <form className="form" onSubmit={submit} key={mode}>
        {register && <label>Имя<input name="name" required maxLength={60} autoComplete="nickname" /></label>}
        <label>Эл. почта<input name="email" type="email" required maxLength={254} autoComplete="email" /></label>
        {mode !== 'forgot' && <label>Пароль<input name="password" type="password" required minLength={register ? 10 : 1}
          maxLength={128} autoComplete={register ? 'new-password' : 'current-password'}
          aria-describedby={register ? 'password-hint' : undefined} /></label>}
        {register && <>
          <small id="password-hint">От 10 символов, с прописной и строчной латинской буквой и цифрой.</small>
          <label>Повторите пароль<input name="confirmPassword" type="password" required maxLength={128} autoComplete="new-password" /></label>
        </>}
        {error && <p role="alert">{error}</p>}
        {notice && <p role="status">{notice}</p>}
        <button className="solid" disabled={busy}>{busy ? 'Отправляем…' : register ? 'Зарегистрироваться' : mode === 'forgot' ? 'Запросить ссылку' : 'Войти'}</button>
      </form>
      <button className="text-button" disabled={busy} onClick={() => change(mode === 'login' ? 'register' : 'login')}>
        {mode === 'login' ? 'Создать аккаунт' : 'Вернуться ко входу'}
      </button>
      {mode === 'login' && <button className="text-button" disabled={busy} onClick={() => change('forgot')}>Забыли пароль?</button>}
    </div>
  </dialog>
}
