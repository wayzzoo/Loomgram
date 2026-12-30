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
const formatTests = source(`${chat}/chat.message.menu.presentation.test.loom`,
  '462119e3566251d9be55df09a3d480c9636722f7d97a512bfe7c3cfc60f2a09e')
const dates = source('LoomTelegram/Sources/LoomTelegram/Resources/modules/dates.loom',
  '46ec3948bc8547a432ec445efe01b7109be433f71d196a38b6b32f5a2f92e7b2')

assert.equal(compile('presentation', presentation).status, 0)
const inputs = []
const assertions = []
for (const [,input,body] of formatTests.matchAll(/^    handle\("format", args: \[([\s\S]*?)\]\)\n([\s\S]*?)(?=^    handle|^})/gm)) {
  const index = inputs.length
  inputs.push(input)
  const checks = [...body.matchAll(/^    expect\((.*)\)$/gm)]
  assert.ok(checks.length)
  for (const [,expr] of checks) {
    assertions.push(`    if sample == ${index} { emit("result", ${assertions.length}, ${expr.replaceAll('state("output")', 'output')}) }`)
  }
}
assert.equal(inputs.length, 40)
assert.equal(inputs.length, formatTests.match(/^    handle\(/gm).length)
assert.equal(assertions.length, 83)
assert.equal(assertions.length, formatTests.match(/^    expect\(/gm).length)
const formatted = 'import menuDates\n' + presentation
  .replace(/\bl10n\((?="Chat\.Confirm\.PinFor"|gif \? "Chat\.Context\.FavoriteGifs\.Limit\.Info"|f\.user \? "Chat\.Context\.BlockUser\.Info")/g, 'menuDates.title(')
  .replace('on format(input) {', `on format(sample) {\n    let input = [${inputs.join(',\n')}][sample]`)
  .replace('\n}\n\nSpacer()', `\n${assertions.join('\n')}\n}\n\nSpacer()`)
assert.equal(compile('formatted', formatted, ['--library', 'tests/MessageMenu/menuDates.json']).status, 0)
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

// The Windows Localize callback only exposes a key and an optional integer.
function bindDates(text) {
  return text.replace(/\b(shortTime|formatDate)\(/g, 'menuDates.$1(')
    .replace(/\bl10n\("(?=ChatMessageMenu\.SentAt"|ChatMenu\.AddedBy"|Time\.TodayAt"|Time\.PreciseDate_m")/g, 'menuDates.title("')
}
const adapted = bindDates(dates)
writeFileSync(`${output}/host-dates.loom`, `import menuDates\n${adapted}`)
const cases = [...tests.matchAll(/^test .*{\n    handle\("menu", args: \[(.*)\]\)\n    expect\(state\("items"\) == (.*)\)\n}/gm)]
assert.equal(cases.length, 11)
const checks = cases.map(([,args,expected], index) =>
  `    emit("check", ${index}, messageMenu(${args}) == ${expected})`)
const dateBlock = tests.match(/^test "Sent, edited and added-by dates .*?{\n([\s\S]*?)^}/m)[1]
const dateChecks = [...dateBlock.matchAll(/^    expect\((.*)\)$/gm)]
assert.equal(dateChecks.length, 4)
const titles = dateChecks.map(([,expr]) => `(${bindDates(expr)})`)
// The remaining action tests can send several inputs and inspect individual rows.
const tail = tests.slice(tests.indexOf('test "HLS downloads'))
const predicates = []
let assertionCount = cases.length + dateChecks.length
for (const [,args,body] of tail.matchAll(/^    handle\("menu", args: \[([\s\S]*?)\]\)\n([\s\S]*?)(?=^    handle|^})/gm)) {
  const index = checks.length
  const expectations = [...body.matchAll(/^    expect\(([\s\S]*?)\)\n(?=    expect|$)/gm)]
  assert.equal(expectations.map(match => match[0]).join(''), body)
  assertionCount += expectations.length
  const condition = expectations.map(([,expr]) => `(${expr.replaceAll('state("items")', 'items')})`).join(' && ')
  predicates.push(`func verify${index}(items) = ${condition}`)
  checks.push(`    emit("check", ${index}, verify${index}(messageMenu(${args})))`)
}
assert.equal(checks.length, 29)
assert.equal(checks.length, tests.match(/^    handle\("menu"/gm).length)
assert.equal(assertionCount, tests.match(/^    expect\(/gm).length)
const hosted = bindDates(menu).replace('"telegram:dates"', '"./host-dates.loom"\nimport menuDates')
  .replace('VStack {}', `
${predicates.join('\n')}
on fixture() {
${checks.join('\n')}
    emit("dates", menuDates.shortTime(13, 2), dates.relativeTimestamp(46923, 90000))
    emit("titles", ${titles.slice(0, 2).join(' && ')}, ${titles.slice(2).join(' && ')})
}
VStack {}`)
assert.equal(compile('hosted', hosted, ['--library', 'tests/MessageMenu/menuDates.json']).status, 0)
