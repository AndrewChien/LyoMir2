using DrawingRectangle = System.Drawing.Rectangle;
using DrawingSize = System.Drawing.Size;
using Silk.NET.Vulkan;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Buffer = Silk.NET.Vulkan.Buffer;

namespace MirClient.Rendering.Vulkan;

public enum SpriteSampler
{
    Point,
    Linear
}

public enum SpriteBlendMode
{
    Opaque,
    AlphaBlend,
    Additive,
    Multiply,
    SourceColorAdd,
    BeBlend,
    Shadow,
    InverseMultiply,
    SourceColor,
    FxAnti
}

public readonly struct SpriteBatchStats(int drawCalls, int textureBinds, int sprites, int scissorChanges)
{
    public int DrawCalls { get; } = drawCalls;
    public int TextureBinds { get; } = textureBinds;
    public int Sprites { get; } = sprites;
    public int ScissorChanges { get; } = scissorChanges;
}

public sealed unsafe partial class VulkanSpriteBatch : IDisposable
{
    private const int DefaultMaxSprites = 2048;
    private const int VertexStreamPageMultiplier = 4;
    private static readonly uint VertexStride = (uint)Unsafe.SizeOf<SpriteVertex>();

    private readonly VulkanDevice _device;
    private readonly Vk _vk;

    private bool _disposed;

    private readonly Dictionary<PipelineCacheKey, PipelineSet> _pipelines = new();
    private readonly Dictionary<ResourceSetKey, DescriptorSet> _descriptorSets = new();
    private ulong _descriptorSetsFrameId;

    private DescriptorSetLayout _descriptorSetLayout;
    private PipelineLayout _pipelineLayout;

    private ShaderModule _vertexShader;
    private ShaderModule _fragmentShader;

    private Sampler _samplerPoint;
    private Sampler _samplerLinear;

    private sealed class VertexStreamPage
    {
        public Buffer Buffer;
        public DeviceMemory Memory;
        public nint Mapped;
        public uint CapacityVertices;
    }

    private readonly List<VertexStreamPage> _vertexStreamPages = new();
    private ulong _vertexStreamFrameId;
    private int _vertexStreamPageIndex;
    private uint _vertexStreamVertexCursor;

    private Buffer _indexBuffer;
    private DeviceMemory _indexMemory;
    private nint _indexMapped;

    private SpriteVertex[] _vertices = Array.Empty<SpriteVertex>();
    private uint[] _indices = Array.Empty<uint>();
    private int _maxSprites;

    private VulkanCommandList? _commandList;
    private DrawingSize _viewportSize;
    private VulkanViewTransform _viewTransform;
    private bool _hasViewTransform;
    private Vector2 _viewScale = Vector2.One;
    private Vector2 _viewOffset = Vector2.Zero;
    private DrawingRectangle? _baseScissorRect;
    private DrawingRectangle? _scissorRect;
    private SpriteSampler _sampler;
    private SpriteBlendMode _blendMode;
    private bool _begun;

    private VulkanTexture2D? _currentTexture;
    private DescriptorSet _currentDescriptorSet;
    private int _spriteCount;

    private int _statDrawCalls;
    private int _statTextureBinds;
    private int _statSprites;
    private int _statScissorChanges;

    public VulkanSpriteBatch(VulkanDevice device, int maxSprites = DefaultMaxSprites)
    {
        _device = device ?? throw new ArgumentNullException(nameof(device));
        _vk = _device.Vk;

        EnsureCapacity(Math.Max(1, maxSprites));
        CreateDeviceResources();
    }

    public SpriteBatchStats Stats => new(_statDrawCalls, _statTextureBinds, _statSprites, _statScissorChanges);

    internal DrawingRectangle? CurrentScissorRect => _scissorRect;

    // When enabled, all draws are forced through the sprite shader's grayscale branch (see VulkanSpriteBatch.Resources.cs).
    // We keep alpha, and convert the requested tint color to a grayscale multiplier to preserve relative brightness.
    public bool ForceGrayscale { get; set; }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        End();

        foreach (PipelineSet set in _pipelines.Values)
            set.Dispose(_device);
        _pipelines.Clear();

        _descriptorSets.Clear();

