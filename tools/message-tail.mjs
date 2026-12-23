import { readFileSync, writeFileSync } from 'node:fs'
import assert from 'node:assert/strict'

// Evaluate the static iOS branch of the pinned MessageBubbleMask at the
// standard radius. Rust Loom supports SVG arcs but not destinationOut.
const source = readFileSync(new URL('telegram/MessageBubbleMask.loom', import.meta.url), 'utf8')
const [, path, dx, dy] = source.match(/Path\("(M0 0Q[^"]+)"\)[^\n]+\s+\.frame\([^)]+\)\.offset\(x: d - ([\d.]+), y: d - ([\d.]+)\)\.pixelSnap\(false\)/)
const [, width, height, bottom] = source.match(/Circle\(\).*?width: (\d+), height: (\d+)\).offset\(x: d, y: d - (\d+)\).blend\("destinationOut"\)/)
const [, inset] = source.match(/Rect\(\).*?width: half, height: half - (\d+)\).offset\(x: half, y: half\)/)
const radius = 16
const rx = width / 2, ry = height / 2
const x = radius - dx, y = radius - dy
const cy = radius - bottom + ry
const cx = radius + rx
const [a, b, c, d, e, f, g, h] = path.slice(5, -1).split(/[Q ]/).map(Number)
assert.deepEqual([a, b, d, e, f, g, h], [0, +dy, +dy, 2 * c, +dy, 2 * c, 0])
assert.equal(cy, y)

// Intersect the second quadratic with the left edge of the erasing ellipse.
const qx = t => x + c * (1 + 2 * t - t * t)
const qy = t => radius - dy * t * t
const outside = t => ((qx(t) - cx) / rx) ** 2 + ((qy(t) - cy) / ry) ** 2 > 1
assert(outside(0) && !outside(0.1))
let lo = 0, hi = 0.1
for (let i = 0; i < 48; i++) {
    const mid = (lo + hi) / 2
    if (outside(mid)) lo = mid
    else hi = mid
}
// Trim the first quadratic where it exits the rectangle. Keep both
// surviving segments as quadratics, including their fractional endpoints.
const t = 1 - Math.sqrt(inset / dy)
const n = v => +v.toFixed(6)
const w = n(qx(lo))
const outline = `M0 0H${radius}V${cy}A${rx} ${ry} 0 0 0 ${w} ${n(qy(lo))}` +
    `Q${n(x + c * (1 + lo))} ${radius} ${x + c} ${radius}` +
    `Q${n(x + c * t)} ${radius} ${n(x + c * t * t)} ${radius - inset}H0Z`
writeFileSync(new URL('../ui/screens/telegram/message-tail.loom', import.meta.url),
`component MessageBubbleTail(incoming, ink) {
    Path("${outline}")
        .fill(ink).frame(width: ${w}, height: ${radius})
        .scale(x: incoming ? -1 : 1, y: 1).offset(x: incoming ? -${n(w - radius)} : ${n(w - radius)})
}
`)
