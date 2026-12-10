using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;
using Image = Silk.NET.Vulkan.Image;
using ImageLayout = Silk.NET.Vulkan.ImageLayout;
using Semaphore = Silk.NET.Vulkan.Semaphore;

namespace MirClient.Rendering.Vulkan;

internal sealed unsafe class VulkanSwapchain : IDisposable
{
    private readonly VulkanDevice _device;
    private bool _disposed;

    private SwapchainKHR _swapchain;
    private Image[] _images = Array.Empty<Image>();
    private ImageView[] _imageViews = Array.Empty<ImageView>();
    private VulkanFramebuffer[] _framebuffers = Array.Empty<VulkanFramebuffer>();

    public Format ColorFormat { get; private set; } = Format.B8G8R8A8Unorm;
    public Extent2D Extent { get; private set; }

    public VulkanSwapchain(VulkanDevice device, uint width, uint height, bool vsync)
    {
        _device = device ?? throw new ArgumentNullException(nameof(device));
        Create(width, height, vsync, oldSwapchain: default);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        try { _device.Vk.DeviceWaitIdle(_device.Device); } catch { /* ignore */ }

        DestroySwapchainResources();

        if (_swapchain.Handle != 0)
        {
            _device.KhrSwapchain.DestroySwapchain(_device.Device, _swapchain, null);
            _swapchain = default;
        }
    }

    public VulkanFramebuffer GetFramebuffer(uint imageIndex) => _framebuffers[imageIndex];

    public Result AcquireNextImage(Semaphore imageAvailable, out uint imageIndex)
    {
        imageIndex = 0;
        if (_swapchain.Handle == 0)
            return Result.ErrorOutOfDateKhr;

        return _device.KhrSwapchain.AcquireNextImage(_device.Device, _swapchain, timeout: ulong.MaxValue, imageAvailable, fence: default, ref imageIndex);
    }

    public Result Present(Queue queue, uint imageIndex, Semaphore renderFinished)
    {
        var swapchain = _swapchain;

        var presentInfo = new PresentInfoKHR
        {
            SType = StructureType.PresentInfoKhr,
            WaitSemaphoreCount = 1,
            PWaitSemaphores = &renderFinished,
            SwapchainCount = 1,
            PSwapchains = &swapchain,
            PImageIndices = &imageIndex
        };

        return _device.KhrSwapchain.QueuePresent(queue, in presentInfo);
    }

    public void Recreate(uint width, uint height, bool vsync)
    {
        if (_swapchain.Handle == 0)
        {
            Create(width, height, vsync, oldSwapchain: default);
            return;
        }

        SwapchainKHR old = _swapchain;
        Create(width, height, vsync, old);

        _device.KhrSwapchain.DestroySwapchain(_device.Device, old, null);
    }

