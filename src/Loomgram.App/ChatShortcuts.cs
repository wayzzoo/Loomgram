// Default bindings from Unigram. Regenerate with tools/unigram-shortcuts.mjs.
using Windows.System;

namespace Loomgram;

internal static class ChatShortcuts
{
    internal static readonly (VirtualKey Key, string Command, VirtualKeyModifiers Modifiers)[] Defaults =
    [
        (VirtualKey.F, "find", VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift),
        (VirtualKey.E, "find", VirtualKeyModifiers.Control),
        (VirtualKey.PageDown, "nextChat", VirtualKeyModifiers.Control),
        (VirtualKey.Down, "nextChat", VirtualKeyModifiers.Menu),
        (VirtualKey.PageUp, "previousChat", VirtualKeyModifiers.Control),
        (VirtualKey.Up, "previousChat", VirtualKeyModifiers.Menu),
        (VirtualKey.Home, "firstChat", VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu),
        (VirtualKey.End, "lastChat", VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu),
        (VirtualKey.Down, "nextFolder", VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift),
        (VirtualKey.Up, "previousFolder", VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift),
        (VirtualKey.Number9, "archive", VirtualKeyModifiers.Control),
    ];
}
