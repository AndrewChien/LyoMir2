using Silk.NET.Vulkan;
using ImageLayout = Silk.NET.Vulkan.ImageLayout;
using Semaphore = Silk.NET.Vulkan.Semaphore;

namespace MirClient.Rendering.Vulkan;

public sealed unsafe class VulkanCommandList : IDisposable
{
    private readonly VulkanDevice _device;
    private bool _disposed;

    private VulkanFramebuffer? _currentFramebuffer;
    private bool _renderPassActive;
    private ClearValue _clearValue = new() { Color = new ClearColorValue(0f, 0f, 0f, 1f) };
    private readonly Dictionary<ulong, ClearValue> _pendingClears = new();

    public ulong FrameId { get; private set; }
    internal VulkanFramebuffer? CurrentFramebuffer => _currentFramebuffer;

    internal CommandPool CommandPool { get; private set; }
    internal CommandBuffer CommandBuffer { get; private set; }
    internal Fence InFlightFence { get; private set; }
    internal Semaphore ImageAvailable { get; private set; }
    internal Semaphore RenderFinished { get; private set; }

    internal DescriptorPool DescriptorPool { get; private set; }

    public VulkanCommandList(VulkanDevice device)
    {
        _device = device ?? throw new ArgumentNullException(nameof(device));
        CreateSyncObjects();
        CreateCommandPoolAndBuffer();
        CreateDescriptorPool();
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        try { _device.Vk.DeviceWaitIdle(_device.Device); } catch { /* ignore */ }

        if (DescriptorPool.Handle != 0)
        {
            try { _device.Vk.DestroyDescriptorPool(_device.Device, DescriptorPool, null); } catch { /* ignore */ }
            DescriptorPool = default;
        }

        if (CommandPool.Handle != 0)
        {
            try { _device.Vk.DestroyCommandPool(_device.Device, CommandPool, null); } catch { /* ignore */ }
            CommandPool = default;
        }

        if (RenderFinished.Handle != 0)
        {
            try { _device.Vk.DestroySemaphore(_device.Device, RenderFinished, null); } catch { /* ignore */ }
            RenderFinished = default;
        }

        if (ImageAvailable.Handle != 0)
        {
            try { _device.Vk.DestroySemaphore(_device.Device, ImageAvailable, null); } catch { /* ignore */ }
            ImageAvailable = default;
        }

        if (InFlightFence.Handle != 0)
        {
            try { _device.Vk.DestroyFence(_device.Device, InFlightFence, null); } catch { /* ignore */ }
            InFlightFence = default;
        }
    }

    public void Begin()
    {
        Reset();
        FrameId++;

        var beginInfo = new CommandBufferBeginInfo
        {
            SType = StructureType.CommandBufferBeginInfo,
            Flags = CommandBufferUsageFlags.OneTimeSubmitBit
        };

        VulkanDevice.Check(_device.Vk.BeginCommandBuffer(CommandBuffer, in beginInfo), "vkBeginCommandBuffer");
    }

    public void End()
    {
        EndRenderPassIfActive();
        VulkanDevice.Check(_device.Vk.EndCommandBuffer(CommandBuffer), "vkEndCommandBuffer");
    }

    public void SetFramebuffer(VulkanFramebuffer framebuffer)
    {
        ArgumentNullException.ThrowIfNull(framebuffer);

        if (ReferenceEquals(_currentFramebuffer, framebuffer))
            return;

        EndRenderPassIfActive();
        _currentFramebuffer = framebuffer;
    }

    public void ClearColorTarget(int colorAttachmentIndex, RgbaFloat color)
    {
        if (colorAttachmentIndex != 0)
            throw new NotSupportedException("Only a single color attachment is supported.");

        if (_currentFramebuffer == null)
            throw new InvalidOperationException("No framebuffer bound.");

        ClearValue clear = new ClearValue
        {
            Color = new ClearColorValue(color.R, color.G, color.B, color.A)
        };

        _clearValue = clear;

        if (_renderPassActive)
        {
            _pendingClears.Remove(_currentFramebuffer.Framebuffer.Handle);

            var attachment = new ClearAttachment
            {
                AspectMask = ImageAspectFlags.ColorBit,
                ColorAttachment = 0,
                ClearValue = clear
            };

            var rect = new ClearRect
            {
                Rect = new Rect2D(new Offset2D(0, 0), _currentFramebuffer.Extent),
                BaseArrayLayer = 0,
                LayerCount = 1
            };

            _device.Vk.CmdClearAttachments(CommandBuffer, 1, in attachment, 1, in rect);
            return;
        }

        _pendingClears[_currentFramebuffer.Framebuffer.Handle] = clear;
    }



