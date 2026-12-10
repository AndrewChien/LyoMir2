using Silk.NET.Vulkan;

namespace MirClient.Rendering.Vulkan;

public sealed unsafe class VulkanFramebuffer : IDisposable
{
    private readonly VulkanDevice _device;
    private bool _disposed;

    internal Framebuffer Framebuffer { get; private set; }
    internal RenderPass RenderPass { get; }
    internal ImageView ColorView { get; }
    internal Extent2D Extent { get; }

    internal VulkanFramebuffer(VulkanDevice device, RenderPass renderPass, Framebuffer framebuffer, ImageView colorView, Extent2D extent)
    {
        _device = device;
        RenderPass = renderPass;
        Framebuffer = framebuffer;
        ColorView = colorView;
        Extent = extent;
    }

    public int Width => (int)Extent.Width;
    public int Height => (int)Extent.Height;

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (Framebuffer.Handle != 0)
        {
            _device.Vk.DestroyFramebuffer(_device.Device, Framebuffer, null);
            Framebuffer = default;
        }
    }
}
