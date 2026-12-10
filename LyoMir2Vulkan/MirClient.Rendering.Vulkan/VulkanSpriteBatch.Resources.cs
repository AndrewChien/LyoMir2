using Silk.NET.Shaderc;
using Silk.NET.Vulkan;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Buffer = Silk.NET.Vulkan.Buffer;
using ImageLayout = Silk.NET.Vulkan.ImageLayout;

namespace MirClient.Rendering.Vulkan;

public sealed unsafe partial class VulkanSpriteBatch
{
    private void CreateDeviceResources()
    {
        CreateShaders();
        CreateBuffers();
        CreateLayoutsAndSamplers();
    }

    private void CreateShaders()
    {
        const string vertexGlsl = """
#version 450

layout(push_constant) uniform SpriteConstants
{
    vec4 BackBufferSize_ViewScale;
    vec4 ViewOffset_Flags;
} PC;

layout(location = 0) in vec2 inPos;
layout(location = 1) in vec2 inTex;
layout(location = 2) in vec4 inColor;

layout(location = 0) out vec2 fsTex;
layout(location = 1) out vec4 fsColor;

void main()
{
    vec2 backBufferSize = PC.BackBufferSize_ViewScale.xy;
    vec2 viewScale = PC.BackBufferSize_ViewScale.zw;
    vec2 viewOffset = PC.ViewOffset_Flags.xy;
    float clipSpaceYInverted = PC.ViewOffset_Flags.z;
    float uvOriginTopLeft = PC.ViewOffset_Flags.w;

    vec2 screen = inPos * viewScale + viewOffset;
    vec2 ndc;
    ndc.x = (screen.x / backBufferSize.x) * 2.0 - 1.0;
    ndc.y = 1.0 - (screen.y / backBufferSize.y) * 2.0;
    if (clipSpaceYInverted > 0.5)
        ndc.y = -ndc.y;

    vec2 uv = inTex;
    if (uvOriginTopLeft < 0.5)
        uv.y = 1.0 - uv.y;

    gl_Position = vec4(ndc, 0.0, 1.0);
    fsTex = uv;
    fsColor = inColor;
}
""";

        const string fragmentGlsl = """
#version 450

layout(set = 0, binding = 0) uniform texture2D SpriteTex;
layout(set = 0, binding = 1) uniform sampler SpriteSampler;

layout(location = 0) in vec2 fsTex;
layout(location = 1) in vec4 fsColor;

layout(location = 0) out vec4 outColor;

void main()
{
    vec4 tex = texture(sampler2D(SpriteTex, SpriteSampler), fsTex);

    if (fsColor.r < 0.0)
    {
        float gray = dot(tex.rgb, vec3(0.299, 0.587, 0.114));
        tex.rgb = vec3(gray, gray, gray);
        outColor = tex * vec4(-fsColor.rgb, fsColor.a);
        return;
    }

    outColor = tex * fsColor;
}
""";

        byte[] vsSpv = CompileGlslToSpirv(vertexGlsl, ShaderKind.VertexShader, "VulkanSpriteBatch.vert");
        byte[] fsSpv = CompileGlslToSpirv(fragmentGlsl, ShaderKind.FragmentShader, "VulkanSpriteBatch.frag");

        _vertexShader = CreateShaderModule(vsSpv);
        _fragmentShader = CreateShaderModule(fsSpv);
    }

    private ShaderModule CreateShaderModule(byte[] spirv)
    {
        fixed (byte* pBytes = spirv)
        {
            var createInfo = new ShaderModuleCreateInfo
            {
                SType = StructureType.ShaderModuleCreateInfo,
                CodeSize = (nuint)spirv.Length,
                PCode = (uint*)pBytes
            };

            ShaderModule module;
            VulkanDevice.Check(_vk.CreateShaderModule(_device.Device, in createInfo, null, out module), "vkCreateShaderModule");
            return module;
        }
    }

