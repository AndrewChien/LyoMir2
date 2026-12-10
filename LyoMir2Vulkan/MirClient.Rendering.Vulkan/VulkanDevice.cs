using Silk.NET.Core;
using Silk.NET.Core.Native;
using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Buffer = Silk.NET.Vulkan.Buffer;
using Image = Silk.NET.Vulkan.Image;
using ImageLayout = Silk.NET.Vulkan.ImageLayout;

namespace MirClient.Rendering.Vulkan;

public sealed unsafe class VulkanDevice : IDisposable
{
    private readonly Dictionary<RenderPassKey, RenderPass> _renderPassCache = new();
    private bool _disposed;

    internal Vk Vk { get; } = Vk.GetApi();
    internal Instance Instance { get; private set; }
    internal PhysicalDevice PhysicalDevice { get; private set; }
    internal Device Device { get; private set; }
    internal Queue GraphicsQueue { get; private set; }
    internal uint GraphicsQueueFamilyIndex { get; private set; }

    internal KhrSurface KhrSurface { get; private set; }
    internal KhrWin32Surface KhrWin32Surface { get; private set; }
    internal KhrSwapchain KhrSwapchain { get; private set; }

    internal SurfaceKHR Surface { get; private set; }

    internal CommandPool UploadCommandPool { get; private set; }
    internal PhysicalDeviceMemoryProperties MemoryProperties { get; private set; }

    public VulkanDevice(nint hwnd, nint hinstance)
    {
        CreateInstance();
        LoadInstanceExtensions();
        CreateSurface(hwnd, hinstance);
        PickPhysicalDevice();
        CreateLogicalDevice();
        CreateUploadCommandPool();
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        try
        {
            if (Device.Handle != 0)
                Vk.DeviceWaitIdle(Device);
        }
        catch
        {
            // ignore
        }

        foreach (RenderPass rp in _renderPassCache.Values)
        {
            try { Vk.DestroyRenderPass(Device, rp, null); } catch { /* ignore */ }
        }
        _renderPassCache.Clear();

        if (UploadCommandPool.Handle != 0)
        {
            try { Vk.DestroyCommandPool(Device, UploadCommandPool, null); } catch { /* ignore */ }
            UploadCommandPool = default;
        }

        if (Device.Handle != 0)
        {
            try { Vk.DestroyDevice(Device, null); } catch { /* ignore */ }
            Device = default;
        }

        if (Surface.Handle != 0)
        {
            try { KhrSurface.DestroySurface(Instance, Surface, null); } catch { /* ignore */ }
            Surface = default;
        }

        if (Instance.Handle != 0)
        {
            try { Vk.DestroyInstance(Instance, null); } catch { /* ignore */ }
            Instance = default;
        }
    }

    internal RenderPass GetOrCreateRenderPass(Format format, ImageLayout initialLayout, ImageLayout finalLayout)
    {
        var key = new RenderPassKey(format, initialLayout, finalLayout);
        if (_renderPassCache.TryGetValue(key, out RenderPass cached))
            return cached;

        RenderPass created = CreateRenderPass(format, initialLayout, finalLayout);
        _renderPassCache.Add(key, created);
        return created;
    }

    internal uint FindMemoryType(uint typeFilter, MemoryPropertyFlags properties)
    {
        for (uint i = 0; i < MemoryProperties.MemoryTypeCount; i++)
        {
            bool typeMatch = (typeFilter & (1u << (int)i)) != 0;
            if (!typeMatch)
                continue;

            MemoryPropertyFlags flags = MemoryProperties.MemoryTypes[(int)i].PropertyFlags;
            if ((flags & properties) == properties)
                return i;
        }

        throw new InvalidOperationException($"Failed to find Vulkan memory type for flags: {properties}.");
    }

