import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {cpSync, mkdirSync, readFileSync, writeFileSync} from 'node:fs'
import {resolve} from 'node:path'

// Generate a separate Debug page. Never overwrite the client's chats.loomp.
const pin = '63cbe4ac40c38d14965a3afe1bd8b7e9302b9f63'
const upstream = `artifacts/mac-sources/${pin}/original/packages`
const dir = 'artifacts/history-preview/screens'
const out = resolve(process.argv[2] ?? 'artifacts/dev-history')
const read = file => readFileSync(file, 'utf8').replaceAll('\r\n', '\n')
const drawn = name => read(`${upstream}/ChatUI/Sources/ChatUI/Loom/chat.history.${name}.loom`)
const resources = `${upstream}/LoomTelegram/Sources/LoomTelegram/Resources`
const family = read(`${resources}/families/chat.loom`)
const prelude = read(`${resources}/prelude.loom`)
const shell = read('ui/screens/chats.loom')
const bubble = drawn('drawn.bubble')
const interaction = drawn('drawn.interaction')
const list = drawn('list.drawn')
const lines = (s, a, b = a) => s.split('\n').slice(a - 1, b).join('\n')
assert.match(lines(list, 103), /app.rowData/)
assert.match(lines(bubble, 35), /HostTextBlock/)
assert.match(lines(family, 993), /Text\(spans: s\)/)
assert.match(lines(interaction, 141), /content/)
mkdirSync(out, {recursive: true})
cpSync('ui/screens', dir, {recursive: true})

// Keep the original text-only list branches. No background masks, reveal
// effects, selection, menu actions, flights or externally hosted rows.
const components = [
  lines(prelude, 2315), lines(prelude, 2348, 2350),
  lines(family, 964),
  // Swift supplies a pre-wrapped host text layout. Give Windows the same column constraint.
  lines(family, 993).replace('Text(spans: s)', 'Text(spans: s).font(.message).frame(maxWidth: f.width)'),
  lines(family, 995),
  drawn('drawn.hosttext'), lines(family, 4392, 4394),
  lines(bubble, 12, 15), lines(bubble, 34, 35), '        }',
  lines(bubble, 56, 73), lines(bubble, 82, 83),
  lines(family, 4340, 4344), lines(family, 4346),
  lines(interaction, 130, 132).replace('focusKeyframeDefaults', 'nil'),
  lines(interaction, 141), lines(interaction, 164),
  lines(interaction, 176).replace('.busy(pw != nil)', ''),
  lines(interaction, 177), lines(interaction, 180, 181)
]
writeFileSync(`${dir}/drawn.loom`, components.join('\n') + '\n')
const adapter = `func previewRecord(source, m, layout) {
    let stamp = layout.stamp
    let f = m.frames.normal
    let labels = m.labels
    return [...source,
        "text": map(source.text, s => [...s, "size": 12, "color": "#24303c|#dfe8f1"]),
        "tx": layout.content.x, "ty": layout.content.y, "tf": ["width": max(1, floor(messageColumn(m).block))],
        "time": map(source.time, s => [...s, "size": 11, "color": muted()]),
        "dx": stamp.x + f.date.x, "dy": stamp.y + f.date.y,
        "edit": source.edit ? map(source.edit, s => [...s, "color": muted()]) : nil,
        "ex": stamp.x + (m.editFrame.x ?? 0), "ey": stamp.y + (m.editFrame.y ?? 0),
        "state": f.state ? labels.stateIcon : nil, "sw": f.state.w, "sh": f.state.h,
        "sx": stamp.x + (f.state.x ?? 0), "sy": stamp.y + (f.state.y ?? 0),
        "read": f.read ? labels.readIcon : nil, "rw": f.read.w, "rh": f.read.h,
        "rx": stamp.x + (f.read.x ?? 0), "ry": stamp.y + (f.read.y ?? 0)]
}`
const history = [
  'let rows = items', lines(list, 98, 101),
  lines(list, 103).replace('let b =', 'let source ='),
  `if source {
    let data = ["list": true, "mine": source.out, "text": source.text[0].text,
        "at": source.time[0].text, "edited": source.edit != nil, "sending": source.sending]
    let measured = measuredListMessage(data, row.k <= current.outbox)
    let layout = messageLayout(measured)
    let height = layout.height
    let b = previewRecord(source, measured, layout)
    let ticks = [:]
    let x = nil
    let fk = nil
    let chromeHover = -1`,
  lines(list, 111),
  '    InteractiveRow(x: x, k: row.k, h: height) {',
  lines(list, 135), '    }', '}', '        }',
  '    }.id("historyList")',
  lines(list, 166) + '.clip().id("history").geometry($historyGeometry)',
  lines(list, 168)
].join('\n')
const start = shell.indexOf('            ScrollView(anchor: .bottom) {', shell.indexOf('let items = messages()'))
const end = shell.indexOf('            if canCompose() {', start)
assert(start > 0 && end > start)
const page = (shell.slice(0, start) + history + '\n' + shell.slice(end))
  .replace('import "./adapted/MessageBubbleMask.loom"', 'import app\nimport "./drawn.loom"')
  .replace('import "./adapted/MediaBubble.loom"', '')
  .replace('func plainText(m)', lines(list, 96) + '\n' + adapter + '\nfunc plainText(m)')
  .replace('...mergeRecord(data, measured),', '...mergeRecord(data, measured), "labels": labels,')
  .replace('on connected() {', `on previewScroll() { scroll.toOffset("history", 0, false) }
on previewSwitch() { openChat(selected == 101 ? 102 : 101) }
on connected() {`)
assert(page.includes('"labels": labels'))
writeFileSync(`${dir}/preview.loom`, page)
for (const [index, name] of ['Icon_MessageCheckMark1', 'Icon_MessageCheckmark2'].entries()) {
  const svg = read(`${upstream}/TelegramTheme/Sources/TelegramTheme/Icons/${name}.svg`)
  const path = svg.match(/ d="([^"]+)"/)[1]
  assert(read('ui/screens/telegram/icons.loom').includes(path))
  writeFileSync(`${out}/check${index + 1}.path`, path)
}
execFileSync('external/loom-rs/target/debug/loom-compile.exe', [
  ...['history', 'macMotion', 'app'].flatMap(n => ['--library', `${dir}/${n}.json`]),
  '--contract', '-o', `${out}/history-preview.loomp`, `${dir}/preview.loom`
], {stdio: 'inherit'})
