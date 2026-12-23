import { readFileSync, writeFileSync } from 'node:fs'
import assert from 'node:assert/strict'

const source = name => readFileSync(new URL(`telegram/chat.history.${name}.loom`, import.meta.url), 'utf8').replaceAll('\r\n', '\n')
const output = name => new URL(`../ui/screens/adapted/chat.history.${name}.loom`, import.meta.url)

// Swift reads row from document metadata. Make the same record available
// to the Windows list without copying individual values into the page.
const row = source('metrics').match(/^meta row = (\[[\s\S]*?\n\])/)[1]
writeFileSync(output('metrics'), `func historyMetrics() = ${row}\n`)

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