    private void Create(uint width, uint height, bool vsync, SwapchainKHR oldSwapchain)
    {
        DestroySwapchainResources();

        SurfaceKHR surface = _device.Surface;

        SurfaceCapabilitiesKHR caps;
        _device.KhrSurface.GetPhysicalDeviceSurfaceCapabilities(_device.PhysicalDevice, surface, out caps);

        // Surface formats
        uint formatCount = 0;
        _device.KhrSurface.GetPhysicalDeviceSurfaceFormats(_device.PhysicalDevice, surface, ref formatCount, null);
        if (formatCount == 0)
            throw new NotSupportedException("No Vulkan surface formats available.");

        var formats = new SurfaceFormatKHR[formatCount];
        fixed (SurfaceFormatKHR* pFormats = formats)
        {
            _device.KhrSurface.GetPhysicalDeviceSurfaceFormats(_device.PhysicalDevice, surface, ref formatCount, pFormats);
        }

        SurfaceFormatKHR chosen = formats[0];
        foreach (SurfaceFormatKHR f in formats)
        {
            if (f.Format == Format.B8G8R8A8Unorm && f.ColorSpace == ColorSpaceKHR.SpaceSrgbNonlinearKhr)
            {
                chosen = f;
                break;
            }
        }

        ColorFormat = chosen.Format;

        // Present mode
        uint presentCount = 0;
        _device.KhrSurface.GetPhysicalDeviceSurfacePresentModes(_device.PhysicalDevice, surface, ref presentCount, null);
        var presentModes = new PresentModeKHR[Math.Max(1u, presentCount)];
        fixed (PresentModeKHR* pPresent = presentModes)
        {
            _device.KhrSurface.GetPhysicalDeviceSurfacePresentModes(_device.PhysicalDevice, surface, ref presentCount, pPresent);
        }

        PresentModeKHR presentMode = PresentModeKHR.PresentModeFifoKhr;
        if (!vsync)
        {
            // Prefer immediate, else mailbox, else fifo.
            foreach (PresentModeKHR pm in presentModes)
            {
                if (pm == PresentModeKHR.PresentModeImmediateKhr)
                {
                    presentMode = pm;
                    break;
                }
                if (pm == PresentModeKHR.PresentModeMailboxKhr)
                {
                    presentMode = pm;
                }
            }
        }

        Extent2D extent;
        if (caps.CurrentExtent.Width != uint.MaxValue)
        {
            extent = caps.CurrentExtent;
        }
        else
        {
            extent = new Extent2D(
                width: Math.Clamp(width, caps.MinImageExtent.Width, caps.MaxImageExtent.Width),
                height: Math.Clamp(height, caps.MinImageExtent.Height, caps.MaxImageExtent.Height));
        }

        Extent = extent;

        uint imageCount = caps.MinImageCount + 1;
        if (caps.MaxImageCount > 0 && imageCount > caps.MaxImageCount)
            imageCount = caps.MaxImageCount;

        var createInfo = new SwapchainCreateInfoKHR
        {
            SType = StructureType.SwapchainCreateInfoKhr,
            Surface = surface,
            MinImageCount = imageCount,
            ImageFormat = chosen.Format,
            ImageColorSpace = chosen.ColorSpace,
            ImageExtent = extent,
            ImageArrayLayers = 1,
            ImageUsage = ImageUsageFlags.ColorAttachmentBit,
            ImageSharingMode = SharingMode.Exclusive,
            PreTransform = caps.CurrentTransform,
            CompositeAlpha = CompositeAlphaFlagsKHR.CompositeAlphaOpaqueBitKhr,
            PresentMode = presentMode,
            Clipped = true,
            OldSwapchain = oldSwapchain
        };

        VulkanDevice.Check(_device.KhrSwapchain.CreateSwapchain(_device.Device, in createInfo, null, out _swapchain), "vkCreateSwapchainKHR");

        // Images
        uint imgCount = 0;
        _device.KhrSwapchain.GetSwapchainImages(_device.Device, _swapchain, ref imgCount, null);
        _images = new Image[imgCount];
        fixed (Image* pImgs = _images)
        {
            _device.KhrSwapchain.GetSwapchainImages(_device.Device, _swapchain, ref imgCount, pImgs);
        }

        // Views
        _imageViews = new ImageView[_images.Length];
        for (int i = 0; i < _images.Length; i++)
        {
            _imageViews[i] = _device.CreateImageView(_images[i], ColorFormat, ImageAspectFlags.ColorBit);
        }

        RenderPass renderPass = _device.GetOrCreateRenderPass(ColorFormat, ImageLayout.PresentSrcKhr, ImageLayout.PresentSrcKhr);

        // Framebuffers
        _framebuffers = new VulkanFramebuffer[_images.Length];
        for (int i = 0; i < _images.Length; i++)
        {
            ImageView view = _imageViews[i];
            var fbInfo = new FramebufferCreateInfo
            {
                SType = StructureType.FramebufferCreateInfo,
                RenderPass = renderPass,
                AttachmentCount = 1,
                PAttachments = &view,
                Width = extent.Width,
                Height = extent.Height,
                Layers = 1
            };

            Framebuffer fb;
            VulkanDevice.Check(_device.Vk.CreateFramebuffer(_device.Device, in fbInfo, null, out fb), "vkCreateFramebuffer");
            _framebuffers[i] = new VulkanFramebuffer(_device, renderPass, fb, view, extent);
        }
    }

    private void DestroySwapchainResources()
    {
        if (_framebuffers.Length > 0)
        {
            foreach (VulkanFramebuffer fb in _framebuffers)
                fb.Dispose();
            _framebuffers = Array.Empty<VulkanFramebuffer>();
        }

        if (_imageViews.Length > 0)
        {
            foreach (ImageView view in _imageViews)
            {
                if (view.Handle != 0)
                    _device.Vk.DestroyImageView(_device.Device, view, null);
            }
            _imageViews = Array.Empty<ImageView>();
        }

        _images = Array.Empty<Image>();
    }
}