    internal (Buffer Buffer, DeviceMemory Memory, nint Mapped) CreateBuffer(
        ulong size,
        BufferUsageFlags usage,
        MemoryPropertyFlags properties,
        bool map)
    {
        var bufferInfo = new BufferCreateInfo
        {
            SType = StructureType.BufferCreateInfo,
            Size = size,
            Usage = usage,
            SharingMode = SharingMode.Exclusive
        };

        Buffer buffer;
        Check(Vk.CreateBuffer(Device, in bufferInfo, null, out buffer), "vkCreateBuffer");

        MemoryRequirements req;
        Vk.GetBufferMemoryRequirements(Device, buffer, out req);

        uint memoryTypeIndex = FindMemoryType(req.MemoryTypeBits, properties);

        var allocInfo = new MemoryAllocateInfo
        {
            SType = StructureType.MemoryAllocateInfo,
            AllocationSize = req.Size,
            MemoryTypeIndex = memoryTypeIndex
        };

        DeviceMemory memory;
        Check(Vk.AllocateMemory(Device, in allocInfo, null, out memory), "vkAllocateMemory(buffer)");
        Check(Vk.BindBufferMemory(Device, buffer, memory, 0), "vkBindBufferMemory");

        nint mapped = 0;
        if (map)
        {
            void* p;
            Check(Vk.MapMemory(Device, memory, 0, size, 0, &p), "vkMapMemory");
            mapped = (nint)p;
        }

        return (buffer, memory, mapped);
    }

    internal (Image Image, DeviceMemory Memory) CreateImage2D(
        uint width,
        uint height,
        Format format,
        ImageUsageFlags usage,
        MemoryPropertyFlags properties)
    {
        var imageInfo = new ImageCreateInfo
        {
            SType = StructureType.ImageCreateInfo,
            ImageType = ImageType.Type2D,
            Format = format,
            Extent = new Extent3D(width, height, depth: 1),
            MipLevels = 1,
            ArrayLayers = 1,
            Samples = SampleCountFlags.Count1Bit,
            Tiling = ImageTiling.Optimal,
            Usage = usage,
            SharingMode = SharingMode.Exclusive,
            InitialLayout = ImageLayout.Undefined
        };

        Image image;
        Check(Vk.CreateImage(Device, in imageInfo, null, out image), "vkCreateImage");

        MemoryRequirements req;
        Vk.GetImageMemoryRequirements(Device, image, out req);

        uint memoryTypeIndex = FindMemoryType(req.MemoryTypeBits, properties);

        var allocInfo = new MemoryAllocateInfo
        {
            SType = StructureType.MemoryAllocateInfo,
            AllocationSize = req.Size,
            MemoryTypeIndex = memoryTypeIndex
        };

        DeviceMemory memory;
        Check(Vk.AllocateMemory(Device, in allocInfo, null, out memory), "vkAllocateMemory(image)");
        Check(Vk.BindImageMemory(Device, image, memory, 0), "vkBindImageMemory");

        return (image, memory);
    }

    internal ImageView CreateImageView(Image image, Format format, ImageAspectFlags aspect)
    {
        var viewInfo = new ImageViewCreateInfo
        {
            SType = StructureType.ImageViewCreateInfo,
            Image = image,
            ViewType = ImageViewType.Type2D,
            Format = format,
            SubresourceRange = new ImageSubresourceRange(aspect, baseMipLevel: 0, levelCount: 1, baseArrayLayer: 0, layerCount: 1)
        };

        ImageView view;
        Check(Vk.CreateImageView(Device, in viewInfo, null, out view), "vkCreateImageView");
        return view;
    }

