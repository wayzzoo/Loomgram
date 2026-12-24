import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {cpSync, mkdirSync, readFileSync, writeFileSync} from 'node:fs'
import {resolve} from 'node:path'
import {albumGrid} from './album-grid.mjs'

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
const audio = drawn('drawn.audio')
const frame = read(`${upstream}/../skins/desktop-base/components/VideoMessageFrame.loom`)
const lines = (s, a, b = a) => s.split('\n').slice(a - 1, b).join('\n')
assert.match(lines(frame, 14), /content/)
assert.match(lines(family, 1028), /Media\(c.player.s\)/)
assert.match(lines(list, 103), /app.rowData/)
assert.match(lines(bubble, 35), /HostTextBlock/)
assert.match(lines(family, 993), /Text\(spans: s\)/)
assert.match(lines(interaction, 141), /content/)
mkdirSync(out, {recursive: true})
cpSync('ui/screens', dir, {recursive: true})

// Keep the original text-only list branches. No background masks, reveal
// effects, selection, menu actions, flights or externally hosted rows.
const components = [
  // Locally available media: no transfers, transcript, shimmer or flight.
  lines(family, 4354, 4357), lines(family, 4389), lines(family, 4391),
  lines(family, 2429, 2430), lines(family, 2434, 2435)
    .replace('.cornerRadius(8).frame(width: 70, height: 70)', '.frame(width: 70, height: 70).cornerRadius(8).clip()'),
  lines(family, 2446),
  '        if v.a == "text" {', lines(family, 2452, 2455),
  lines(audio, 97), '    let v = live', lines(audio, 99, 100),
  lines(audio, 102), '    let v = live', lines(audio, 104, 105),
  lines(audio, 107), '    let v = live', '    let frame = nil', lines(audio, 110, 111),
  lines(audio, 139, 141), lines(audio, 147, 152).replace('} else if', 'if'), lines(audio, 157),
  '        for p in slice(b.texts, 0, 2) key p.k {', lines(audio, 177, 182),
  lines(audio, 184, 186).replace('in b.marks', 'in slice(b.marks, 0, 2)'), lines(audio, 194, 195),
  lines(family, 1400, 1420).replace('in a.bd', 'in slice(a.bd, 0, 4)'),
  lines(family, 2407, 2409), lines(family, 2414, 2422), lines(family, 2424, 2428),
  lines(prelude, 2578, 2580).replace('component Avatar(', 'component HistoryAvatar('),
  lines(family, 140, 141), lines(family, 147).replace('Avatar(', 'HistoryAvatar('), lines(family, 149),
  lines(family, 260, 261), lines(family, 271, 273).replace('in c.av', 'in slice(c.av, 0, 1)'),
  lines(family, 277, 283).replace('in c.parts', 'in slice(c.parts, 0, 1)'), lines(family, 328, 329),
  lines(drawn('drawn.chrome'), 7, 9),
  // The composer imports the Windows ReplyHeader as well. Namespace the Mac copy.
  lines(family, 24, 40).replace('component ReplyHeader', 'component MacReplyHeader'),
  '        if bar {', lines(family, 44, 46),
  lines(family, 102, 106).replace('in reply.text', 'in slice(reply.text, 0, 2)'),
  lines(family, 112, 116).replace('emit("drawnRow", key, "reply", 0)', 'emit("previewReply", key, reply.target)'),
  drawn('drawn.reply').replace('ReplyHeader(', 'MacReplyHeader(')
    .replace('reply.summarize ? l10n("VoiceOver.Common.Info") : nil', 'nil'),
  lines(prelude, 2315), lines(prelude, 2348, 2350),
  lines(family, 964),
  // Swift supplies a pre-wrapped host text layout. Give Windows the same column constraint.
  lines(family, 993).replace('Text(spans: s)', 'Text(spans: s).font(.message).frame(maxWidth: f.width)'),
  lines(family, 995),
  drawn('drawn.hosttext'), lines(family, 4392, 4394),
  lines(bubble, 12, 15), lines(bubble, 34, 35), '        }',
  lines(bubble, 56, 73), lines(bubble, 78, 80), lines(bubble, 82, 83),
  lines(family, 4340, 4344), lines(family, 4346),
  lines(interaction, 130, 132).replace('focusKeyframeDefaults', 'nil'),
  lines(interaction, 141), lines(interaction, 164),
  lines(interaction, 176).replace('.busy(pw != nil)', ''),
  lines(interaction, 177), lines(interaction, 180, 181),
  lines(family, 1023, 1024), '        if c.img {',
  lines(family, 1025).replace('.preventsCapture(c.pc)', ''), '        }',
  lines(family, 1027, 1029), lines(family, 1056, 1059),
  lines(family, 1072, 1073), lines(family, 1080, 1086).replace('in b.cells', 'in slice(b.cells, 0, 10)'),
  lines(family, 1105, 1114).replaceAll('.aboveNatives(b.widget != null)', '')
    .replace('in b.parts', 'in slice(b.parts, 0, 2)').replace('in b.marks', 'in slice(b.marks, 0, 2)'),
  lines(family, 1119, 1120),
  // Only the circular frame (shape 0, no blend or progress) uses a nil mask.
  lines(frame, 1, 2), lines(frame, 13, 14),
  frame.trimEnd().split('\n').slice(-2).join('\n').replace('.mask(path: outside ? nil : path)', ''),
  lines(family, 1476, 1483), lines(family, 1493, 1499),
  lines(family, 1538, 1539)
]
writeFileSync(`${dir}/drawn.loom`, components.join('\n') + '\n')
// Use the pinned test viewport. Keep cell coordinates relative to the list row.
const albums = [2, 4].map(count => {
  const grid = albumGrid(Array.from({length: count}, () => [200, 150]), 302, 300, 2, 2)
  const cells = grid.cells.map(({x, y, w, h}, k) => {
    const scale = Math.max(w / 200, h / 150)
    const iw = 200 * scale, ih = 150 * scale
    return `["k": ${k}, "img": "preview-photo", "x": ${x}, "y": ${y}, "w": ${w}, "h": ${h},
      "iw": ${iw}, "ih": ${ih}, "ix": ${(w-iw)/2}, "iy": ${(h-ih)/2}]`
  })
  return `["width": ${grid.width}, "height": ${grid.height}, "cells": [${cells.join(',')}]]`
})
const adapter = `state previewBars = ""
let previewAlbums = [${albums.join(',')}]
state previewSeconds = 0
func previewChrome(source, m, layout) {
    let metrics = historyMetrics()
    let top = messageColumn(m).top
    let name = ["x": layout.content.x, "y": top,
        "s": [["text": source.author, "size": 13, "weight": "medium", "color": "#087bc1|#61b6f9"]]]
    let avatar = ["p": source.sender, "n": "preview-avatar", "bw": 0, "bc": "clear",
        "x": metrics.avatarLeft, "y": top - metrics.avatarLift,
        "w": metrics.avatarSize, "h": metrics.avatarSize]
    return ["sx": 0, "parts": [name], "av": [avatar]]
}
func previewReply(source, m, layout, target) {
    let metrics = historyMetrics()
    let width = messageColumn(m).block
    let inset = metrics.replyLeadingInset
    let available = max(1, width - inset - metrics.replyTrailingInset)
    let author = replyAuthor(target)
    let excerpt = target.preview ?? target.text ?? ""
    let accent = "#087bc1|#61b6f9"
    return ["target": source.reply, "x": layout.content.x, "y": messageColumn(m).top,
        "w": width, "h": metrics.replyMinimumHeight, "top": 0, "li": inset, "mi": 0,
        "metrics": ["vertical": metrics.replyVerticalInset], "main": accent, "plate": "clear",
        "bar": ["k": false], "th": (metrics.replyMinimumHeight - metrics.replyVerticalInset * 2) / 2,
        "text": [["id": "title", "lines": 1, "s": author, "fallbackWidth": available,
            "spans": [["text": author, "size": 13, "weight": "medium", "color": accent]]],
            ["id": "excerpt", "lines": 1, "s": excerpt, "fallbackWidth": available,
            "spans": [["text": excerpt, "size": 13, "color": "#24303c|#dfe8f1"]]]]]
}
func previewMedia(source, m, layout, b) {
    let metrics = historyMetrics()
    let album = source.album ? previewAlbums[m.id - 1] : nil
    let factor = album ? min(1, max(1, messageColumn(m).block) / album.width) : 1
    let size = album ? ["width": album.width * factor, "height": album.height * factor] :
        mediaDimensions(["m": metrics, "width": messageColumn(m).block, "preview": source.kind == "file",
        "size": [source.width, source.height], "kind": source.kind, "video": source.kind == "video",
        "bubble": false, "caption": m.text != "", "captionWidth": m.textWidth])
    let label = history.measure(m.text, max(1, floor(size.width)), m.at, false, "")
    let row = listMediaRow(["m": metrics, "width": historyWidth(),
        "x": layout.content.x, "top": layout.content.y, "forward": 0, "comments": 0,
        "right": [m.stampWidth, m.stampHeight], "trailing": historyWidth() - layout.stamp.x - m.stampWidth,
        "size": [size.width, size.height], "media": true, "invert": source.above,
        "caption": m.text == "" ? nil : [label.textWidth, label.textHeight]])
    let cell = row.media
    let scale = max(cell.w / max(1, source.width), cell.h / max(1, source.height))
    let iw = source.width * scale
    let ih = source.height * scale
    let caption = ["k": "caption", "s": b.text, "x": row.caption.x, "y": row.caption.y,
        "f": ["h": label.textHeight, "width": size.width]]
    let time = ["k": "time", "s": b.time, "x": b.dx, "y": b.dy]
    let state = ["n": b.state, "x": b.sx, "y": b.sy, "w": b.sw, "h": b.sh]
    let read = ["n": b.read, "x": b.rx, "y": b.ry, "w": b.rw, "h": b.rh]
    let left = metrics.fileButton + metrics.fileButtonGap
    let center = floor(cell.h / 2)
    let fileName = ["k": "fn", "x": cell.x + 80, "y": cell.y + center - 17 - 2,
        "s": [["text": source.text, "size": 13, "weight": "medium", "color": "#24303c|#dfe8f1"]]]
    return ["height": row.height,
        "file": ["id": m.id, "cx": cell.x, "cy": cell.y, "cw": cell.w, "ch": cell.h,
            "thumb": true, "ts": "preview-photo", "top": 0, "ax": 80, "ay": center + 2, "gc": muted()],
        "texts": source.kind == "file" ? [time, fileName] : [time],
        "music": ["id": m.id, "cx": cell.x, "cy": cell.y, "cw": cell.w, "ch": cell.h,
            "bs": metrics.fileButton, "ph": "chatMusicPlaceholder", "bc": "#00000080",
            "bd": [0.45175, 0.31675, 0.25, 0.46025],
            "nx": left, "ny": center - 17 - 2, "dx": left, "dy": center + 2,
            "mn": [["text": source.text, "size": 13, "weight": "medium", "color": "#24303c|#dfe8f1"]],
            "du": [["text": previewBars == "" ? "0:08" : "0:0" + str(previewSeconds) + " / 0:08",
                "size": 13, "color": muted()]]],
        "round": ["player": "round", "id": m.id, "cw": cell.w, "ch": cell.h, "cx": cell.x, "cy": cell.y],
        "cells": album ? map(album.cells, c => [...c, "x": cell.x + c.x * factor, "y": cell.y + c.y * factor,
            "w": c.w * factor, "h": c.h * factor, "iw": c.iw * factor, "ih": c.ih * factor,
            "ix": c.ix * factor, "iy": c.iy * factor]) :
            source.kind == "round" || source.kind == "music" ? [] : [[...cell, "k": "fixture",
            "img": source.kind == "photo" ? "preview-photo" : nil,
            "iw": iw, "ih": ih, "ix": (cell.w - iw) / 2, "iy": (cell.h - ih) / 2,
            "still": cell.w == iw && cell.h == ih && source.kind == "photo",
            "player": source.kind == "video" ? ["s": "video", "w": cell.w, "h": cell.h, "x": 0, "y": 0] : nil]],
        "parts": row.caption ? [time, caption] : [time],
        "marks": b.read ? [state, read] : b.state ? [state] : []]
}
func previewRecord(source, m, layout) {
    let stamp = layout.stamp
    let f = m.frames.normal
    let labels = m.labels
    return [...source, "reply": source.target ? previewReply(source, m, layout, source.target) : nil,
        "chrome": m.avatarColumn ? previewChrome(source, m, layout) : nil,
        "text": map(source.spans ?? [["text": source.text]], s => [...s, "size": 12, "color": "#24303c|#dfe8f1"]),
        "tx": layout.content.x, "ty": layout.content.y, "tf": ["width": max(1, floor(messageColumn(m).block))],
        "time": [["text": source.at, "size": 11, "color": muted()]],
        "dx": stamp.x + f.date.x, "dy": stamp.y + f.date.y,
        "edit": source.edited ? [["text": "изм.", "size": 11, "color": muted()]] : nil,
        "ex": stamp.x + (m.editFrame.x ?? 0), "ey": stamp.y + (m.editFrame.y ?? 0),
        "state": f.state ? labels.stateIcon : nil, "sw": f.state.w, "sh": f.state.h,
        "sx": stamp.x + (f.state.x ?? 0), "sy": stamp.y + (f.state.y ?? 0),
        "read": f.read ? labels.readIcon : nil, "rw": f.read.w, "rh": f.read.h,
        "rx": stamp.x + (f.read.x ?? 0), "ry": stamp.y + (f.read.y ?? 0)]
}`
const dayStart = shell.indexOf('if live ? (m.day ?? "") != "" : i == 0 {')
const dayEnd = shell.indexOf('HStack(alignment: .bottom, spacing: 0) {', dayStart)
assert.ok(dayStart >= 0 && dayEnd > dayStart, 'History separators missing')
const separators = shell.slice(dayStart, dayEnd).trimEnd()
const history = [
  'let rows = items', lines(list, 98, 101),
  lines(list, 103).replace('let b =', 'let record ='),
  `if record {
      let source = [...record,
        "album": selected == 107,
        "kind": selected == 108 ? "file" : record.kind]
    let data = [...source,
        "list": true,
        "avatarColumn": source.author != "",
        "text": source.kind == "text" || source.kind == "photo" ? source.text : ""]
    let measured = measuredListMessage(data, row.k <= current.outbox)
    let layout = messageLayout(measured)
    let target = source.reply > 0 ? app.rowData(source.reply, row.r) : nil
    let b = previewRecord([...source, "target": target], measured, layout)
    let media = source.kind == "text" ? nil : previewMedia(source, measured, layout, b)
    let height = media ? media.height : layout.height
    let ticks = [:]
    let x = nil
    let fk = nil
    let chromeHover = -1`,
  lines(list, 111),
  '    VStack(spacing: 0) {',
  separators.replaceAll('m.day', 'row.day').replaceAll('m.unreadLabel', 'row.unreadLabel')
    .replace('live ? (row.day ?? "") != "" : i == 0', 'row.day != ""'),
  '    InteractiveRow(x: x, k: row.k, h: height) {',
  `        if source.kind == "round" || source.kind == "music" || source.kind == "file" {
            let track = [...media[source.kind], "kind": source.kind]
            let playback = source.kind == "file" ? ["a": "text", "at": "${readFileSync('external/loom-rs/tests/drawing/images/photo.png').length} Б"] :
                ["bars": previewBars == "" ? nil : previewBars, "bs": 0]
            AudioRow(b: [...media, "audio": track], s: playback, ins: row.ins, upd: m)
                .frame(height: height).fillWidth()
        } else if media {
            MediaBubble(b: media, ins: row.ins, upd: m)
        } else {`, lines(list, 135), '        }',
  lines(list, 142, 144).replace('upd: m)', 'upd: m).onTap { openOriginal(row.k, b.reply.target) }'),
  '    }', '    }', '}', '        }',
  '    }.id("historyList")',
  lines(list, 166) + '.clip().id("history").geometry($historyGeometry)',
  lines(list, 168)
].join('\n')
const start = shell.indexOf('            ScrollView(anchor: .bottom) {', shell.indexOf('let items = messages()'))
const end = shell.indexOf('            if canCompose() {', start)
assert(start > 0 && end > start)
const page = (shell.slice(0, start) + history + '\n' + shell.slice(end))
  .replace('func openChat(id) {', `func openChat(id) {
    if selected != id {
        previewBars = ""
        previewSeconds = 0
    }`)
  .replace('import "./adapted/MessageBubbleMask.loom"', 'import "./drawn.loom"')
  .replace('import "./adapted/MediaBubble.loom"', '')
  .replace('func plainText(m)', lines(list, 96) + '\n' + adapter + '\nfunc plainText(m)')
  .replace('...mergeRecord(data, measured),', '...mergeRecord(data, measured), "labels": labels,')
  .replace('], column, body, nil, 0)', '], column, body, nil, m.reply > 0 ? historyMetrics().replyMinimumHeight + historyMetrics().bubbleGap : 0)')
  .replace('"header": 0,\n        "tight"',
    '"header": m.avatarColumn ? m.stampHeight + 2 : 0,\n        "tight"')
  .replace('on connected() {', `on previewScroll() { scroll.toOffset("history", 0, false) }
on previewSwitch() { openChat(selected == 101 ? 102 : 101) }
on previewPause() { emit("chatAudio", 2, "player") }
on previewJump(source, target) { openOriginal(source, target) }
on previewReplyCheck() { emit("previewReply", 79, 12) }
on previewPlay() { emit("chatAudio", 1, "open") }
on previewSeek() { emit("chatAudio", 1, "seek") }
on previewPosition(bars, seconds) {
    previewBars = bars
    previewSeconds = seconds
}
on previewMediaSwitch() { openChat(selected == 104 ? 103 : 104) }
on connected() {`)
assert(page.includes('"labels": labels'))
writeFileSync(`${dir}/preview.loom`, page)
cpSync('external/loom-rs/tests/drawing/images/photo.png', `${out}/preview-photo.png`)
for (const [index, name] of ['Icon_MessageCheckMark1', 'Icon_MessageCheckmark2'].entries()) {
  const svg = read(`${upstream}/TelegramTheme/Sources/TelegramTheme/Icons/${name}.svg`)
  const path = svg.match(/ d="([^"]+)"/)[1]
  assert(read('ui/screens/telegram/icons.loom').includes(path))
  writeFileSync(`${out}/check${index + 1}.path`, path)
}
const note = read(`${upstream}/TelegramTheme/Sources/TelegramTheme/Icons/Icon_MusicPlayerSmallAlbumArtPlaceholder.svg`)
assert(note.includes('viewBox="0 0 93 114"'))
writeFileSync(`${out}/music.path`, note.match(/ d="([^"]+)"/)[1])
// Eight seconds of silent 8 kHz mono PCM for the local playback clock.
const pcm = Buffer.alloc(44 + 8000 * 8 * 2)
pcm.write('RIFF', 0)
pcm.writeUInt32LE(pcm.length - 8, 4)
pcm.write('WAVEfmt ', 8)
pcm.writeUInt32LE(16, 16)
pcm.writeUInt16LE(1, 20)
pcm.writeUInt16LE(1, 22)
pcm.writeUInt32LE(8000, 24)
pcm.writeUInt32LE(16000, 28)
pcm.writeUInt16LE(2, 32)
pcm.writeUInt16LE(16, 34)
pcm.write('data', 36)
pcm.writeUInt32LE(pcm.length - 44, 40)
writeFileSync(`${out}/preview-audio.wav`, pcm)
execFileSync('external/loom-rs/target/debug/loom-compile.exe', [
  ...['history', 'macMotion', 'app'].flatMap(n => ['--library', `${dir}/${n}.json`]),
  '--contract', '-o', `${out}/history-preview.loomp`, `${dir}/preview.loom`
], {stdio: 'inherit'})
