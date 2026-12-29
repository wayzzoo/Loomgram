using System.Text.Json.Nodes;

namespace Loomgram.Telegram;

internal sealed record StaticSticker(int File, int Width, int Height)
{
    internal const int MaxBytes = 512 * 1024;
    internal const int MaxSide = 512;

    internal static StaticSticker Read(JsonNode content)
    {
        if ((string)content?["@type"] != "messageSticker" ||
            (bool?)content["is_secret"] == true || (bool?)content["has_spoiler"] == true)
            return null;

        var sticker = content["sticker"];
        if ((string)sticker?["format"]?["@type"] != "stickerFormatWebp") return null;
        var file = sticker["sticker"];
        int id = (int?)file?["id"] ?? 0;
        int width = (int?)sticker["width"] ?? 0, height = (int?)sticker["height"] ?? 0;
        if (id <= 0 || width is <= 0 or > MaxSide || height is <= 0 or > MaxSide ||
            (long?)file["size"] is < 0 or > MaxBytes ||
            (long?)file["expected_size"] is < 0 or > MaxBytes) return null;
        return new StaticSticker(id, width, height);
    }

    public override string ToString() => nameof(StaticSticker);
}
