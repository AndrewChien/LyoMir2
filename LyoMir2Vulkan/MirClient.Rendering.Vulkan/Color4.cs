using System.Numerics;

namespace MirClient.Rendering.Vulkan;

public readonly struct RgbaFloat(float r, float g, float b, float a)
{
    public float R { get; } = r;
    public float G { get; } = g;
    public float B { get; } = b;
    public float A { get; } = a;

    public Vector4 ToVector4() => new(R, G, B, A);
}

public readonly struct Color4(float r, float g, float b, float a)
{
    public float R { get; } = r;
    public float G { get; } = g;
    public float B { get; } = b;
    public float A { get; } = a;

    public RgbaFloat ToRgbaFloat() => new(R, G, B, A);
    public Vector4 ToVector4() => new(R, G, B, A);
}

