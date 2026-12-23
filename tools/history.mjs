import { readFileSync, writeFileSync } from 'node:fs'
import assert from 'node:assert/strict'

const source = name => readFileSync(new URL(`telegram/chat.history.${name}.loom`, import.meta.url), 'utf8').replaceAll('\r\n', '\n')
const output = name => new URL(`../ui/screens/adapted/chat.history.${name}.loom`, import.meta.url)

// Swift reads row from document metadata. Make the same record available
// to the Windows list without copying individual values into the page.
const metrics = source('metrics')
const row = metrics.match(/^meta row = (\[[\s\S]*?\n\])/)[1]
const metric = name => Number(metrics.match(new RegExp(`^meta ${name} = (\\d+)$`, 'm'))[1])
writeFileSync(output('metrics'), `func historyMetrics() = ${row}

func dateMetrics() = ["fullWidth": true, "dateInset": ${metric('datePillMaximumWidthInset')},
    "verticalDateInset": ${metric('datePillVerticalTopicWidthInset')}, "verticalOffset": ${metric('serviceVerticalTopicOffset')},
    "pillX": ${metric('servicePillHorizontalInset')}, "pillY": ${metric('servicePillVerticalInset')},
    "counterGap": ${metric('dateCounterGap')}, "pillTop": ${metric('datePillTop')}, "rowHeight": ${metric('dateRowHeight')}]
`)

const pill = readFileSync(new URL('telegram/DatePill.loom', import.meta.url), 'utf8').replaceAll('\r\n', '\n')
const opaque = pill.replace(', glass)', ')').replace(/        if glass \{[\s\S]+?\} else \{\n([\s\S]+?)\n        \}/,
    (_, branch) => branch.replace(/^    /gm, ''))
assert(!opaque.includes('.glass(') && opaque.includes('date-service'))
writeFileSync(new URL('../ui/screens/adapted/DatePill.loom', import.meta.url), opaque)

const service = readFileSync(new URL('telegram/ServiceMessage.loom', import.meta.url), 'utf8').replaceAll('\r\n', '\n')
const fill = service.match(/        if l.t == "fill" \{[\s\S]+?\n        \} else if l.t == "text"/)[0]
    .replace(' else if l.t == "text"', '').replace(/^    /gm, '')
const divider = readFileSync(new URL('telegram/UnreadSeparator.loom', import.meta.url), 'utf8').replaceAll('\r\n', '\n')
const unread = source('header-texts').match(/^func unreadRow\(h, m\) \{[\s\S]+?^\}/m)[0]
    .replace('headerSize(text.measure(h.text, m.historyHeaderFont))', 'h.size')
assert(unread.includes('let size = h.size'))
writeFileSync(new URL('../ui/screens/adapted/UnreadSeparator.loom', import.meta.url),
`import "../telegram/chat.history.header.frames.loom"

func unreadMetrics() = ["unreadHorizontalInset": ${metric('unreadHorizontalInset')}, "unreadVerticalInset": ${metric('unreadVerticalInset')},
    "unreadRadius": ${metric('unreadRadius')}, "unreadRowHeight": ${metric('unreadRowHeight')}, "historyHeaderFont": ${metric('historyHeaderFont')}]

${unread}

component ServiceMessage(l, ins = 0) {
${fill}
}

${divider.replace('for l in layers key', 'for l in slice(layers, 0, 2) key')}`)

// The Mac host sends events to a separate planning page. Import its pure
// functions into the list instead. Skip the unavailable localization and
// compact-number APIs for channel comments.
const status = source('status')
const functions = status.split(/(?=^(?:func |on |Spacer\())/m).filter(part => part.startsWith('func ')).map(part => part.trimEnd())
const unsupported = ['commentsOverlayLook', 'channelLabels', 'commentsTexts']
const keep = functions.filter(fn => !unsupported.includes(fn.match(/^func (\w+)/)[1]))
assert.equal(keep.length + unsupported.length, functions.length)
const defaults = status.match(/state statusBuiltIn = (\[[\s\S]*?\])/)[1]
const imports = `import "../telegram/chat.history.media-layout.loom"
import "../telegram/chat.history.poll-layout.loom"
import "./chat.history.text-layout.loom"`
writeFileSync(output('status'), `${imports}\n\n${keep.join('\n\n').replace('f.m ?? statusBuiltIn', `f.m ?? ${defaults}`)}\n`)
