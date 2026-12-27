using System;
using System.IO;
using System.Threading.Tasks;
using Loom;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using SkiaSharp;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Pickers;
using VirtualKey = Windows.System.VirtualKey;
using Microsoft.Windows.Media.Capture;
using Loomgram.Telegram;

namespace Loomgram;

internal sealed partial class MainWindow
{
    private void RegisterAttachmentInput()
    {
        page.ChooseAttachment = ChooseAttachment;
        root.PreviewKeyDown += AttachmentKeyDown;
        root.AllowDrop = true;
        root.DragOver += (_, e) =>
        {
            if (page.AcceptsDrop(e.GetPosition(root).X) && !pickingFile && HasFile(e.DataView))
            {
                e.AcceptedOperation = DataPackageOperation.Copy;
                e.Handled = true;
            }
        };
        root.Drop += async (_, e) =>
        {
            long chat = page.AttachmentChat;
            if (chat == 0 || !page.AcceptsDrop(e.GetPosition(root).X) || !HasFile(e.DataView) || pickingFile) return;
            e.Handled = true;
            var deferral = e.GetDeferral();
            try { await Prepare(chat, "auto", e.DataView); }
            finally { deferral.Complete(); }
        };
    }

    private static bool HasFile(DataPackageView data) =>
        data.Contains(StandardDataFormats.StorageItems) || data.Contains(StandardDataFormats.Bitmap);

