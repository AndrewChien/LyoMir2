using Silk.NET.Vulkan;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.CompilerServices;
using DrawingPixelFormat = System.Drawing.Imaging.PixelFormat;
using Buffer = Silk.NET.Vulkan.Buffer;
using Image = Silk.NET.Vulkan.Image;
using ImageLayout = Silk.NET.Vulkan.ImageLayout;

namespace MirClient.Rendering.Vulkan;

public sealed unsafe class VulkanTexture2D : IDisposable
{
    private readonly VulkanDevice _device;
    private bool _disposed;

    internal Image Image { get; private set; }
    internal DeviceMemory Memory { get; private set; }
    internal Format Format { get; }
    internal ImageLayout Layout { get; private set; }

    public ImageView ShaderResourceView { get; private set; }
    public VulkanFramebuffer? RenderTargetView { get; private set; }

    public int Width { get; }
    public int Height { get; }
    public bool IsLegacyPngTexture { get; }

    private VulkanTexture2D(
        VulkanDevice device,
        Image image,
        DeviceMemory memory,
        ImageView shaderResourceView,
        VulkanFramebuffer? renderTargetView,
        int width,
        int height,
        Format format,
        ImageLayout layout,
        bool legacyPngTexture)
    {
        _device = device ?? throw new ArgumentNullException(nameof(device));
        Image = image;
        Memory = memory;
        ShaderResourceView = shaderResourceView;
        RenderTargetView = renderTargetView;
        Width = width;
        Height = height;
        Format = format;
        Layout = layout;
        IsLegacyPngTexture = legacyPngTexture;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        RenderTargetView?.Dispose();
        RenderTargetView = null;

        _device.DestroyImage(Image, Memory, ShaderResourceView);
        Image = default;
        Memory = default;
        ShaderResourceView = default;
    }

    public static VulkanTexture2D CreateFromBgra32(VulkanDevice device, ReadOnlySpan<byte> bgra32, int width, int height, bool legacyPngTexture = false)
    {
        ArgumentNullException.ThrowIfNull(device);

        if (width <= 0 || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(width), "Texture size must be positive.");

        int expectedBytes = checked(width * height * 4);
        if (bgra32.Length != expectedBytes)
            throw new ArgumentException($"Expected {expectedBytes} bytes for BGRA32 texture data, got {bgra32.Length}.", nameof(bgra32));

        const Format format = Format.B8G8R8A8Unorm;

        (Image image, DeviceMemory imageMemory) = device.CreateImage2D(
            width: (uint)width,
            height: (uint)height,
            format: format,
            usage: ImageUsageFlags.ImageUsageTransferDstBit | ImageUsageFlags.ImageUsageSampledBit,
            properties: MemoryPropertyFlags.MemoryPropertyDeviceLocalBit);

        ImageView view = device.CreateImageView(image, format, ImageAspectFlags.ImageAspectColorBit);

        (Buffer staging, DeviceMemory stagingMemory, nint mapped) = device.CreateBuffer(
            size: (ulong)bgra32.Length,
            usage: BufferUsageFlags.BufferUsageTransferSrcBit,
            properties: MemoryPropertyFlags.MemoryPropertyHostVisibleBit | MemoryPropertyFlags.MemoryPropertyHostCoherentBit,
            map: true);

        try
        {
            fixed (byte* pSrc = bgra32)
            {
                Unsafe.CopyBlockUnaligned(destination: (void*)mapped, source: pSrc, byteCount: (uint)bgra32.Length);
            }

            device.SubmitImmediate(cmd =>
            {
                device.TransitionImageLayout(cmd, image, ImageLayout.Undefined, ImageLayout.TransferDstOptimal, ImageAspectFlags.ImageAspectColorBit);
                device.CopyBufferToImage(cmd, staging, image, (uint)width, (uint)height);
                device.TransitionImageLayout(cmd, image, ImageLayout.TransferDstOptimal, ImageLayout.ShaderReadOnlyOptimal, ImageAspectFlags.ImageAspectColorBit);
            });

            return new VulkanTexture2D(
                device,
                image,
                imageMemory,
                view,
                renderTargetView: null,
                width,
                height,
                format,
                layout: ImageLayout.ShaderReadOnlyOptimal,
                legacyPngTexture);
        }
        catch
        {
            device.DestroyImage(image, imageMemory, view);
            throw;
        }
        finally
        {
            device.DestroyBuffer(staging, stagingMemory, mapped);
        }
    }

    public static VulkanTexture2D CreateWhite(VulkanDevice device)
    {
        Span<byte> bgra = stackalloc byte[4] { 255, 255, 255, 255 };
        return CreateFromBgra32(device, bgra, width: 1, height: 1);
    }

