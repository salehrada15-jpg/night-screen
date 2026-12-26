using System.Runtime.InteropServices;

namespace NightScreen;

/// <summary>
/// Tints and darkens every display through the Windows Magnification API. Windows removes the
/// effect by itself if the app ever crashes, so the screen cannot get stuck dark.
/// </summary>
public sealed class ScreenColor : IDisposable
{
    readonly bool _ready = MagInitialize();
    (float, float, float) _current = (1, 1, 1);

    public bool Set((float R, float G, float B) color)
    {
        if (color == _current) return true;
        if (!_ready) return false;
        var m = new float[25];
        m[0] = color.R;
        m[6] = color.G;
        m[12] = color.B;
        m[18] = m[24] = 1;
        if (!MagSetFullscreenColorEffect(m)) return false;
        _current = color;
        return true;
    }

    public void Dispose()
    {
        Set((1, 1, 1));
        if (_ready) MagUninitialize();
    }

    [DllImport("Magnification.dll")] static extern bool MagInitialize();
    [DllImport("Magnification.dll")] static extern bool MagUninitialize();
    [DllImport("Magnification.dll")] static extern bool MagSetFullscreenColorEffect([In] float[] effect);
}