    internal void SubmitImmediate(Action<CommandBuffer> record)
    {
        var allocInfo = new CommandBufferAllocateInfo
        {
            SType = StructureType.CommandBufferAllocateInfo,
            CommandPool = UploadCommandPool,
            Level = CommandBufferLevel.Primary,
            CommandBufferCount = 1
        };

        CommandBuffer cmd;
        Check(Vk.AllocateCommandBuffers(Device, in allocInfo, out cmd), "vkAllocateCommandBuffers");

        try
        {
            var beginInfo = new CommandBufferBeginInfo
            {
                SType = StructureType.CommandBufferBeginInfo,
                Flags = CommandBufferUsageFlags.OneTimeSubmitBit
            };

            Check(Vk.BeginCommandBuffer(cmd, in beginInfo), "vkBeginCommandBuffer");
            record(cmd);
            Check(Vk.EndCommandBuffer(cmd), "vkEndCommandBuffer");

            var submitInfo = new SubmitInfo
            {
                SType = StructureType.SubmitInfo,
                CommandBufferCount = 1,
            };

            submitInfo.PCommandBuffers = &cmd;

            Check(Vk.QueueSubmit(GraphicsQueue, 1, in submitInfo, fence: default), "vkQueueSubmit");
            Check(Vk.QueueWaitIdle(GraphicsQueue), "vkQueueWaitIdle");
        }
        finally
        {
            Vk.FreeCommandBuffers(Device, UploadCommandPool, 1, in cmd);
        }
    }

    internal void TransitionImageLayout(CommandBuffer cmd, Image image, ImageLayout oldLayout, ImageLayout newLayout, ImageAspectFlags aspect)
    {
        var barrier = new ImageMemoryBarrier
        {
            SType = StructureType.ImageMemoryBarrier,
            OldLayout = oldLayout,
            NewLayout = newLayout,
            SrcQueueFamilyIndex = Vk.QueueFamilyIgnored,
            DstQueueFamilyIndex = Vk.QueueFamilyIgnored,
            Image = image,
            SubresourceRange = new ImageSubresourceRange(aspect, 0, 1, 0, 1)
        };

        PipelineStageFlags srcStage;
        PipelineStageFlags dstStage;

        if (oldLayout == ImageLayout.Undefined && newLayout == ImageLayout.TransferDstOptimal)
        {
            barrier.SrcAccessMask = 0;
            barrier.DstAccessMask = AccessFlags.TransferWriteBit;
            srcStage = PipelineStageFlags.TopOfPipeBit;
            dstStage = PipelineStageFlags.TransferBit;
        }
        else if (oldLayout == ImageLayout.TransferDstOptimal && newLayout == ImageLayout.ShaderReadOnlyOptimal)
        {
            barrier.SrcAccessMask = AccessFlags.TransferWriteBit;
            barrier.DstAccessMask = AccessFlags.ShaderReadBit;
            srcStage = PipelineStageFlags.TransferBit;
            dstStage = PipelineStageFlags.FragmentShaderBit;
        }
        else if (oldLayout == ImageLayout.Undefined && newLayout == ImageLayout.ShaderReadOnlyOptimal)
        {
            barrier.SrcAccessMask = 0;
            barrier.DstAccessMask = AccessFlags.ShaderReadBit;
            srcStage = PipelineStageFlags.TopOfPipeBit;
            dstStage = PipelineStageFlags.FragmentShaderBit;
        }
        else
        {
            barrier.SrcAccessMask = 0;
            barrier.DstAccessMask = 0;
            srcStage = PipelineStageFlags.TopOfPipeBit;
            dstStage = PipelineStageFlags.BottomOfPipeBit;
        }

        Vk.CmdPipelineBarrier(
            cmd,
            srcStage,
            dstStage,
            dependencyFlags: 0,
            memoryBarrierCount: 0,
            pMemoryBarriers: null,
            bufferMemoryBarrierCount: 0,
            pBufferMemoryBarriers: null,
            imageMemoryBarrierCount: 1,
            in barrier);
    }

    internal void CopyBufferToImage(CommandBuffer cmd, Buffer buffer, Image image, uint width, uint height)
    {
        var region = new BufferImageCopy
        {
            BufferOffset = 0,
            BufferRowLength = 0,
            BufferImageHeight = 0,
            ImageSubresource = new ImageSubresourceLayers(ImageAspectFlags.ColorBit, mipLevel: 0, baseArrayLayer: 0, layerCount: 1),
            ImageOffset = new Offset3D(0, 0, 0),
            ImageExtent = new Extent3D(width, height, 1)
        };

        Vk.CmdCopyBufferToImage(cmd, buffer, image, ImageLayout.TransferDstOptimal, 1, in region);
    }

