using System.Drawing;

namespace MirClient.Rendering.Vulkan;

public readonly struct VulkanFrame(
    VulkanDevice device,
    VulkanCommandList commandList,
    VulkanFramebuffer swapchainFramebuffer,
    Size backBufferSize,
    int deviceVersion)
{
    public VulkanDevice Device { get; } = device;
    public VulkanCommandList CommandList { get; } = commandList;
    public VulkanFramebuffer SwapchainFramebuffer { get; } = swapchainFramebuffer;
    public Size BackBufferSize { get; } = backBufferSize;
    public int DeviceVersion { get; } = deviceVersion;
}