        if (_samplerLinear.Handle != 0)
        {
            _vk.DestroySampler(_device.Device, _samplerLinear, null);
            _samplerLinear = default;
        }

        if (_samplerPoint.Handle != 0)
        {
            _vk.DestroySampler(_device.Device, _samplerPoint, null);
            _samplerPoint = default;
        }

        if (_vertexShader.Handle != 0)
        {
            _vk.DestroyShaderModule(_device.Device, _vertexShader, null);
            _vertexShader = default;
        }

        if (_fragmentShader.Handle != 0)
        {
            _vk.DestroyShaderModule(_device.Device, _fragmentShader, null);
            _fragmentShader = default;
        }

        if (_pipelineLayout.Handle != 0)
        {
            _vk.DestroyPipelineLayout(_device.Device, _pipelineLayout, null);
            _pipelineLayout = default;
        }

        if (_descriptorSetLayout.Handle != 0)
        {
            _vk.DestroyDescriptorSetLayout(_device.Device, _descriptorSetLayout, null);
            _descriptorSetLayout = default;
        }

        foreach (VertexStreamPage page in _vertexStreamPages)
        {
            _device.DestroyBuffer(page.Buffer, page.Memory, page.Mapped);
        }
        _vertexStreamPages.Clear();

        _device.DestroyBuffer(_indexBuffer, _indexMemory, _indexMapped);
        _indexBuffer = default;
        _indexMemory = default;
        _indexMapped = 0;
    }

    public void Begin(
        VulkanCommandList commandList,
        DrawingSize viewportSize,
        SpriteSampler sampler = SpriteSampler.Point,
        SpriteBlendMode blendMode = SpriteBlendMode.AlphaBlend,
        DrawingRectangle? scissorRect = null)
    {
        if (_begun)
            throw new InvalidOperationException("SpriteBatch.Begin called twice without End.");

        _commandList = commandList ?? throw new ArgumentNullException(nameof(commandList));
        _viewportSize = viewportSize;
        _viewTransform = default;
        _hasViewTransform = false;
        _viewScale = Vector2.One;
        _viewOffset = Vector2.Zero;
        _baseScissorRect = null;
        _sampler = sampler;
        _blendMode = blendMode;
        _scissorRect = ResolveScissorRect(scissorRect);
        _spriteCount = 0;
        _currentTexture = null;
        _currentDescriptorSet = default;
        _statDrawCalls = 0;
        _statTextureBinds = 0;
        _statSprites = 0;
        _statScissorChanges = 0;
        _begun = true;

        BeginInternal();
    }

    public void Begin(
        VulkanCommandList commandList,
        VulkanViewTransform view,
        SpriteSampler sampler = SpriteSampler.Point,
        SpriteBlendMode blendMode = SpriteBlendMode.AlphaBlend,
        DrawingRectangle? scissorRect = null)
    {
        if (_begun)
            throw new InvalidOperationException("SpriteBatch.Begin called twice without End.");

        _commandList = commandList ?? throw new ArgumentNullException(nameof(commandList));
        _viewportSize = view.BackBufferSize;
        _viewTransform = view;
        _hasViewTransform = true;
        _viewScale = view.Scale;
        _viewOffset = view.Offset;
        _baseScissorRect = view.ViewportRect == new DrawingRectangle(0, 0, view.BackBufferSize.Width, view.BackBufferSize.Height)
            ? null
            : view.ViewportRect;

        _sampler = sampler;
        _blendMode = blendMode;
        _scissorRect = ResolveScissorRect(scissorRect);
        _spriteCount = 0;
        _currentTexture = null;
        _currentDescriptorSet = default;
        _statDrawCalls = 0;
        _statTextureBinds = 0;
        _statSprites = 0;
        _statScissorChanges = 0;
        _begun = true;

        BeginInternal();
    }

    private void BeginInternal()
    {
        if (_commandList == null)
            return;

        _commandList.EnsureRenderPassActive();

        if (_vertexStreamFrameId != _commandList.FrameId)
        {
            _vertexStreamFrameId = _commandList.FrameId;
            _vertexStreamPageIndex = 0;
            _vertexStreamVertexCursor = 0;
        }

        if (_descriptorSetsFrameId != _commandList.FrameId)
        {
            _descriptorSetsFrameId = _commandList.FrameId;
            _descriptorSets.Clear();
        }

        SetViewport();
        ApplyScissorState();
        BindPipeline();
        BindBuffers();
        ApplyPushConstants();
    }

    public void End()
    {
        if (!_begun)
            return;

        Flush();

        _begun = false;
        _commandList = null;
        _currentTexture = null;
        _currentDescriptorSet = default;
    }

    public void SetScissorRect(DrawingRectangle? scissorRect)
    {
        if (!_begun)
            throw new InvalidOperationException("SetScissorRect must be called between Begin/End.");

        SetResolvedScissorRect(ResolveScissorRect(scissorRect));
    }

    private void SetResolvedScissorRect(DrawingRectangle? resolvedScissorRect)
    {
        if (_scissorRect == resolvedScissorRect)
            return;

        Flush();
        _scissorRect = resolvedScissorRect;
        ApplyScissorState();
        _statScissorChanges++;
    }

    public void SetBlendMode(SpriteBlendMode blendMode)
    {
        if (!_begun)
            throw new InvalidOperationException("SetBlendMode must be called between Begin/End.");

        if (_blendMode == blendMode)
            return;

        Flush();
        _blendMode = blendMode;
        BindPipeline();
    }

    public void Draw(
        VulkanTexture2D texture,
        DrawingRectangle destination,
        DrawingRectangle? source = null,
        Color4? color = null)
    {
        DrawInternal(texture, destination, source, color, flipHorizontal: false, flipVertical: false);
    }

    private void DrawInternal(
        VulkanTexture2D texture,
        DrawingRectangle destination,
        DrawingRectangle? source,
        Color4? color,
        bool flipHorizontal,
        bool flipVertical)
    {
        if (!_begun)
            throw new InvalidOperationException("Draw must be called between Begin/End.");

        if (_commandList == null)
            throw new InvalidOperationException("SpriteBatch is not initialized.");

        if (_currentTexture != texture)
        {
            Flush();
            _currentTexture = texture ?? throw new ArgumentNullException(nameof(texture));
            _currentDescriptorSet = GetOrCreateDescriptorSet(texture, _sampler);
            BindDescriptorSet(_currentDescriptorSet);
            _statTextureBinds++;
        }

        if (_spriteCount >= _maxSprites)
        {
            Flush();
        }

        Vector4 cv = (color ?? new Color4(1, 1, 1, 1)).ToVector4();
        if (ForceGrayscale && cv.X >= 0f)
        {
            float gray = (cv.X * 0.299f) + (cv.Y * 0.587f) + (cv.Z * 0.114f);
            cv.X = -gray;
            cv.Y = -gray;
            cv.Z = -gray;
        }

        float left = destination.Left;
        float top = destination.Top;
        float right = destination.Right;
        float bottom = destination.Bottom;

        float u0, v0, u1, v1;
        if (source is { } s)
        {
            u0 = s.Left / (float)texture.Width;
            v0 = s.Top / (float)texture.Height;
            u1 = s.Right / (float)texture.Width;
            v1 = s.Bottom / (float)texture.Height;
        }
        else
        {
            u0 = 0;
            v0 = 0;
            u1 = 1;
            v1 = 1;
        }

        if (flipHorizontal)
            (u0, u1) = (u1, u0);
        if (flipVertical)
            (v0, v1) = (v1, v0);

        int baseVertex = _spriteCount * 4;
        _vertices[baseVertex + 0] = new SpriteVertex(new Vector2(left, top), new Vector2(u0, v0), cv);
        _vertices[baseVertex + 1] = new SpriteVertex(new Vector2(right, top), new Vector2(u1, v0), cv);
        _vertices[baseVertex + 2] = new SpriteVertex(new Vector2(right, bottom), new Vector2(u1, v1), cv);
        _vertices[baseVertex + 3] = new SpriteVertex(new Vector2(left, bottom), new Vector2(u0, v1), cv);

        _spriteCount++;
        _statSprites++;
    }

    private void SetViewport()
    {
        if (_commandList == null)
            return;

        var vp = new Viewport
        {
            X = 0,
            Y = 0,
            Width = Math.Max(1, _viewportSize.Width),
            Height = Math.Max(1, _viewportSize.Height),
            MinDepth = 0f,
            MaxDepth = 1f
        };

        _vk.CmdSetViewport(_commandList.CommandBuffer, firstViewport: 0, viewportCount: 1, in vp);
    }

    private void ApplyScissorState()
    {
        if (_commandList == null)
            return;

        DrawingRectangle rect = _scissorRect ?? new DrawingRectangle(0, 0, _viewportSize.Width, _viewportSize.Height);
        DrawingRectangle viewport = new(0, 0, _viewportSize.Width, _viewportSize.Height);
        rect = DrawingRectangle.Intersect(viewport, rect);

        Rect2D scissor;
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            scissor = new Rect2D(new Offset2D(0, 0), new Extent2D(0, 0));
        }
        else
        {
            scissor = new Rect2D(new Offset2D(rect.X, rect.Y), new Extent2D((uint)rect.Width, (uint)rect.Height));
        }

        _vk.CmdSetScissor(_commandList.CommandBuffer, firstScissor: 0, scissorCount: 1, in scissor);
    }

    private void BindPipeline()
    {
        if (_commandList == null)
            return;

        VulkanFramebuffer? fb = _commandList.CurrentFramebuffer;
        if (fb == null)
            throw new InvalidOperationException("No framebuffer bound.");

        PipelineSet set = GetOrCreatePipelineSet(fb.RenderPass);
        Pipeline pipeline = set.GetPipeline(_blendMode);
        _vk.CmdBindPipeline(_commandList.CommandBuffer, PipelineBindPoint.Graphics, pipeline);
    }

    private PipelineSet GetOrCreatePipelineSet(RenderPass renderPass)
    {
        var key = new PipelineCacheKey(renderPass.Handle);
        if (_pipelines.TryGetValue(key, out PipelineSet? cached))
            return cached;

        PipelineSet created = PipelineSet.Create(_device, renderPass, _pipelineLayout, _vertexShader, _fragmentShader);
        _pipelines.Add(key, created);
        return created;
    }

    private void BindBuffers()
    {
        if (_commandList == null)
            return;

        if (_vertexStreamPages.Count == 0)
            throw new InvalidOperationException("Vertex stream buffers are not initialized.");

        Buffer vb = _vertexStreamPages[_vertexStreamPageIndex].Buffer;
        ulong vbOffset = 0;

        _vk.CmdBindVertexBuffers(_commandList.CommandBuffer, firstBinding: 0, bindingCount: 1, &vb, &vbOffset);
        _vk.CmdBindIndexBuffer(_commandList.CommandBuffer, _indexBuffer, offset: 0, IndexType.Uint32);
    }

    private void ApplyPushConstants()
    {
        if (_commandList == null)
            return;

        var constants = new SpriteConstants
        {
            BackBufferSize_ViewScale = new Vector4(
                x: Math.Max(1, _viewportSize.Width),
                y: Math.Max(1, _viewportSize.Height),
                z: _viewScale.X,
                w: _viewScale.Y),
            ViewOffset_Flags = new Vector4(
                x: _viewOffset.X,
                y: _viewOffset.Y,
                z: 1f, // Vulkan clip-space Y inverted.
                w: 1f) // Texture UV origin top-left.
        };

        _vk.CmdPushConstants(
            _commandList.CommandBuffer,
            _pipelineLayout,
            ShaderStageFlags.ShaderStageVertexBit,
            offset: 0,
            size: (uint)Unsafe.SizeOf<SpriteConstants>(),
            pValues: &constants);
    }

    private void BindDescriptorSet(DescriptorSet set)
    {
        if (_commandList == null)
            return;

        _vk.CmdBindDescriptorSets(
            _commandList.CommandBuffer,
            PipelineBindPoint.Graphics,
            _pipelineLayout,
            firstSet: 0,
            descriptorSetCount: 1,
            &set,
            dynamicOffsetCount: 0,
            pDynamicOffsets: null);
    }

    private void Flush()
    {
        if (!_begun || _commandList == null || _spriteCount <= 0)
            return;

        int vertexCount = _spriteCount * 4;
        int indexCount = _spriteCount * 6;

        EnsureVertexStreamCapacity(vertexCount);

        VertexStreamPage page = _vertexStreamPages[_vertexStreamPageIndex];
        uint baseVertex = _vertexStreamVertexCursor;
        uint bytesToCopy = checked((uint)(vertexCount * VertexStride));
        nint dst = page.Mapped + (nint)checked(baseVertex * VertexStride);

        fixed (SpriteVertex* p = _vertices)
        {
            System.Buffer.MemoryCopy(p, (void*)dst, destinationSizeInBytes: bytesToCopy, sourceBytesToCopy: bytesToCopy);
        }

        _vk.CmdDrawIndexed(
            _commandList.CommandBuffer,
            indexCount: (uint)indexCount,
            instanceCount: 1,
            firstIndex: 0,
            vertexOffset: checked((int)baseVertex),
            firstInstance: 0);

        _statDrawCalls++;
        _vertexStreamVertexCursor = checked(baseVertex + (uint)vertexCount);
        _spriteCount = 0;
    }

    private void EnsureVertexStreamCapacity(int vertexCount)
    {
        if (_commandList == null)
            return;

        if (_vertexStreamPages.Count == 0)
            throw new InvalidOperationException("Vertex stream buffers are not initialized.");

        uint needed = checked((uint)vertexCount);

        while (true)
        {
            VertexStreamPage page = _vertexStreamPages[_vertexStreamPageIndex];
            if (needed > page.CapacityVertices)
                throw new InvalidOperationException($"Vertex stream page too small ({page.CapacityVertices} vertices) for draw ({needed} vertices).");

            if (checked(_vertexStreamVertexCursor + needed) <= page.CapacityVertices)
                return;

            _vertexStreamPageIndex++;
            _vertexStreamVertexCursor = 0;

            if (_vertexStreamPageIndex >= _vertexStreamPages.Count)
            {
                _vertexStreamPages.Add(CreateVertexStreamPage(_maxSprites));
            }

            BindBuffers();
        }
    }

    private void EnsureCapacity(int minSprites)
    {
        if (minSprites <= _maxSprites)
            return;

        int newMax = _maxSprites <= 0 ? 1 : _maxSprites;
        while (newMax < minSprites)
            newMax *= 2;

        _maxSprites = newMax;
        _vertices = new SpriteVertex[_maxSprites * 4];
        _indices = new uint[_maxSprites * 6];

        for (int i = 0; i < _maxSprites; i++)
        {
            uint baseVertex = (uint)(i * 4);
            int baseIndex = i * 6;
            _indices[baseIndex + 0] = baseVertex + 0;
            _indices[baseIndex + 1] = baseVertex + 1;
            _indices[baseIndex + 2] = baseVertex + 2;
            _indices[baseIndex + 3] = baseVertex + 0;
            _indices[baseIndex + 4] = baseVertex + 2;
            _indices[baseIndex + 5] = baseVertex + 3;
        }
    }

    private DrawingRectangle? ResolveScissorRect(DrawingRectangle? scissorRect)
    {
        DrawingRectangle? rect = scissorRect;

        if (_hasViewTransform && rect is { } r)
            rect = _viewTransform.ToBackBuffer(r);

        if (_baseScissorRect is { } baseRect)
            rect = rect is { } rr ? DrawingRectangle.Intersect(baseRect, rr) : baseRect;

        return rect;
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct SpriteVertex(Vector2 position, Vector2 texCoord, Vector4 color)
    {
        public readonly Vector2 Position = position;
        public readonly Vector2 TexCoord = texCoord;
        public readonly Vector4 Color = color;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SpriteConstants
    {
        public Vector4 BackBufferSize_ViewScale;
        public Vector4 ViewOffset_Flags;
    }

    private readonly struct ResourceSetKey : IEquatable<ResourceSetKey>
    {
        public readonly VulkanTexture2D Texture;
        public readonly SpriteSampler Sampler;

        public ResourceSetKey(VulkanTexture2D texture, SpriteSampler sampler)
        {
            Texture = texture;
            Sampler = sampler;
        }

        public bool Equals(ResourceSetKey other) => ReferenceEquals(Texture, other.Texture) && Sampler == other.Sampler;
        public override bool Equals(object? obj) => obj is ResourceSetKey other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(RuntimeHelpers.GetHashCode(Texture), (int)Sampler);
    }
}
