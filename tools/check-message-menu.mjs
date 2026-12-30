import assert from 'node:assert/strict'
import { spawnSync } from 'node:child_process'
import { createHash } from 'node:crypto'
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { resolve } from 'node:path'

const pin = '63cbe4ac40c38d14965a3afe1bd8b7e9302b9f63'
const packages = `artifacts/mac-sources/${pin}/original/packages`
const chat = 'ChatUI/Sources/ChatUI/Loom'
const output = 'artifacts/message-menu'
const compiler = resolve('artifacts/loom-renderer/target/debug/loom-compile.exe')
mkdirSync(output, { recursive: true })

function source(path, hash) {
  const text = readFileSync(`${packages}/${path}`, 'utf8').replaceAll('\r\n', '\n')
  assert.equal(createHash('sha256').update(text).digest('hex'), hash, path)
  return text
}

function compile(name, text, flags = []) {
  const file = `${output}/${name}.loom`
  writeFileSync(file, text)
  const result = spawnSync(compiler, [...flags, '-o', `${output}/${name}.loomp`, file], { encoding: 'utf8' })
  if (result.error) throw result.error
  console.log(`${name}: exit ${result.status}`, result.stderr.trim())
  return result
}

const menu = source(`${chat}/chat.message.menu.loom`, 'd0d65a8455250caae953d19572b11bef99bd9d1d2beb70b3d9ea201ced9db026')
const tests = source(`${chat}/chat.message.menu.test.loom`, 'f6e46fce196cfad9327b359ee80823f2c5509610be7156655cadc5461981a60f')
const presentation = source(`${chat}/chat.message.menu.presentation.loom`, '7580ba19feb175b643185d4ae1054bee028ef08591d813aceb0616eb48cd4f58')
const dates = source('LoomTelegram/Sources/LoomTelegram/Resources/modules/dates.loom',
  '46ec3948bc8547a432ec445efe01b7109be433f71d196a38b6b32f5a2f92e7b2')

assert.equal(compile('presentation', presentation).status, 0)
const original = compile('original', menu)
assert.equal(original.status, 1)
assert.ok(original.stderr.includes('1:8: error: telegram:dates: expected a relative .loom module path or a built-in loom: module'))

// Use the original first private-chat example as input, without Windows UI.
const input = tests.match(/handle\("menu", args: \[(.*)\]\)/)[1]
writeFileSync(`${output}/dates.loom`, dates)
const fixture = menu.replace('"telegram:dates"', '"./dates.loom"')
  .replace('VStack {}', `on fixture() { items = messageMenu(${input}) }\nVStack {}`)
const mapped = compile('fixture', fixture)
assert.equal(mapped.status, 1)
assert.ok(mapped.stderr.includes("dates.loom:32:61: error: `shortTime` isn't supported yet"))

const adapted = dates.replace(/\b(shortTime|formatDate)\(/g, 'menuDates.$1(')
writeFileSync(`${output}/host-dates.loom`, `import menuDates\n${adapted}`)
const cases = [...tests.matchAll(/^test .*{\n    handle\("menu", args: \[(.*)\]\)\n    expect\(state\("items"\) == (.*)\)\n}/gm)]
assert.equal(cases.length, 11)
const checks = cases.map(([,args,expected], index) =>
  `    emit("check", ${index}, menuShape(messageMenu(${args})) == menuShape(${expected}))`)
// The remaining action tests can send several inputs and inspect individual rows.
const tail = tests.slice(tests.indexOf('test "HLS downloads'))
const predicates = []
for (const [,args,body] of tail.matchAll(/^    handle\("menu", args: \[([\s\S]*?)\]\)\n([\s\S]*?)(?=^    handle|^})/gm)) {
  const index = checks.length
  const expectations = [...body.matchAll(/^    expect\(([\s\S]*?)\)\n(?=    expect|$)/gm)]
  assert.equal(expectations.map(match => match[0]).join(''), body)
  const condition = expectations.map(([,expr]) => `(${expr.replaceAll('state("items")', 'items')})`).join(' && ')
  predicates.push(`func verify${index}(items) = ${condition}`)
  checks.push(`    emit("check", ${index}, verify${index}(messageMenu(${args})))`)
}
assert.equal(checks.length, 29)
assert.equal(checks.length, tests.match(/^    handle\("menu"/gm).length)
const hosted = menu.replace('"telegram:dates"', '"./host-dates.loom"\nimport menuDates')
  .replace('VStack {}', `
func menuShape(rows) = map(rows, row => [row.id, row.icon, row.key, row.separator, row.destructive, row.custom])
${predicates.join('\n')}
on fixture() {
${checks.join('\n')}
    emit("dates", menuDates.shortTime(13, 2), dates.relativeTimestamp(46923, 90000))
}
VStack {}`)
assert.equal(compile('hosted', hosted, ['--library', 'tests/MessageMenu/menuDates.json']).status, 0)