    private async void AttachmentKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (!page.IsOpen) return;
        if (page.MenuVisible)
        {
            string key = args.Key switch
            {
                VirtualKey.Up => "up",
                VirtualKey.Down => "down",
                VirtualKey.Enter => "enter",
                VirtualKey.Escape or VirtualKey.Tab => "close",
                _ => null
            };
            if (key != null)
            {
                args.Handled = true;
                page.MenuKey(key);
            }
            return;
        }
        if (args.Key != VirtualKey.V || pickingFile ||
            !InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down))
            return;
        long chat = page.AttachmentChat;
        if (chat == 0) return;
        try
        {
            if (FocusManager.GetFocusedElement(root.XamlRoot) is Microsoft.UI.Xaml.Controls.TextBox field &&
                page.IsSearchField(field.TransformToVisual(root).TransformPoint(default).Y)) return;
            var data = Clipboard.GetContent();
            if (!HasFile(data)) return;
            args.Handled = true;
            await Prepare(chat, "auto", data);
        }
        catch (Exception) { if (page.IsOpen) page.FilePickerFailed(); }
    }

    private async void ChooseAttachment(long chat, string action) => await Prepare(chat, action, null);

    private async Task Prepare(long chat, string action, DataPackageView data)
    {
        if (pickingFile || chat == 0 || chat != page.AttachmentChat) return;
        pickingFile = true;
        string temporary = null;
        SKBitmap preview = null;
        try
        {
            StorageFile file;
            if (data?.Contains(StandardDataFormats.StorageItems) == true)
            {
                var files = await data.GetStorageItemsAsync();
                if (files.Count != 1 || files[0] is not StorageFile single) throw new InvalidDataException();
                file = single;
            }
            else if (data != null)
            {
                using var input = await (await data.GetBitmapAsync()).OpenReadAsync();
                var decoder = await BitmapDecoder.CreateAsync(input);
                if ((long)decoder.PixelWidth * decoder.PixelHeight > 32000000) throw new InvalidDataException();
                using var bitmap = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
                var folder = await StorageFolder.GetFolderFromPathAsync(Path.GetTempPath());
                file = await folder.CreateFileAsync($"Loomgram-{Guid.NewGuid():N}.png", CreationCollisionOption.FailIfExists);
                temporary = file.Path;
                using var output = await file.OpenAsync(FileAccessMode.ReadWrite);
                var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, output);
                encoder.SetSoftwareBitmap(bitmap);
                await encoder.FlushAsync();
                action = "photos";
            }
            else if (action == "picture")
            {
                var camera = new CameraCaptureUI(AppWindow.Id);
                file = await camera.CaptureFileAsync(CameraCaptureUIMode.Photo);
                if (file == null) return;
                if (file.Path.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase))
                    temporary = file.Path;
                action = "photos";
            }
            else
            {
                var picker = new FileOpenPicker();
                WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
                string[] extensions = action switch
                {
                    "photosAndVideos" => [".jpeg", ".jpg", ".png", ".mp4", ".mov"],
                    "photos" => [".jpeg", ".jpg", ".png"],
                    "videos" => [".mp4", ".mov"],
                    "audio" => [".mp3", ".m4a", ".flac", ".ogg", ".wav"],
                    "files" => ["*"],
                    _ => throw new InvalidDataException()
                };
                foreach (string extension in extensions) picker.FileTypeFilter.Add(extension);
                file = await picker.PickSingleFileAsync();
                if (file == null) return;
            }
            if (!Path.IsPathFullyQualified(file.Path) || file.Path.StartsWith(@"\\") ||
                (await file.GetBasicPropertiesAsync()).Size == 0) throw new InvalidDataException();
            string kind = action == "files" ? "document" : file.FileType.ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" or ".png" => "photo",
                ".mp4" or ".mov" => "video",
                ".mp3" or ".m4a" or ".flac" or ".ogg" or ".wav" => "audio",
                _ => "document"
            };
            if (action == "auto" && !page.Allows(chat, kind)) kind = "document";
            if (!page.Allows(chat, kind)) throw new InvalidDataException();
            if (kind is "photo" or "video")
            {
                try
                {
                    using var thumb = await file.GetThumbnailAsync(ThumbnailMode.SingleItem, 128);
                    if (thumb?.Type == ThumbnailType.Image)
                    {
                        using var stream = thumb.AsStreamForRead();
                        using var codec = SKCodec.Create(stream);
                        if (codec != null && codec.Info.Width <= 512 && codec.Info.Height <= 512)
                            preview = SKBitmap.Decode(codec, codec.Info.WithColorType(SKColorType.Bgra8888).WithAlphaType(SKAlphaType.Premul));
                    }
                }
                catch (Exception) { /* The staged tile can still show the filename. */ }
            }
            var properties = await file.GetBasicPropertiesAsync();

            int width = 0;
            int height = 0;

            if (kind == "photo")
            {
                var image = await file.Properties.GetImagePropertiesAsync();

                width = checked((int)image.Width);
                height = checked((int)image.Height);
            }
            else if (kind == "video")
            {
                var video = await file.Properties.GetVideoPropertiesAsync();

                width = checked((int)video.Width);
                height = checked((int)video.Height);
            }

            if (page.AttachmentChat != chat) return;

            page.Stage(
                chat,
                kind,
                file.Path,
                temporary != null,
                preview,
                width,
                height,
                checked((long)properties.Size)
            );
            preview = null;
            temporary = null;
        }
        catch (Exception) { if (page.IsOpen && page.AttachmentChat == chat) page.FilePickerFailed(); }
        finally
        {
            preview?.Dispose();
            ChatsView.DeleteTemporary(temporary);
            pickingFile = false;
        }
    }
}

internal sealed partial class ChatsView
{
    internal Action<long, string> ChooseAttachment;
    private long nextToken;
    private sealed class Attachment(
        long chat,
        long token,
        string kind,
        string path,
        bool temporary,
        int width,
        int height,
        long size)
    {
        internal readonly long Chat = chat;
        internal readonly long Token = token;
        internal readonly string Kind = kind;
        internal readonly string Path = path;
        internal readonly bool Temporary = temporary;

        internal readonly int Width = width;
        internal readonly int Height = height;
        internal readonly long Size = size;

        internal bool Sending;
    }
    private Attachment staged;
    internal bool MenuVisible => IsOpen && Bounds("attachment.menu"u8, out _);
    internal bool AcceptsDrop(double x) => AttachmentChat != 0 && Bounds("history"u8, out var area) && x >= area.X;
    internal bool IsSearchField(double y) => Bounds("search"u8, out var area) && y >= area.Y && y < area.Y + area.Height;
    internal long AttachmentChat => IsOpen && staged == null && Bounds("attach"u8, out _) ? previous?.Chat ?? 0 : 0;
    internal bool Allows(long chat, string kind) => previous?.Chat == chat &&
        Array.Find(previous.Chats, c => c.Id == chat) is { Slow: false, SupportsText: true } row && row.Attachments.Allows(kind);

