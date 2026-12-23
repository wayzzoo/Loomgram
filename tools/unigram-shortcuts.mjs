import { readFileSync, writeFileSync } from 'node:fs'
import assert from 'node:assert/strict'

// Only the default chord data crosses the UWP/WinUI boundary.
// Run with a local copy of Telegram/Services/ShortcutsService.cs at the
// revision in docs/UPSTREAM.md. Do not read the user's shortcut settings.
const service = readFileSync(process.argv[2], 'utf8')
const commands = new Map(Object.entries({
    SearchChats: 'find', ChatNext: 'nextChat', ChatPrevious: 'previousChat',
    ChatFirst: 'firstChat', ChatLast: 'lastChat', FolderNext: 'nextFolder',
    FolderPrevious: 'previousFolder', ShowArchive: 'archive',
}))
const modifiers = { ctrl: 'Control', alt: 'Menu', shift: 'Shift' }
const keys = { pgdown: 'PageDown', pgup: 'PageUp', up: 'Up', down: 'Down', home: 'Home', end: 'End', 9: 'Number9', f: 'F', e: 'E' }
const defaults = service.split('private void InitializeDefault()')[1].split('\n        }')[0]
const entries = []
for (const [, chord, action] of defaults.matchAll(/Set\("([^"]+)", ShortcutCommand\.(\w+)\);/g)) {
    if (!commands.has(action)) continue
    const parts = chord.split('+')
    const key = keys[parts.pop()]
    assert(key && parts.length && parts.every(p => modifiers[p]))
    entries.push(`        (VirtualKey.${key}, "${commands.get(action)}", ${parts.map(p => `VirtualKeyModifiers.${modifiers[p]}`).join(' | ')}),`)
}
assert.equal(new Set(entries).size, 11)
writeFileSync(new URL('../src/Loomgram.App/ChatShortcuts.cs', import.meta.url),
`// Default bindings from Unigram. Regenerate with tools/unigram-shortcuts.mjs.
using Windows.System;

namespace Loomgram;

internal static class ChatShortcuts
{
    internal static readonly (VirtualKey Key, string Command, VirtualKeyModifiers Modifiers)[] Defaults =
    [
${entries.join('\n')}
    ];
}
`)