    internal void DestroyImage(Image image, DeviceMemory memory, ImageView view)
    {
        if (view.Handle != 0)
            Vk.DestroyImageView(Device, view, null);
        if (image.Handle != 0)
            Vk.DestroyImage(Device, image, null);
        if (memory.Handle != 0)
            Vk.FreeMemory(Device, memory, null);
    }

    internal void DestroyBuffer(Buffer buffer, DeviceMemory memory, nint mapped)
    {
        if (mapped != 0 && memory.Handle != 0)
        {
            try { Vk.UnmapMemory(Device, memory); } catch { /* ignore */ }
        }

        if (buffer.Handle != 0)
            Vk.DestroyBuffer(Device, buffer, null);
        if (memory.Handle != 0)
            Vk.FreeMemory(Device, memory, null);
    }

    private void CreateInstance()
    {
        string[] instanceExtensions =
        [
            KhrSurface.ExtensionName,
            KhrWin32Surface.ExtensionName
        ];

        nint ppExtensions = SilkMarshal.StringArrayToPtr(instanceExtensions);

        try
        {
                var appInfo = new ApplicationInfo
                {
                    SType = StructureType.ApplicationInfo,
                    PApplicationName = (byte*)SilkMarshal.StringToPtr("MirClient"),
                    ApplicationVersion = new Version32(1, 0, 0),
                    PEngineName = (byte*)SilkMarshal.StringToPtr("MirClient"),
                    EngineVersion = new Version32(1, 0, 0),
                    ApiVersion = Vk.Version10
                };

            try
            {
                var createInfo = new InstanceCreateInfo
                {
                    SType = StructureType.InstanceCreateInfo,
                    PApplicationInfo = &appInfo,
                    EnabledExtensionCount = (uint)instanceExtensions.Length,
                    PpEnabledExtensionNames = (byte**)ppExtensions
                };

                Check(Vk.CreateInstance(in createInfo, null, out Instance instance), "vkCreateInstance");
                Instance = instance;
            }
            finally
            {
                SilkMarshal.Free((nint)appInfo.PApplicationName);
                SilkMarshal.Free((nint)appInfo.PEngineName);
            }
        }
        finally
        {
            SilkMarshal.Free(ppExtensions);
        }
    }

    private void LoadInstanceExtensions()
    {
        if (!Vk.TryGetInstanceExtension(Instance, out KhrSurface khrSurface))
            throw new NotSupportedException("VK_KHR_surface is not available.");

        if (!Vk.TryGetInstanceExtension(Instance, out KhrWin32Surface khrWin32Surface))
            throw new NotSupportedException("VK_KHR_win32_surface is not available.");

        KhrSurface = khrSurface;
        KhrWin32Surface = khrWin32Surface;
    }

    private void CreateSurface(nint hwnd, nint hinstance)
    {
        var createInfo = new Win32SurfaceCreateInfoKHR
        {
            SType = StructureType.Win32SurfaceCreateInfoKhr,
            Hwnd = hwnd,
            Hinstance = hinstance
        };

        Check(KhrWin32Surface.CreateWin32Surface(Instance, in createInfo, null, out SurfaceKHR surface), "vkCreateWin32SurfaceKHR");
        Surface = surface;
    }