    public static VulkanTexture2D CreateCheckerboard(VulkanDevice device, int width, int height, int cellSize, Color colorA, Color colorB)
    {
        ArgumentNullException.ThrowIfNull(device);

        if (width <= 0 || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(width), "Texture size must be positive.");

        if (cellSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(cellSize));

        byte[] bgra = new byte[checked(width * height * 4)];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool a = ((x / cellSize) + (y / cellSize)) % 2 == 0;
                Color c = a ? colorA : colorB;
                int offset = ((y * width) + x) * 4;
                bgra[offset + 0] = c.B;
                bgra[offset + 1] = c.G;
                bgra[offset + 2] = c.R;
                bgra[offset + 3] = c.A;
            }
        }

        return CreateFromBgra32(device, bgra, width, height);
    }

    public static VulkanTexture2D LoadFromFile(VulkanDevice device, string path)
    {
        ArgumentNullException.ThrowIfNull(device);

        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Path is required.", nameof(path));

        using var src = new Bitmap(path);
        using var bmp = EnsureFormat32bppArgb(src);

        var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
        BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadOnly, DrawingPixelFormat.Format32bppArgb);
        try
        {
            int width = bmp.Width;
            int height = bmp.Height;
            byte[] bgra = new byte[checked(width * height * 4)];

            byte* pSrc = (byte*)data.Scan0;
            int srcStride = data.Stride;

            fixed (byte* pDst = bgra)
            {
                for (int y = 0; y < height; y++)
                {
                    Unsafe.CopyBlockUnaligned(
                        destination: pDst + (y * width * 4),
                        source: pSrc + (y * srcStride),
                        byteCount: (uint)(width * 4));
                }
            }

            bool legacyPngTexture = string.Equals(Path.GetExtension(path), ".png", StringComparison.OrdinalIgnoreCase);
            return CreateFromBgra32(device, bgra, width, height, legacyPngTexture);
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }

    public static VulkanTexture2D LoadFromStream(VulkanDevice device, Stream stream, bool legacyPngTexture = false)
    {
        ArgumentNullException.ThrowIfNull(device);
        ArgumentNullException.ThrowIfNull(stream);

        using var src = new Bitmap(stream);
        using var bmp = EnsureFormat32bppArgb(src);

        var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
        BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadOnly, DrawingPixelFormat.Format32bppArgb);
        try
        {
            int width = bmp.Width;
            int height = bmp.Height;
            byte[] bgra = new byte[checked(width * height * 4)];

            byte* pSrc = (byte*)data.Scan0;
            int srcStride = data.Stride;

            fixed (byte* pDst = bgra)
            {
                for (int y = 0; y < height; y++)
                {
                    Unsafe.CopyBlockUnaligned(
                        destination: pDst + (y * width * 4),
                        source: pSrc + (y * srcStride),
                        byteCount: (uint)(width * 4));
                }
            }

            return CreateFromBgra32(device, bgra, width, height, legacyPngTexture);
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }

    private static Bitmap EnsureFormat32bppArgb(Bitmap source)
    {
        if (source.PixelFormat == DrawingPixelFormat.Format32bppArgb)
            return (Bitmap)source.Clone();

        var target = new Bitmap(source.Width, source.Height, DrawingPixelFormat.Format32bppArgb);
        using Graphics g = Graphics.FromImage(target);
        g.DrawImage(source, 0, 0, source.Width, source.Height);
        return target;
    }

    public static VulkanTexture2D CreateRenderTarget(VulkanDevice device, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(device);

        if (width <= 0 || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(width), "Texture size must be positive.");

        const Format format = Format.B8G8R8A8Unorm;

        (Image image, DeviceMemory imageMemory) = device.CreateImage2D(
            width: (uint)width,
            height: (uint)height,
            format: format,
            usage: ImageUsageFlags.ImageUsageColorAttachmentBit | ImageUsageFlags.ImageUsageSampledBit,
            properties: MemoryPropertyFlags.MemoryPropertyDeviceLocalBit);

        ImageView view = device.CreateImageView(image, format, ImageAspectFlags.ImageAspectColorBit);

        try
        {
            // Ensure the image is in the expected layout for the render pass initialLayout.
            device.SubmitImmediate(cmd =>
            {
                device.TransitionImageLayout(cmd, image, ImageLayout.Undefined, ImageLayout.ShaderReadOnlyOptimal, ImageAspectFlags.ImageAspectColorBit);
            });

            RenderPass rp = device.GetOrCreateRenderPass(format, ImageLayout.ShaderReadOnlyOptimal, ImageLayout.ShaderReadOnlyOptimal);

            var extent = new Extent2D((uint)width, (uint)height);
            var fbInfo = new FramebufferCreateInfo
            {
                SType = StructureType.FramebufferCreateInfo,
                RenderPass = rp,
                AttachmentCount = 1,
                PAttachments = &view,
                Width = extent.Width,
                Height = extent.Height,
                Layers = 1
            };

            Framebuffer fb;
            VulkanDevice.Check(device.Vk.CreateFramebuffer(device.Device, in fbInfo, null, out fb), "vkCreateFramebuffer");

            var framebuffer = new VulkanFramebuffer(device, rp, fb, view, extent);

            return new VulkanTexture2D(
                device,
                image,
                imageMemory,
                view,
                framebuffer,
                width,
                height,
                format,
                layout: ImageLayout.ShaderReadOnlyOptimal,
                legacyPngTexture: false);
        }
        catch
        {
            device.DestroyImage(image, imageMemory, view);
            throw;
        }
    }
}
