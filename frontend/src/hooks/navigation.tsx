import { useSyncExternalStore, type AnchorHTMLAttributes } from 'react'

const navigationEvent = 'tokseed:navigate'

function subscribe(listener: () => void) {
  window.addEventListener('popstate', listener)
  window.addEventListener(navigationEvent, listener)
  return () => {
    window.removeEventListener('popstate', listener)
    window.removeEventListener(navigationEvent, listener)
  }
}

export function useLocation() {
  const url = useSyncExternalStore(subscribe, () => location.pathname + location.search)
  return new URL(url, location.origin)
}

export function navigate(to: string, replace = false, scroll = true) {
  if (to === location.pathname + location.search) return
  if (replace) history.replaceState(null, '', to)
  else history.pushState(null, '', to)
  window.dispatchEvent(new Event(navigationEvent))
  if (scroll) window.scrollTo(0, 0)
}

export function Link({ href = '/', onClick, ...props }: AnchorHTMLAttributes<HTMLAnchorElement>) {
  return <a {...props} href={href} onClick={event => {
    onClick?.(event)
    if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey ||
        event.altKey || event.shiftKey || props.target || !href.startsWith('/') || href.startsWith('//')) return
    event.preventDefault()
    navigate(href)
  }} />
}
