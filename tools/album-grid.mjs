// Windows fixture port of ChatCore/ChatAlbumGrid.swift at the macOS pin
// in docs/UPSTREAM.md. Corner bits follow CACornerMask.
export function albumGrid(sizes, width, height, gap, scale, preview = false) {
  const cells = []
  const place = (x, y, w, h, corners) => cells.push({x, y, w, h, corners})
  const ratios = sizes.map(([w, h]) => preview ? 1 : w / h)
  const n = ratios.length
  const [a, b, c, d] = ratios
  const average = ratios.reduce((s, r) => s + r, 1) / n
  const {min, max, floor, round} = Math
  if (n === 0) return {width: 0, height: 0, cells}
  if (n === 1) place(0, 0, ...sizes[0], 0)
  else if (n >= 5 || ratios.some(r => r > 2)) {
    const cropped = ratios.map(r => max(0.66667, min(1.7, average > 1.1 ? max(1, r) : min(1, r))))
    const rows = bestRows(cropped, average < 0.85 ? 4 : 3, width, height, gap)
    let index = 0, y = 0
    for (const [i, {count, h}] of rows.entries()) {
      let x = 0
      for (let k = 0; k < count; k++) {
        const edge = (k === 0 ? 1 : 0) | (k === count - 1 ? 2 : 0)
        const w = cropped[index++] * h
        place(x, y, w, h, (i === 0 ? edge : 0) | (i === rows.length - 1 ? edge << 2 : 0))
        x += w + gap
      }
      y += h + gap
    }
  } else if (n === 2) {
    const wide = a > 1.2 && b > 1.2
    if (wide && average > 1.4 * (width / height) && b - a < 0.2) {
      const h = min(width / a, width / b, (height - gap) / 2)
      place(0, 0, width, h, 3)
      place(0, h + gap, width, h, 12)
    } else {
      const equal = wide || ratios.every(r => r >= 0.8 && r <= 1.2)
      const w = equal ? (width - gap) / 2 : (width - gap) / b / (1 / a + 1 / b)
      const right = equal ? w : width - w - gap
      const h = min(height, w / a, right / b)
      place(0, 0, w, h, 5)
      place(w + gap, 0, right, h, 10)
    }
  } else if (n === 3 && a < 0.8) {
    const bottom = min((height - gap) / 2, round(b * (width - gap) / (c + b)))
    const top = height - bottom - gap
    const right = max(70, min((width - gap) / 2, round(min(bottom * c, top * b))))
    const left = round(min(height * a, width - gap - right))
    place(0, 0, left, height, 5)
    place(left + gap, 0, right, top, 2)
    place(left + gap, top + gap, right, bottom, 8)
  } else if (n === 3) {
    const top = floor(min(width / a, (height - gap) * 0.66))
    const w = (width - gap) / 2
    const h = min(height - top - gap, round(min(w / b, w / c)))
    place(0, 0, width, top, 3)
    place(0, top + gap, w, h, 4)
    place(w + gap, top + gap, w, h, 8)
  } else if (a > 1.2) {
    const top = min(width / a, (height - gap) * 0.66)
    const usable = width - 2 * gap
    const fit = usable / (b + c + d)
    const left = max(usable * 0.33, fit * b)
    let right = max(usable * 0.33, fit * d)
    let middle = width - left - right - 2 * gap
    if (middle < 70) { right -= 70 - middle; middle = 70 }
    const h = min(height - top - gap, fit)
    place(0, 0, width, top, 3)
    place(0, top + gap, left, h, 4)
    place(left + gap, top + gap, middle, h, 0)
    place(left + middle + 2 * gap, top + gap, right, h, 8)
  } else {
    const left = min(height * a, (width - gap) * 0.6)
    const fit = (height - 2 * gap) / (1 / b + 1 / c + 1 / d)
    const w = min(width - left - gap, fit)
    place(0, 0, left, height, 5)
    place(left + gap, 0, w, fit / b, 2)
    place(left + gap, fit / b + gap, w, fit / c, 0)
    place(left + gap, fit / b + fit / c + 2 * gap, w, fit / d, 8)
  }
  const pixel = x => floor(x * scale) / scale
  return {
    width: pixel(max(...cells.map(f => f.x + f.w))),
    height: pixel(max(...cells.map(f => f.y + f.h))),
    cells: cells.map(f => ({x: pixel(f.x), y: pixel(f.y), w: pixel(f.w), h: pixel(f.h), corners: f.corners}))
  }
}

function bestRows(ratios, middle, width, height, gap) {
  let score = Infinity, best
  const rows = []
  function visit(limits, start, decreases) {
    const i = rows.length
    if (i === limits.length) {
      const total = rows.reduce((s, r) => s + r.h, gap * (i - 1))
      const delta = Math.abs(total - height / 3 * 4) * (decreases ? 1.5 : 1) *
        (rows.some(r => r.h < 70) ? 1.5 : 1)
      if (delta < score) { best = rows.slice(); score = delta }
      return
    }
    const remaining = ratios.length - start, after = limits.length - i - 1
    let sum = 0
    for (let count = 1; count <= Math.min(limits[i], remaining - after); count++) {
      sum += ratios[start + count - 1]
      if (!after && count !== remaining) continue
      rows.push({count, h: (width - (count - 1) * gap) / sum})
      visit(limits, start + count, decreases || rows[i - 1]?.count > count)
      rows.pop()
    }
  }
  for (const limits of [[ratios.length], [3, 3], [3, middle, 3], [3, 3, 3, 3]]) visit(limits, 0, false)
  return best
}
