import { spawnSync } from 'node:child_process'
import { mkdirSync, writeFileSync } from 'node:fs'
import { resolve } from 'node:path'

const out = 'artifacts/compatibility'
mkdirSync(out, { recursive: true })
const cases = [
  ['pixel', 'ZStack { Rect() }.pixelCenter()'],
  ['pixelRound', 'ZStack { Rect() }.pixelCenter("round")'],
  ['pixelExtra', 'ZStack { Rect() }.pixelCenter("round", "round")'],
  ['units', 'Text(formatUnits(1234567890, 9, 2, 0, ".", ","))'],
  ['unitsShort', 'Text(formatUnits(1234567890, 9))'],
  ['size', 'Text(str(imageSize("fixture")))'],
  ['compact', 'Text(formatCompactNumber(1234, "en_US"))'],
  ['counter', 'Text("12").counter()'],
  ['counterShape', 'Rect().counter()'],
  ['shortTime', 'Text(shortTime(12, 34))'],
]

const accepted = new Set(['pixel', 'pixelRound', 'units', 'size', 'counter'])
for (const [name, text] of cases) {
  const file = `${out}/${name}.loom`
  writeFileSync(file, text + '\n')
  for (const [label, binary] of [
    ['upstream', 'artifacts/sticker-frame/upstream/debug/loom-compile.exe'],
    ['patched', 'artifacts/loom-renderer/target/debug/loom-compile.exe']
  ]) {
    const result = spawnSync(resolve(binary), ['-o', `${out}/${label}-${name}.loomp`, file], { encoding: 'utf8' })
    if (result.error) throw result.error
    console.log(label, name, result.status, result.stderr.split('\n')[0])
    const expected = label === 'patched' && accepted.has(name) ? 0 : 1
    if (result.status !== expected || (expected && !result.stderr.includes(': error: ')))
      process.exitCode = 1
  }
}
