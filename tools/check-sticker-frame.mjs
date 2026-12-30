import { createHash } from 'node:crypto'
import { spawnSync } from 'node:child_process'
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { resolve } from 'node:path'

// Keep the extracted macOS source and compiler output out of the repository.
const revision = '63cbe4ac40c38d14965a3afe1bd8b7e9302b9f63'
const resources = `artifacts/mac-sources/${revision}/original/packages/LoomTelegram/Sources/LoomTelegram/Resources`
const out = 'artifacts/sticker-frame'
const components = new Map()
for (const [file, hash] of [
  ['prelude.loom', '17452adfe9dd00fc84e9f8cd5fc70e024b7771ecbf08b4c8f56e1e815a9040bc'],
  ['families/chat.loom', '1e3cd2458d973ffc1a34b6aa45cd5dd4b918ba3eea2a80750b03e6b557f9b27a']
]) {
  const text = readFileSync(`${resources}/${file}`, 'utf8').replaceAll('\r\n', '\n')
  if (createHash('sha256').update(text).digest('hex') !== hash) throw Error(`Unexpected ${file}`)
  // Only for these pinned files: component declarations start in column one.
  for (const match of text.matchAll(/^component (\w+)\([\s\S]*?(?=^[a-zA-Z]|(?![\s\S]))/gm)) {
    components.set(match[1], {file, line: text.slice(0, match.index).split('\n').length, text: match[0]})
  }
}
const reached = new Set(['StickerFrame'])
for (const name of reached) {
  for (const [,child] of components.get(name).text.matchAll(/\b([A-Z]\w*)\(/g)) {
    if (components.has(child)) reached.add(child)
  }
}
if (reached.size !== 22) throw Error(`Unexpected dependency count: ${reached.size}`)
mkdirSync(out, {recursive:true})
let page = ''
for (const name of reached) {
  const part = components.get(name)
  console.log(`${name}: ${part.file}:${part.line} -> frame.loom:${page.split('\n').length}`)
  page += part.text + '\n'
}
page += 'StickerFrame(b: nil, x: nil, ins: false)\n'
const control = 'Image("test").frame(width: 8, height: 8).mask(path: "M0 0 L8 0 L8 8 Z")\n'
const quote = components.get('QuoteBar').text + '\nQuoteBar(bar: nil)\n'
for (const [name,text] of [['control',control], ['quote',quote], ['frame',page]]) {
  writeFileSync(`${out}/${name}.loom`, text)
}
for (const [label,compiler] of [
  ['patched','artifacts/loom-renderer/target/debug/loom-compile.exe'],
  ['upstream',`${out}/upstream/debug/loom-compile.exe`]
]) {
  for (const name of ['control','quote','frame']) {
    const result = spawnSync(resolve(compiler), ['-o',`${out}/${label}-${name}.loomp`,`${out}/${name}.loom`], {encoding:'utf8'})
    if (result.error) throw result.error
    console.log(`${label} ${name}: exit ${result.status}`, result.stderr.trim())
    const expected = label === 'upstream'
      ? `${name}.loom:${({control:'1:42',quote:'16:50',frame:'58:66'})[name]}: error: \`mask\` isn't supported yet`
      : name === 'frame' ? 'frame.loom:87:18: error: .mask takes path: and an optional fillRule:' : null
    if (expected ? result.status !== 1 || !result.stderr.includes(expected) : result.status !== 0) {
      process.exitCode = 1
    }
  }
}
