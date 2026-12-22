import { readFileSync, writeFileSync } from 'node:fs'

const root = new URL('../ui/screens/telegram/', import.meta.url)
const icons = ['ChatListPinned', 'DialogMute', 'CallOutgoing', 'CreatePhoneCall']
const components = icons.map(name => {
    const svg = readFileSync(new URL(`tabs/Icon_${name}.svg`, root), 'utf8')
    const [, width, height] = svg.match(/viewBox="0 0 (\d+) (\d+)"/)
    // The pinned and muted silhouettes are clip paths over solid rectangles.
    const path = svg.match(/<path [^>]+>/)[0]
    const d = path.match(/ d="([^"]+)"/)[1]
    if (/[^MLCZ0-9. ,\-]/.test(d)) throw Error(name)
    const matrix = path.match(/transform="matrix\(([^)]+)\)"/)
    const [a, b, c, e, x, y] = matrix ? matrix[1].split(' ').map(Number) : [1, 0, 0, 1, 0, 0]
    if (b || c) throw Error(name)
    let index = 0
    const data = d.replace(/-?(?:\d+\.?\d*|\.\d+)/g, n =>
        Number((index++ % 2 ? +n * e + y : +n * a + x).toFixed(5)))
    if (index % 2) throw Error(name)
    return `component ${name}Icon(ink) {
    Path("${data}").fill(ink).fillRule(.evenOdd).frame(width: ${width}, height: ${height})
}`
})
writeFileSync(new URL('sidebar-icons.loom', root), components.join('\n\n') + '\n')