    private static byte[] CompileGlslToSpirv(string source, ShaderKind kind, string fileName)
    {
        Silk.NET.Shaderc.Shaderc shaderc = Silk.NET.Shaderc.Shaderc.GetApi();

        Compiler* compiler = shaderc.CompilerInitialize();
        if (compiler == null)
            throw new InvalidOperationException("shaderc_compiler_initialize failed.");

        CompileOptions* options = shaderc.CompileOptionsInitialize();
        if (options == null)
        {
            shaderc.CompilerRelease(compiler);
            throw new InvalidOperationException("shaderc_compile_options_initialize failed.");
        }

        try
        {
            shaderc.CompileOptionsSetSourceLanguage(options, SourceLanguage.Glsl);
            shaderc.CompileOptionsSetTargetEnv(options, TargetEnv.Vulkan, (uint)EnvVersion.Vulkan10);
            shaderc.CompileOptionsSetOptimizationLevel(options, OptimizationLevel.Performance);

            CompilationResult* result = shaderc.CompileIntoSpv(compiler, source, (nuint)source.Length, kind, fileName, "main", options);
            if (result == null)
                throw new InvalidOperationException("shaderc_compile_into_spv failed.");

            try
            {
                CompilationStatus status = shaderc.ResultGetCompilationStatus(result);
                if (status != CompilationStatus.Success)
                {
                    string msg = shaderc.ResultGetErrorMessageS(result);
                    throw new InvalidOperationException($"shaderc failed ({status}): {msg}");
                }

                nuint length = shaderc.ResultGetLength(result);
                if (length == 0)
                    throw new InvalidOperationException("shaderc returned empty SPIR-V.");

                byte* bytes = shaderc.ResultGetBytes(result);
                if (bytes == null)
                    throw new InvalidOperationException("shaderc returned null bytecode pointer.");

                byte[] managed = new byte[(int)length];
                Marshal.Copy((nint)bytes, managed, 0, managed.Length);
                return managed;
            }
            finally
            {
                shaderc.ResultRelease(result);
            }
        }
        finally
        {
            shaderc.CompileOptionsRelease(options);
            shaderc.CompilerRelease(compiler);
        }
    }

    private void CreateBuffers()
    {
        ulong ibSize = checked((ulong)_maxSprites * 6UL * sizeof(uint));

        _vertexStreamPages.Add(CreateVertexStreamPage(_maxSprites));

        (_indexBuffer, _indexMemory, _indexMapped) = _device.CreateBuffer(
            size: ibSize,
            usage: BufferUsageFlags.BufferUsageIndexBufferBit,
            properties: MemoryPropertyFlags.MemoryPropertyHostVisibleBit | MemoryPropertyFlags.MemoryPropertyHostCoherentBit,
            map: true);

        FillIndexBuffer();
    }

    private VertexStreamPage CreateVertexStreamPage(int maxSprites)
    {
        uint spriteCapacity = checked((uint)maxSprites * VertexStreamPageMultiplier);
        uint vertexCapacity = checked(spriteCapacity * 4u);
        ulong vbSize = checked((ulong)vertexCapacity * VertexStride);

        (Buffer buffer, DeviceMemory memory, nint mapped) = _device.CreateBuffer(
            size: vbSize,
            usage: BufferUsageFlags.BufferUsageVertexBufferBit,
            properties: MemoryPropertyFlags.MemoryPropertyHostVisibleBit | MemoryPropertyFlags.MemoryPropertyHostCoherentBit,
            map: true);

        return new VertexStreamPage
        {
            Buffer = buffer,
            Memory = memory,
            Mapped = mapped,
            CapacityVertices = vertexCapacity
        };
    }

    private void FillIndexBuffer()
    {
        if (_indexMapped == 0)
            return;

        fixed (uint* p = _indices)
        {
            ulong bytes = checked((ulong)_indices.Length * sizeof(uint));
            System.Buffer.MemoryCopy(p, (void*)_indexMapped, destinationSizeInBytes: bytes, sourceBytesToCopy: bytes);
        }
    }