    private void PickPhysicalDevice()
    {
        uint count = 0;
        Check(Vk.EnumeratePhysicalDevices(Instance, ref count, null), "vkEnumeratePhysicalDevices(count)");
        if (count == 0)
            throw new NotSupportedException("No Vulkan physical devices found.");

        var devices = new PhysicalDevice[count];
        fixed (PhysicalDevice* pDevices = devices)
        {
            Check(Vk.EnumeratePhysicalDevices(Instance, ref count, pDevices), "vkEnumeratePhysicalDevices(list)");
        }

        foreach (PhysicalDevice pd in devices)
        {
            if (!TryPickGraphicsQueueFamily(pd, out uint queueFamily))
                continue;

            if (!DeviceSupportsSwapchain(pd))
                continue;

            PhysicalDevice = pd;
            GraphicsQueueFamilyIndex = queueFamily;

            Vk.GetPhysicalDeviceMemoryProperties(PhysicalDevice, out PhysicalDeviceMemoryProperties memProps);
            MemoryProperties = memProps;

            return;
        }

        throw new NotSupportedException("No suitable Vulkan physical device found (graphics + present + swapchain).");
    }

    private bool TryPickGraphicsQueueFamily(PhysicalDevice pd, out uint queueFamilyIndex)
    {
        queueFamilyIndex = 0;

        uint count = 0;
        Vk.GetPhysicalDeviceQueueFamilyProperties(pd, ref count, null);
        if (count == 0)
            return false;

        var families = new QueueFamilyProperties[count];
        fixed (QueueFamilyProperties* pFamilies = families)
        {
            Vk.GetPhysicalDeviceQueueFamilyProperties(pd, ref count, pFamilies);
        }

        for (uint i = 0; i < count; i++)
        {
            bool graphics = (families[i].QueueFlags & QueueFlags.QueueGraphicsBit) != 0;
            if (!graphics)
                continue;

            Bool32 presentSupport = false;
            _ = KhrSurface.GetPhysicalDeviceSurfaceSupport(pd, i, Surface, out presentSupport);
            if (!presentSupport)
                continue;

            queueFamilyIndex = i;
            return true;
        }

        return false;
    }

    private bool DeviceSupportsSwapchain(PhysicalDevice pd)
    {
        uint count = 0;
        _ = Vk.EnumerateDeviceExtensionProperties(pd, (byte*)null, ref count, null);
        if (count == 0)
            return false;

        var extProps = new ExtensionProperties[count];
        fixed (ExtensionProperties* p = extProps)
        {
            _ = Vk.EnumerateDeviceExtensionProperties(pd, (byte*)null, ref count, p);
        }

        for (int i = 0; i < extProps.Length; i++)
        {
            fixed (byte* pName = extProps[i].ExtensionName)
            {
                string? name = SilkMarshal.PtrToString((nint)pName);
                if (string.Equals(name, KhrSwapchain.ExtensionName, StringComparison.Ordinal))
                    return true;
            }
        }

        return false;
    }

    private void CreateLogicalDevice()
    {
        float queuePriority = 1f;

        var queueCreateInfo = new DeviceQueueCreateInfo
        {
            SType = StructureType.DeviceQueueCreateInfo,
            QueueFamilyIndex = GraphicsQueueFamilyIndex,
            QueueCount = 1,
            PQueuePriorities = &queuePriority
        };

        string[] deviceExtensions = [KhrSwapchain.ExtensionName];
        nint ppDeviceExtensions = SilkMarshal.StringArrayToPtr(deviceExtensions);

        try
        {
            var createInfo = new DeviceCreateInfo
            {
                SType = StructureType.DeviceCreateInfo,
                QueueCreateInfoCount = 1,
                PQueueCreateInfos = &queueCreateInfo,
                EnabledExtensionCount = (uint)deviceExtensions.Length,
                PpEnabledExtensionNames = (byte**)ppDeviceExtensions
            };

            Check(Vk.CreateDevice(PhysicalDevice, in createInfo, null, out Device device), "vkCreateDevice");
            Device = device;
        }
        finally
        {
            SilkMarshal.Free(ppDeviceExtensions);
        }

        Vk.GetDeviceQueue(Device, GraphicsQueueFamilyIndex, queueIndex: 0, out Queue queue);
        GraphicsQueue = queue;

        if (!Vk.TryGetDeviceExtension(Instance, Device, out KhrSwapchain khrSwapchain))
            throw new NotSupportedException("VK_KHR_swapchain is not available.");
        KhrSwapchain = khrSwapchain;
    }

