using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Loom;
using Microsoft.Graphics.Canvas.Effects;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;

namespace Loomgram;

internal sealed unsafe class GlassContents : ILoomContents
{
    private const string Transform = "Lens.TransformMatrix";
    private readonly Dictionary<ulong, SpriteVisual> surfaces = new();
    private CompositionEffectFactory factory;
    private CompositionBackdropBrush backdrop;

    public bool Initialize(UIElement element)
    {
        try
        {
            var compositor = ElementCompositionPreview.GetElementVisual(element).Compositor;
            var lens = new Transform2DEffect
            {
                Name = "Lens",
                Source = new CompositionEffectSourceParameter("Behind")
            };
            var blur = new GaussianBlurEffect
            {
                Source = lens,
                BorderMode = EffectBorderMode.Hard,
                BlurAmount = 6
            };
            var material = new SaturationEffect { Source = blur, Saturation = 1.35f };
            factory = compositor.CreateEffectFactory(material, new[] { Transform });
            backdrop = compositor.CreateBackdropBrush();
            using var probe = CreateBrush();
            return true;
        }
        catch (Exception error) when (error is COMException or ArgumentException
            or NotSupportedException or TypeLoadException or DllNotFoundException)
        {
            return false;
        }
    }

    private CompositionEffectBrush CreateBrush()
    {
        var brush = factory.CreateBrush();
        brush.SetSourceParameter("Behind", backdrop);
        return brush;
    }

    private static void Resize(SpriteVisual visual, LoomRect bounds)
    {
        var center = new Vector2((float)bounds.Width, (float)bounds.Height) * 0.5f;
        var lens = Matrix3x2.CreateScale(1.035f, 1.16f, center);
        visual.Brush.Properties.InsertMatrix3x2(Transform, lens);
    }

    public nint Make(LoomView view, LoomItem* item)
    {
        var content = item->Content;
        if (content == null || !content->Name.Is("chat.glass"u8) || backdrop == null)
            return 0;

        var visual = backdrop.Compositor.CreateSpriteVisual();
        visual.Brush = CreateBrush();
        Resize(visual, content->Bounds);
        surfaces.Add(item->Id, visual);
        return LoomView.ToNative(visual);
    }

    public bool Change(LoomView view, LoomItem* item)
    {
        var content = item->Content;
        if (content == null || !content->Name.Is("chat.glass"u8)
            || !surfaces.TryGetValue(item->Id, out var visual))
            return false;

        Resize(visual, content->Bounds);
        return true;
    }

    public void Drop(LoomView view, ulong item)
    {
        if (surfaces.Remove(item, out var visual))
        {
            visual.Brush.Dispose();
            visual.Dispose();
        }
    }

    public void Playable(LoomView view, ulong item, bool playable) { }

    public bool Measure(LoomMeasure* what, out LoomPoint size)
    {
        size = default;
        return false;
    }
}