    internal unsafe void MenuKey(string key)
    {
        var arg = LoomValue.From(Arena.String(key));
        Send("attachmentKey"u8, &arg, 1);
    }

    internal static void DeleteTemporary(string path)
    {
        if (path == null) return;
        try { File.Delete(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private void ReleaseAttachment()
    {
        if (staged is { Temporary: true, Sending: false }) DeleteTemporary(staged.Path);
        staged = null;
        (Contents as ChatPhotos)?.SetStaged(0, null);
    }

    internal unsafe void Stage(long chat, string kind, string path, bool temporary, SKBitmap preview, int width, int height, long size)
    {
        staged = new Attachment(chat, ++nextToken, kind, path, temporary, width, height, size);
        (Contents as ChatPhotos)?.SetStaged(nextToken, preview);
        LoomValue* args = stackalloc LoomValue[5];
        args[0] = LoomValue.From(chat);
        args[1] = LoomValue.From(nextToken);
        args[2] = LoomValue.From(Arena.String(Path.GetFileName(path)));
        args[3] = LoomValue.From(Arena.String(preview == null ? "" : $"stage:{nextToken}"));
        args[4] = LoomValue.From(Arena.String(kind));
        Send("stageAttachment"u8, args, 5);
    }

    private unsafe bool AttachmentEvent(in LoomEvent e)
    {
        if (e.ArgumentCount < 1) return false;
        long id = e.Arguments[0].ToInt64();
        if (e.Name.Is("discardAttachment"u8))
        {
            if (staged?.Token == id) ReleaseAttachment();
            return true;
        }
        var queue = DispatcherQueue.GetForCurrentThread();
        if (e.Name.Is("menuPick"u8))
        {
            long chat = previous?.Chat ?? 0;
            queue.TryEnqueue(() =>
            {
                if (!IsOpen || previous?.Chat != chat) return;
                var arg = LoomValue.From(id);
                Send("attachmentPick"u8, &arg, 1);
            });
            return true;
        }
        if (e.Name.Is("chooseAttachment"u8) && e.ArgumentCount == 2)
        {
            string action = e.Arguments[1].ToText();
            queue.TryEnqueue(() => ChooseAttachment?.Invoke(id, action));
            return true;
        }
        if (!e.Name.Is("sendAttachment"u8) || e.ArgumentCount != 5) return false;
        long ticket = e.Arguments[4].ToInt64();
        var file = staged;
        if (file == null || file.Chat != id || file.Token != e.Arguments[1].ToInt64() ||
            file.Sending || !Allows(id, file.Kind) || !File.Exists(file.Path))
        {
            queue.TryEnqueue(() => Sent(id, ticket, false));
            return true;
        }
        var upload = file.Kind == "photo" &&
            file.Width > 0 &&
            file.Height > 0
        ? new OutgoingPhoto(
            file.Token,
            file.Width,
            file.Height,
            file.Size
        ) : null;
        file.Sending = true;
        worker.SendAttachment(id, e.Arguments[2].ToText(), e.Arguments[3].ToInt64(), file.Kind, file.Path, file.Width, file.Height, ok =>
        {
            if (!queue.TryEnqueue(() =>
            {
                file.Sending = false;
                if (file != staged && file.Temporary) DeleteTemporary(file.Path);
                Sent(id, ticket, ok);
            }) && file.Temporary) DeleteTemporary(file.Path);
        }, upload);
        return true;
    }
}
