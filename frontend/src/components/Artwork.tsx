const artwork = import.meta.glob<string>('../artwork/*.png', { eager: true, import: 'default', query: '?url' })

export function artworkUrl(name: string) {
  return artwork['../artwork/' + name + '.png']
}

export function Artwork({ name, label }: { name: string; label: string }) {
  const url = artworkUrl(name)
  return url ? <img className={'nav-art ' + name} src={url} alt={label} /> : <>{label}</>
}
