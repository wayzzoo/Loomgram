#if DEBUG
using System;
using System.Linq;
using Loom;
using Loomgram.Telegram;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Loomgram;

internal sealed partial class MainWindow
{
    private void CheckComposer(Func<int, ChatSnapshot> snapshot, ChatPhotos media)
    {
        PreviewHistory(snapshot(0));
        var timer = DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(900);
        timer.IsRepeating = true;
        double before = 0;
        int step = 0;
        timer.Tick += (_, _) =>
        {
            try
            {
                if (step == 4)
                {
                    if (page.HasEditor()) throw new InvalidOperationException("Read-only editor.");
                    timer.Stop();
                    Close();
                    return;
                }
                if (step >= 2 && !media.TryImage("loaded:2"u8, out _))
                    throw new InvalidOperationException("Missing sender photo.");
                var editor = page.CheckBounds("draft"u8);
                TextBox target = null;
                foreach (double fraction in new[] { 0.1, 0.5, 0.9 })
                {
                    var point = new Point(editor.X + editor.Width * fraction, editor.Y + editor.Height / 2);
                    DependencyObject hit = VisualTreeHelper.FindElementsInHostCoordinates(point, root).FirstOrDefault();
                    while (hit != null && hit is not TextBox) hit = VisualTreeHelper.GetParent(hit);
                    if (hit is not TextBox { IsEnabled: true, IsReadOnly: false, IsTabStop: true, AcceptsReturn: true } box ||
                        (target != null && target != box))
                        throw new InvalidOperationException("Composer hit target.");
                    target = box;
                }
                if (!target.Focus(step % 2 == 0 ? FocusState.Pointer : FocusState.Keyboard) ||
                    !ReferenceEquals(FocusManager.GetFocusedElement(root.XamlRoot), target))
                    throw new InvalidOperationException("Composer focus.");
                target.SelectAll();
                target.SelectedText = "Проверка";
                if (target.Text != "Проверка") throw new InvalidOperationException("Composer text.");
                target.SelectAll();
                target.SelectedText = "";
                var list = page.CheckBounds("historyList"u8);
                if (step % 2 == 0)
                {
                    before = list.Y;
                    var viewport = page.CheckBounds("history"u8);
                    page.Wheel(viewport.X + viewport.Width / 2, viewport.Y + viewport.Height / 2, 480);
                }
                else
                {
                    if (Math.Abs(list.Y - before) < 1) throw new InvalidOperationException("History did not move.");
                    var next = snapshot(2);
                    if (step == 3)
                        next.Chats[0] = next.Chats[0] with { Allowed = false, Attachments = default };
                    Display(next);
                }
                step++;
            }
            catch (InvalidOperationException error)
            {
                timer.Stop();
                System.IO.File.WriteAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "composer-check.txt"),
                    $"Step {step}: {error.Message}");
                Environment.ExitCode = 1;
                Close();
            }
        };
        Closed += (_, _) => timer.Stop();
        timer.Start();
    }
}

internal sealed partial class ChatsView
{
    internal bool HasEditor() => Bounds("draft"u8, out _);
    internal LoomRect CheckBounds(ReadOnlySpan<byte> id) =>
        Bounds(id, out var rect) ? rect : throw new InvalidOperationException("Missing " + System.Text.Encoding.UTF8.GetString(id));
}
#endif
