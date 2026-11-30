using UnityEngine.Experimental.Rendering;

namespace LeTai.Asset.TranslucentImage
{
public enum DitherMode
{
    Srgb8     = 0,
    Linear8   = 1,
    R11G11B10 = 2,
    None      = 3,
}

public static class DitherModeUtils
{
    public static DitherMode FromFormat(GraphicsFormat format)
    {
        return format switch {
            GraphicsFormat.R8G8B8A8_SRGB or GraphicsFormat.B8G8R8A8_SRGB   => DitherMode.Srgb8,
            GraphicsFormat.R8G8B8A8_UNorm or GraphicsFormat.B8G8R8A8_UNorm => DitherMode.Linear8,
            GraphicsFormat.B10G11R11_UFloatPack32                          => DitherMode.R11G11B10,
            _                                                              => DitherMode.None
        };
    }
}
}