    private void CreateUploadCommandPool()
    {
        var poolInfo = new CommandPoolCreateInfo
        {
            SType = StructureType.CommandPoolCreateInfo,
            Flags = CommandPoolCreateFlags.CommandPoolCreateTransientBit,
            QueueFamilyIndex = GraphicsQueueFamilyIndex
        };

        Check(Vk.CreateCommandPool(Device, in poolInfo, null, out CommandPool pool), "vkCreateCommandPool");
        UploadCommandPool = pool;
    }

    private RenderPass CreateRenderPass(Format format, ImageLayout initialLayout, ImageLayout finalLayout)
    {
        var attachment = new AttachmentDescription
        {
            Format = format,
            Samples = SampleCountFlags.Count1Bit,
            LoadOp = AttachmentLoadOp.Load,
            StoreOp = AttachmentStoreOp.Store,
            StencilLoadOp = AttachmentLoadOp.DontCare,
            StencilStoreOp = AttachmentStoreOp.DontCare,
            InitialLayout = initialLayout,
            FinalLayout = finalLayout
        };

        var colorRef = new AttachmentReference
        {
            Attachment = 0,
            Layout = ImageLayout.ColorAttachmentOptimal
        };

        var subpass = new SubpassDescription
        {
            PipelineBindPoint = PipelineBindPoint.Graphics,
            ColorAttachmentCount = 1,
            PColorAttachments = &colorRef
        };

        var dependencyIn = new SubpassDependency
        {
            SrcSubpass = Vk.SubpassExternal,
            DstSubpass = 0,
            SrcStageMask = PipelineStageFlags.ColorAttachmentOutputBit | PipelineStageFlags.FragmentShaderBit,
            DstStageMask = PipelineStageFlags.ColorAttachmentOutputBit,
            SrcAccessMask = AccessFlags.ColorAttachmentWriteBit | AccessFlags.ShaderReadBit,
            DstAccessMask = AccessFlags.ColorAttachmentReadBit | AccessFlags.ColorAttachmentWriteBit
        };

        SubpassDependency dependencyOut;
        if (finalLayout == ImageLayout.PresentSrcKhr)
        {
            dependencyOut = new SubpassDependency
            {
                SrcSubpass = 0,
                DstSubpass = Vk.SubpassExternal,
                SrcStageMask = PipelineStageFlags.ColorAttachmentOutputBit,
                DstStageMask = PipelineStageFlags.BottomOfPipeBit,
                SrcAccessMask = AccessFlags.ColorAttachmentWriteBit,
                DstAccessMask = 0
            };
        }
        else
        {
            dependencyOut = new SubpassDependency
            {
                SrcSubpass = 0,
                DstSubpass = Vk.SubpassExternal,
                SrcStageMask = PipelineStageFlags.ColorAttachmentOutputBit,
                DstStageMask = PipelineStageFlags.FragmentShaderBit,
                SrcAccessMask = AccessFlags.ColorAttachmentWriteBit,
                DstAccessMask = AccessFlags.ShaderReadBit
            };
        }

        SubpassDependency* dependencies = stackalloc SubpassDependency[2] { dependencyIn, dependencyOut };

        var renderPassInfo = new RenderPassCreateInfo
        {
            SType = StructureType.RenderPassCreateInfo,
            AttachmentCount = 1,
            PAttachments = &attachment,
            SubpassCount = 1,
            PSubpasses = &subpass,
            DependencyCount = 2,
            PDependencies = dependencies
        };

        RenderPass rp;
        Check(Vk.CreateRenderPass(Device, in renderPassInfo, null, out rp), "vkCreateRenderPass");
        return rp;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Check(Result result, string api)
    {
        if (result != Result.Success)
            throw new InvalidOperationException($"{api} failed: {result}.");
    }

    private readonly record struct RenderPassKey(Format Format, ImageLayout InitialLayout, ImageLayout FinalLayout);
}
