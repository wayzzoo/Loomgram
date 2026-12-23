using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Loom;

internal unsafe interface ILoomImages
{
    bool TryImage(ReadOnlySpan<byte> name, out LoomPixels pixels);
}

public abstract unsafe partial class LoomView
{
    private static void ConnectImages(LoomPresenterApp* host, bool hasContents)
    {
        if (hasContents && Of(host->Context).Contents is ILoomImages)
            host->Image = (delegate* unmanaged[Cdecl]<void*, LoomString, LoomPixels*, byte>)&ImageOf;
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte ImageOf(void* context, LoomString name, LoomPixels* pixels)
    {
        try
        {
            if (Of(context).Contents is ILoomImages images && images.TryImage(name.Span, out *pixels))
                return 1;
        }
        catch (Exception) { /* Exceptions must not cross the presenter ABI. */ }
        *pixels = default;
        return 0;
    }
}
