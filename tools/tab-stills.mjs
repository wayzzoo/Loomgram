// Extract the resting frame used by MainTabLottieLayer for the four bundled tabs.
import { readFileSync, writeFileSync } from 'node:fs'
import { gunzipSync } from 'node:zlib'

const root = new URL('../ui/screens/telegram/', import.meta.url)
const value = p => p.a ? p.k.at(-1).s : p.k
const add = (a, b) => [a[0] + b[0], a[1] + b[1]]
function transform(t, parent) {
    const [x, y] = value(t.p), [ax, ay] = value(t.a), [sx, sy] = value(t.s)
    const angle = Number(value(t.r)) * Math.PI / 180
    const c = Math.cos(angle), s = Math.sin(angle)
    return ([u, v]) => {
        const dx = (u - ax) * sx / 100, dy = (v - ay) * sy / 100
        return parent([x + dx*c - dy*s, y + dx*s + dy*c])
    }
}

function paths(items, parent) {
    const matrix = items.find(x => x.ty === 'tr')
    const map = matrix ? transform(matrix, parent) : parent
    const point = p => map(p).map(n => +n.toFixed(3)).join(' ')
    let d = ''
    for (const item of items) {
        if (item.ty === 'gr') d += paths(item.it, map)
        if (item.ty !== 'sh') continue
        const shape = item.ks.a ? value(item.ks)[0] : value(item.ks)
        if (!shape.c) throw Error('Expected closed contour')
        d += 'M' + point(shape.v[0])
        shape.v.forEach((v, i) => {
            const j = (i + 1) % shape.v.length
            d += `C${point(add(v, shape.o[i]))} ${point(add(shape.v[j], shape.i[j]))} ${point(shape.v[j])}`
        })
        d += 'Z'
    }
    return d
}

let source = 'component TabStill(key, ink) {\n    ZStack {\n'
for (const name of ['contacts', 'calls', 'chats', 'settings']) {
    const file = new URL(`tabs/tab_${name}.tgs`, root)
    const { layers, op, w, h } = JSON.parse(gunzipSync(readFileSync(file)))
    const matrix = l => transform(l.ks, l.parent ? matrix(layers.find(x => x.ind === l.parent)) : p => p)
    source += `        if key == "${name}" {\n`
    for (const l of layers.reverse()) {
        if (l.ty !== 4 || l.ip > op - 1 || l.op <= op - 1) continue
        const stroke = l.shapes[0].it.find(x => x.ty === 'st')
        const paint = stroke ? `.border(ink, ${Number(value(stroke.w))*48/w})` : '.fill(ink)'
        const d = paths(l.shapes, matrix(l))
        source += `            Path("M0 0M${w} ${h}${d}")${paint}.frame(width: 48, height: 48)\n`
    }
    source += '        }\n'
}
writeFileSync(new URL('tab-stills.loom', root), source + '    }.frame(width: 48, height: 48)\n}\n')
