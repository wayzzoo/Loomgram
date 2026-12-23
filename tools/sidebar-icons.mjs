import { readFileSync, writeFileSync } from 'node:fs'

const root = new URL('../ui/screens/telegram/', import.meta.url)
const icons = [
    'ChatListPinned',
    'DialogMute',
    'CallOutgoing',
    'CreatePhoneCall',
    'FilterArchive',
    'Peer_Music_Chevron',
    'callNavigationHeader',
    'SearchChatMessages',
    'ChatActions'
]
const components = icons.map(name => {
    const svg = readFileSync(new URL(`tabs/Icon_${name}.svg`, root), 'utf8')
    const [, width, height] = svg.match(/viewBox="0 0 (\d+) (\d+)"/)
    // The pinned and muted silhouettes are clip paths over solid rectangles.
    const paths = svg.match(/<path [^>]+>/g)
    const data = (name === 'FilterArchive' ? paths : paths.slice(0, 1)).map(transform).join('')
    const rule = name === 'Peer_Music_Chevron' ? '' : '.fillRule(.evenOdd)'
    const componentName = name[0].toUpperCase() + name.slice(1).replaceAll('_', '')
    const headerIcon = ['callNavigationHeader', 'SearchChatMessages', 'ChatActions'].includes(name)
    const bounds = headerIcon ? `M0 0 M${width} ${height} ` : ''

    return `component ${componentName}Icon(ink) {
    Path("${bounds}${data}").fill(ink)${rule}.frame(width: ${width}, height: ${height})
}`
})
function transform(path) {
    const d = path.match(/ d="([^"]+)"/)[1]
    if (/[^MLCZ0-9. ,\-]/.test(d)) throw Error('Unsupported path')
    const matrix = path.match(/transform="matrix\(([^)]+)\)"/)
    const [a, b, c, e, x, y] = matrix ? matrix[1].split(' ').map(Number) : [1, 0, 0, 1, 0, 0]
    if (b || c) throw Error('Unsupported transform')
    let index = 0
    const data = d.replace(/-?(?:\d+\.?\d*|\.\d+)/g, n =>
        Number((index++ % 2 ? +n * e + y : +n * a + x).toFixed(5)))
    if (index % 2) throw Error('Incomplete point')
    return data
}
writeFileSync(new URL('sidebar-icons.loom', root), components.join('\n\n') + '\n')
