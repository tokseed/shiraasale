export function Line({ wide = false }: { wide?: boolean }) {
  return wide
    ? <svg className="long-line" viewBox="0 0 1140 30" preserveAspectRatio="none" aria-hidden="true">
        <path d="M2 26C126 12 193 3 292 9S393 1 477 4 558 11 621 4 710 4 760 6 845 1 904 6 996 14 1061 11 1105 12 1138 15" />
      </svg>
    : <svg className="nav-line" viewBox="0 0 200 12" preserveAspectRatio="none" aria-hidden="true">
        <path d="M3 8C73 0 119 11 197 3" />
      </svg>
}

export function Icon({ kind }: { kind: 'search' | 'back' | 'close' | 'plus' | 'filter' }) {
  return <svg className="icon" viewBox="0 0 24 24" aria-hidden="true">
    {kind === 'search' && <><path d="M16.5 10c0 3.7-3.1 6.3-6.5 6.3S4 13.6 4 10c0-3.5 2.8-6.1 6.1-6.2s6.4 2.5 6.4 6.2Z" /><path d="m15 15 5.2 5.5" /></>}
    {kind === 'back' && <path d="M21 12c-6-.2-11 .2-17 .2m6-6.2-6 6.2 6 5.8" />}
    {kind === 'close' && <path d="m5 5 14 14m.3-14L5 19.5" />}
    {kind === 'plus' && <path d="M12 4v16M4 12.5l16-.5" />}
    {kind === 'filter' && <path d="M4 6h16M4 12h16M4 18h16M8 3v6m8 0v6m-5 0v6" />}
  </svg>
}