    private void CreateLayoutsAndSamplers()
    {
        DescriptorSetLayoutBinding* bindings = stackalloc DescriptorSetLayoutBinding[2];

        bindings[0] = new DescriptorSetLayoutBinding
        {
            Binding = 0,
            DescriptorType = DescriptorType.SampledImage,
            DescriptorCount = 1,
            StageFlags = ShaderStageFlags.ShaderStageFragmentBit
        };

        bindings[1] = new DescriptorSetLayoutBinding
        {
            Binding = 1,
            DescriptorType = DescriptorType.Sampler,
            DescriptorCount = 1,
            StageFlags = ShaderStageFlags.ShaderStageFragmentBit
        };

        var dslInfo = new DescriptorSetLayoutCreateInfo
        {
            SType = StructureType.DescriptorSetLayoutCreateInfo,
            BindingCount = 2,
            PBindings = bindings
        };

        VulkanDevice.Check(_vk.CreateDescriptorSetLayout(_device.Device, in dslInfo, null, out _descriptorSetLayout), "vkCreateDescriptorSetLayout");

        var pushRange = new PushConstantRange
        {
            StageFlags = ShaderStageFlags.ShaderStageVertexBit,
            Offset = 0,
            Size = (uint)Unsafe.SizeOf<SpriteConstants>()
        };

        fixed (DescriptorSetLayout* pDsl = &_descriptorSetLayout)
        {
            var plInfo = new PipelineLayoutCreateInfo
            {
                SType = StructureType.PipelineLayoutCreateInfo,
                SetLayoutCount = 1,
                PSetLayouts = pDsl,
                PushConstantRangeCount = 1,
                PPushConstantRanges = &pushRange
            };

            VulkanDevice.Check(_vk.CreatePipelineLayout(_device.Device, in plInfo, null, out _pipelineLayout), "vkCreatePipelineLayout");
        }

        _samplerPoint = CreateSampler(Filter.Nearest, SamplerMipmapMode.Nearest);
        _samplerLinear = CreateSampler(Filter.Linear, SamplerMipmapMode.Linear);
    }

    private Sampler CreateSampler(Filter filter, SamplerMipmapMode mipmapMode)
    {
        var info = new SamplerCreateInfo
        {
            SType = StructureType.SamplerCreateInfo,
            MagFilter = filter,
            MinFilter = filter,
            MipmapMode = mipmapMode,
            AddressModeU = SamplerAddressMode.ClampToEdge,
            AddressModeV = SamplerAddressMode.ClampToEdge,
            AddressModeW = SamplerAddressMode.ClampToEdge,
            MipLodBias = 0,
            AnisotropyEnable = false,
            MaxAnisotropy = 1,
            CompareEnable = false,
            CompareOp = CompareOp.Never,
            MinLod = 0,
            MaxLod = 0,
            BorderColor = BorderColor.IntTransparentBlack,
            UnnormalizedCoordinates = false
        };

        Sampler sampler;
        VulkanDevice.Check(_vk.CreateSampler(_device.Device, in info, null, out sampler), "vkCreateSampler");
        return sampler;
    }

    private DescriptorSet GetOrCreateDescriptorSet(VulkanTexture2D texture, SpriteSampler sampler)
    {
        if (_commandList == null)
            throw new InvalidOperationException("SpriteBatch is not initialized.");

        var key = new ResourceSetKey(texture, sampler);
        if (_descriptorSets.TryGetValue(key, out DescriptorSet cached))
            return cached;

        DescriptorSet set = _commandList.AllocateDescriptorSet(_descriptorSetLayout);

        Sampler samp = sampler == SpriteSampler.Linear ? _samplerLinear : _samplerPoint;

        var imageInfo = new DescriptorImageInfo
        {
            ImageLayout = ImageLayout.ShaderReadOnlyOptimal,
            ImageView = texture.ShaderResourceView
        };

        var samplerInfo = new DescriptorImageInfo
        {
            Sampler = samp
        };

        WriteDescriptorSet* writes = stackalloc WriteDescriptorSet[2];

        writes[0] = new WriteDescriptorSet
        {
            SType = StructureType.WriteDescriptorSet,
            DstSet = set,
            DstBinding = 0,
            DescriptorCount = 1,
            DescriptorType = DescriptorType.SampledImage,
            PImageInfo = &imageInfo
        };

        writes[1] = new WriteDescriptorSet
        {
            SType = StructureType.WriteDescriptorSet,
            DstSet = set,
            DstBinding = 1,
            DescriptorCount = 1,
            DescriptorType = DescriptorType.Sampler,
            PImageInfo = &samplerInfo
        };

        _vk.UpdateDescriptorSets(_device.Device, descriptorWriteCount: 2, writes, descriptorCopyCount: 0, null);

        _descriptorSets.Add(key, set);
        return set;
    }
}