    internal void EnsureRenderPassActive()
    {
        if (_renderPassActive)
            return;

        if (_currentFramebuffer == null)
            throw new InvalidOperationException("No framebuffer bound.");

        ulong framebufferHandle = _currentFramebuffer.Framebuffer.Handle;

        ClearValue clear = _clearValue;
        if (_pendingClears.TryGetValue(framebufferHandle, out ClearValue pendingClear))
            clear = pendingClear;

        var rpBegin = new RenderPassBeginInfo
        {
            SType = StructureType.RenderPassBeginInfo,
            RenderPass = _currentFramebuffer.RenderPass,
            Framebuffer = _currentFramebuffer.Framebuffer,
            RenderArea = new Rect2D(new Offset2D(0, 0), _currentFramebuffer.Extent),
            ClearValueCount = 1,
            PClearValues = &clear
        };

        _device.Vk.CmdBeginRenderPass(CommandBuffer, in rpBegin, SubpassContents.Inline);
        _renderPassActive = true;

        if (_pendingClears.Remove(framebufferHandle, out pendingClear))
        {
            var attachment = new ClearAttachment
            {
                AspectMask = ImageAspectFlags.ColorBit,
                ColorAttachment = 0,
                ClearValue = pendingClear
            };

            var rect = new ClearRect
            {
                Rect = new Rect2D(new Offset2D(0, 0), _currentFramebuffer.Extent),
                BaseArrayLayer = 0,
                LayerCount = 1
            };

            _device.Vk.CmdClearAttachments(CommandBuffer, 1, in attachment, 1, in rect);
        }
    }

    internal void EndRenderPassIfActive()
    {
        if (!_renderPassActive)
            return;

        _device.Vk.CmdEndRenderPass(CommandBuffer);
        _renderPassActive = false;
    }

    internal DescriptorSet AllocateDescriptorSet(DescriptorSetLayout layout)
    {
        var allocInfo = new DescriptorSetAllocateInfo
        {
            SType = StructureType.DescriptorSetAllocateInfo,
            DescriptorPool = DescriptorPool,
            DescriptorSetCount = 1,
            PSetLayouts = &layout
        };

        DescriptorSet set;
        VulkanDevice.Check(_device.Vk.AllocateDescriptorSets(_device.Device, in allocInfo, out set), "vkAllocateDescriptorSets");
        return set;
    }

    internal void Reset()
    {
        EndRenderPassIfActive();
        _currentFramebuffer = null;
        _pendingClears.Clear();

        _device.Vk.ResetCommandPool(_device.Device, CommandPool, 0);
        _device.Vk.ResetDescriptorPool(_device.Device, DescriptorPool, 0);
    }

    public void WaitForGpu()
    {
        if (InFlightFence.Handle == 0)
            return;

        Fence fence = InFlightFence;
        _ = _device.Vk.WaitForFences(_device.Device, 1, in fence, true, ulong.MaxValue);
        _device.Vk.ResetFences(_device.Device, 1, in fence);
    }

    private void CreateSyncObjects()
    {
        var semInfo = new SemaphoreCreateInfo { SType = StructureType.SemaphoreCreateInfo };
        VulkanDevice.Check(_device.Vk.CreateSemaphore(_device.Device, in semInfo, null, out Semaphore imageAvailable), "vkCreateSemaphore");
        VulkanDevice.Check(_device.Vk.CreateSemaphore(_device.Device, in semInfo, null, out Semaphore renderFinished), "vkCreateSemaphore");

        ImageAvailable = imageAvailable;
        RenderFinished = renderFinished;

        var fenceInfo = new FenceCreateInfo
        {
            SType = StructureType.FenceCreateInfo,
            Flags = FenceCreateFlags.FenceCreateSignaledBit
        };

        VulkanDevice.Check(_device.Vk.CreateFence(_device.Device, in fenceInfo, null, out Fence fence), "vkCreateFence");
        InFlightFence = fence;
    }

    private void CreateCommandPoolAndBuffer()
    {
        var poolInfo = new CommandPoolCreateInfo
        {
            SType = StructureType.CommandPoolCreateInfo,
            Flags = CommandPoolCreateFlags.CommandPoolCreateResetCommandBufferBit,
            QueueFamilyIndex = _device.GraphicsQueueFamilyIndex
        };

        VulkanDevice.Check(_device.Vk.CreateCommandPool(_device.Device, in poolInfo, null, out CommandPool pool), "vkCreateCommandPool");
        CommandPool = pool;

        var allocInfo = new CommandBufferAllocateInfo
        {
            SType = StructureType.CommandBufferAllocateInfo,
            CommandPool = CommandPool,
            Level = CommandBufferLevel.Primary,
            CommandBufferCount = 1
        };

        VulkanDevice.Check(_device.Vk.AllocateCommandBuffers(_device.Device, in allocInfo, out CommandBuffer cmd), "vkAllocateCommandBuffers");
        CommandBuffer = cmd;
    }

    private void CreateDescriptorPool()
    {
        const uint maxSets = 8192;

        DescriptorPoolSize* sizes = stackalloc DescriptorPoolSize[3];
        sizes[0] = new DescriptorPoolSize(DescriptorType.UniformBuffer, maxSets);
        sizes[1] = new DescriptorPoolSize(DescriptorType.SampledImage, maxSets);
        sizes[2] = new DescriptorPoolSize(DescriptorType.Sampler, maxSets);

        var poolInfo = new DescriptorPoolCreateInfo
        {
            SType = StructureType.DescriptorPoolCreateInfo,
            Flags = DescriptorPoolCreateFlags.DescriptorPoolCreateFreeDescriptorSetBit,
            MaxSets = maxSets,
            PoolSizeCount = 3,
            PPoolSizes = sizes
        };

        VulkanDevice.Check(_device.Vk.CreateDescriptorPool(_device.Device, in poolInfo, null, out DescriptorPool pool), "vkCreateDescriptorPool");
        DescriptorPool = pool;
    }
}
