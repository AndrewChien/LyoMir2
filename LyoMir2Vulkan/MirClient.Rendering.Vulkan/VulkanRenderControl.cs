using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MirClient.Rendering.Vulkan;

public sealed class VulkanRenderControl : UserControl
{
    private readonly object _gate = new();

    private VulkanDevice? _device;
    private VulkanSwapchain? _swapchain;
    private VulkanCommandList? _commandList;
    private bool _swapchainVsync;

    public int DeviceVersion { get; private set; }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    public VulkanRenderControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque | ControlStyles.UserPaint | ControlStyles.Selectable, true);
        TabStop = true;
        UpdateStyles();
    }

    [Browsable(false)]
    public bool IsInitialized => _device != null && _swapchain != null && _commandList != null;

    [DefaultValue(true)]
    public bool VSync { get; set; } = true;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (DesignMode)
            return;

        InitializeDeviceResources();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (!DesignMode)
            DisposeDeviceResources();

        base.OnHandleDestroyed(e);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);

        if (!IsInitialized)
            return;

        ResizeSwapChain();
    }

    protected override bool IsInputKey(Keys keyData) => true;

    public void Render(Color4 clearColor)
    {
        Render(clearColor, static _ => { });
    }

    public void Render(Color4 clearColor, Action<VulkanFrame> draw)
    {
        ArgumentNullException.ThrowIfNull(draw);

        lock (_gate)
        {
            if (!IsInitialized)
                return;

            if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
                return;

            try
            {
                if (_swapchainVsync != VSync)
                    ResizeSwapChain();

                VulkanDevice device = _device!;
                VulkanSwapchain swapchain = _swapchain!;
                VulkanCommandList cl = _commandList!;

                cl.WaitForGpu();

                var acquire = swapchain.AcquireNextImage(cl.ImageAvailable, out uint imageIndex);
                if (acquire == Silk.NET.Vulkan.Result.ErrorOutOfDateKhr)
                {
                    ResizeSwapChain();
                    return;
                }
                if (acquire != Silk.NET.Vulkan.Result.Success && acquire != Silk.NET.Vulkan.Result.SuboptimalKhr)
                {
                    VulkanLog.Error($"vkAcquireNextImageKHR returned {acquire}; recreating device resources.");
                    HandleDeviceLost();
                    return;
                }

                VulkanFramebuffer framebuffer = swapchain.GetFramebuffer(imageIndex);
                var backBufferSize = new System.Drawing.Size(framebuffer.Width, framebuffer.Height);

                cl.Begin();
                cl.SetFramebuffer(framebuffer);
                cl.ClearColorTarget(0, clearColor.ToRgbaFloat());

                draw(new VulkanFrame(device, cl, framebuffer, backBufferSize, DeviceVersion));

                cl.End();

                unsafe
                {
                    Silk.NET.Vulkan.Semaphore imageAvailable = cl.ImageAvailable;
                    Silk.NET.Vulkan.Semaphore renderFinished = cl.RenderFinished;
                    Silk.NET.Vulkan.CommandBuffer cmd = cl.CommandBuffer;

                    Silk.NET.Vulkan.PipelineStageFlags waitStages = Silk.NET.Vulkan.PipelineStageFlags.ColorAttachmentOutputBit;

                    var submitInfo = new Silk.NET.Vulkan.SubmitInfo
                    {
                        SType = Silk.NET.Vulkan.StructureType.SubmitInfo,
                        WaitSemaphoreCount = 1,
                        PWaitSemaphores = &imageAvailable,
                        PWaitDstStageMask = &waitStages,
                        CommandBufferCount = 1,
                        PCommandBuffers = &cmd,
                        SignalSemaphoreCount = 1,
                        PSignalSemaphores = &renderFinished
                    };

                    VulkanDevice.Check(device.Vk.QueueSubmit(device.GraphicsQueue, 1, in submitInfo, cl.InFlightFence), "vkQueueSubmit");

                    var present = swapchain.Present(device.GraphicsQueue, imageIndex, renderFinished);
                    if (present is Silk.NET.Vulkan.Result.ErrorOutOfDateKhr or Silk.NET.Vulkan.Result.SuboptimalKhr)
                        ResizeSwapChain();
                    else if (present != Silk.NET.Vulkan.Result.Success)
                        VulkanLog.Error($"vkQueuePresentKHR returned {present}");
                }
            }
            catch (Exception ex)
            {
                VulkanLog.Error("VulkanRenderControl.Render failed; recreating device resources.", ex);
                HandleDeviceLost();
            }
        }
    }

    private void InitializeDeviceResources()
    {
        lock (_gate)
        {
            if (_device != null || _swapchain != null || _commandList != null)
                return;

            IntPtr hinstance = GetModuleHandle(lpModuleName: null);

            _device = new VulkanDevice(hwnd: Handle, hinstance: hinstance);
            _swapchain = new VulkanSwapchain(_device, width: (uint)Math.Max(1, ClientSize.Width), height: (uint)Math.Max(1, ClientSize.Height), vsync: VSync);
            _commandList = new VulkanCommandList(_device);
            _swapchainVsync = VSync;
            DeviceVersion++;
        }
    }

    private void ResizeSwapChain()
    {
        lock (_gate)
        {
            if (_device == null || _swapchain == null)
                return;

            if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
                return;

            try
            {
                Silk.NET.Vulkan.Format oldFormat = _swapchain.ColorFormat;
                _swapchain.Recreate(
                    width: (uint)Math.Max(1, ClientSize.Width),
                    height: (uint)Math.Max(1, ClientSize.Height),
                    vsync: VSync);
                _swapchainVsync = VSync;

                if (_swapchain.ColorFormat != oldFormat)
                    DeviceVersion++;
            }
            catch (Exception ex)
            {
                VulkanLog.Error("VulkanRenderControl.ResizeSwapChain failed; recreating device resources.", ex);
                HandleDeviceLost();
            }
        }
    }

    private void DisposeDeviceResources()
    {
        lock (_gate)
        {
            try { _device?.Vk.DeviceWaitIdle(_device.Device); } catch { /* ignore */ }

            _commandList?.Dispose();
            _commandList = null;

            _swapchain?.Dispose();
            _swapchain = null;

            _device?.Dispose();
            _device = null;
        }
    }

    private void HandleDeviceLost()
    {
        VulkanLog.Error($"VulkanRenderControl.HandleDeviceLost (DeviceVersion={DeviceVersion})");
        DisposeDeviceResources();
        InitializeDeviceResources();
    }
}

