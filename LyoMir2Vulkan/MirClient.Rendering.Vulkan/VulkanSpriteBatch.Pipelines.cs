using Silk.NET.Core.Native;
using Silk.NET.Vulkan;

namespace MirClient.Rendering.Vulkan;

public sealed unsafe partial class VulkanSpriteBatch
{
    private readonly record struct PipelineCacheKey(ulong RenderPassHandle);

    private sealed class PipelineSet
    {
        private Pipeline _opaque;
        private Pipeline _alpha;
        private Pipeline _additive;
        private Pipeline _multiply;
        private Pipeline _sourceColorAdd;
        private Pipeline _beBlend;
        private Pipeline _shadow;
        private Pipeline _inverseMultiply;
        private Pipeline _sourceColor;
        private Pipeline _fxAnti;

        private PipelineSet(
            Pipeline opaque,
            Pipeline alpha,
            Pipeline additive,
            Pipeline multiply,
            Pipeline sourceColorAdd,
            Pipeline beBlend,
            Pipeline shadow,
            Pipeline inverseMultiply,
            Pipeline sourceColor,
            Pipeline fxAnti)
        {
            _opaque = opaque;
            _alpha = alpha;
            _additive = additive;
            _multiply = multiply;
            _sourceColorAdd = sourceColorAdd;
            _beBlend = beBlend;
            _shadow = shadow;
            _inverseMultiply = inverseMultiply;
            _sourceColor = sourceColor;
            _fxAnti = fxAnti;
        }

        public static PipelineSet Create(VulkanDevice device, RenderPass renderPass, PipelineLayout pipelineLayout, ShaderModule vs, ShaderModule fs)
        {
            Pipeline CreatePipelineForBlend(SpriteBlendMode blendMode) => CreatePipeline(device, renderPass, pipelineLayout, vs, fs, blendMode);

            return new PipelineSet(
                opaque: CreatePipelineForBlend(SpriteBlendMode.Opaque),
                alpha: CreatePipelineForBlend(SpriteBlendMode.AlphaBlend),
                additive: CreatePipelineForBlend(SpriteBlendMode.Additive),
                multiply: CreatePipelineForBlend(SpriteBlendMode.Multiply),
                sourceColorAdd: CreatePipelineForBlend(SpriteBlendMode.SourceColorAdd),
                beBlend: CreatePipelineForBlend(SpriteBlendMode.BeBlend),
                shadow: CreatePipelineForBlend(SpriteBlendMode.Shadow),
                inverseMultiply: CreatePipelineForBlend(SpriteBlendMode.InverseMultiply),
                sourceColor: CreatePipelineForBlend(SpriteBlendMode.SourceColor),
                fxAnti: CreatePipelineForBlend(SpriteBlendMode.FxAnti));
        }

        public Pipeline GetPipeline(SpriteBlendMode blendMode) => blendMode switch
        {
            SpriteBlendMode.Opaque => _opaque,
            SpriteBlendMode.AlphaBlend => _alpha,
            SpriteBlendMode.Additive => _additive,
            SpriteBlendMode.Multiply => _multiply,
            SpriteBlendMode.SourceColorAdd => _sourceColorAdd,
            SpriteBlendMode.BeBlend => _beBlend,
            SpriteBlendMode.Shadow => _shadow,
            SpriteBlendMode.InverseMultiply => _inverseMultiply,
            SpriteBlendMode.SourceColor => _sourceColor,
            SpriteBlendMode.FxAnti => _fxAnti,
            _ => _alpha
        };

        public void Dispose(VulkanDevice device)
        {
            Vk vk = device.Vk;

            if (_opaque.Handle != 0) vk.DestroyPipeline(device.Device, _opaque, null);
            if (_alpha.Handle != 0) vk.DestroyPipeline(device.Device, _alpha, null);
            if (_additive.Handle != 0) vk.DestroyPipeline(device.Device, _additive, null);
            if (_multiply.Handle != 0) vk.DestroyPipeline(device.Device, _multiply, null);
            if (_sourceColorAdd.Handle != 0) vk.DestroyPipeline(device.Device, _sourceColorAdd, null);
            if (_beBlend.Handle != 0) vk.DestroyPipeline(device.Device, _beBlend, null);
            if (_shadow.Handle != 0) vk.DestroyPipeline(device.Device, _shadow, null);
            if (_inverseMultiply.Handle != 0) vk.DestroyPipeline(device.Device, _inverseMultiply, null);
            if (_sourceColor.Handle != 0) vk.DestroyPipeline(device.Device, _sourceColor, null);
            if (_fxAnti.Handle != 0) vk.DestroyPipeline(device.Device, _fxAnti, null);

            _opaque = default;
            _alpha = default;
            _additive = default;
            _multiply = default;
            _sourceColorAdd = default;
            _beBlend = default;
            _shadow = default;
            _inverseMultiply = default;
            _sourceColor = default;
            _fxAnti = default;
        }

        private static Pipeline CreatePipeline(
            VulkanDevice device,
            RenderPass renderPass,
            PipelineLayout pipelineLayout,
            ShaderModule vs,
            ShaderModule fs,
            SpriteBlendMode blendMode)
        {
            Vk vk = device.Vk;

            byte* stageName = (byte*)SilkMarshal.StringToPtr("main");
            try
            {
                PipelineShaderStageCreateInfo* stages = stackalloc PipelineShaderStageCreateInfo[2];
                stages[0] = new PipelineShaderStageCreateInfo
                {
                    SType = StructureType.PipelineShaderStageCreateInfo,
                    Stage = ShaderStageFlags.ShaderStageVertexBit,
                    Module = vs,
                    PName = stageName
                };
                stages[1] = new PipelineShaderStageCreateInfo
                {
                    SType = StructureType.PipelineShaderStageCreateInfo,
                    Stage = ShaderStageFlags.ShaderStageFragmentBit,
                    Module = fs,
                    PName = stageName
                };

                var binding = new VertexInputBindingDescription
                {
                    Binding = 0,
                    Stride = VertexStride,
                    InputRate = VertexInputRate.Vertex
                };

                VertexInputAttributeDescription* attrs = stackalloc VertexInputAttributeDescription[3];
                attrs[0] = new VertexInputAttributeDescription
                {
                    Location = 0,
                    Binding = 0,
                    Format = Format.R32G32Sfloat,
                    Offset = 0
                };
                attrs[1] = new VertexInputAttributeDescription
                {
                    Location = 1,
                    Binding = 0,
                    Format = Format.R32G32Sfloat,
                    Offset = 8
                };
                attrs[2] = new VertexInputAttributeDescription
                {
                    Location = 2,
                    Binding = 0,
                    Format = Format.R32G32B32A32Sfloat,
                    Offset = 16
                };

                var vertexInput = new PipelineVertexInputStateCreateInfo
                {
                    SType = StructureType.PipelineVertexInputStateCreateInfo,
                    VertexBindingDescriptionCount = 1,
                    PVertexBindingDescriptions = &binding,
                    VertexAttributeDescriptionCount = 3,
                    PVertexAttributeDescriptions = attrs
                };

                var inputAssembly = new PipelineInputAssemblyStateCreateInfo
                {
                    SType = StructureType.PipelineInputAssemblyStateCreateInfo,
                    Topology = PrimitiveTopology.TriangleList,
                    PrimitiveRestartEnable = false
                };

                var viewportState = new PipelineViewportStateCreateInfo
                {
                    SType = StructureType.PipelineViewportStateCreateInfo,
                    ViewportCount = 1,
                    ScissorCount = 1
                };

                var raster = new PipelineRasterizationStateCreateInfo
                {
                    SType = StructureType.PipelineRasterizationStateCreateInfo,
                    DepthClampEnable = false,
                    RasterizerDiscardEnable = false,
                    PolygonMode = PolygonMode.Fill,
                    CullMode = CullModeFlags.CullModeNone,
                    FrontFace = FrontFace.Clockwise,
                    DepthBiasEnable = false,
                    LineWidth = 1f
                };

                var multisample = new PipelineMultisampleStateCreateInfo
                {
                    SType = StructureType.PipelineMultisampleStateCreateInfo,
                    RasterizationSamples = SampleCountFlags.Count1Bit,
                    SampleShadingEnable = false
                };

                var depthStencil = new PipelineDepthStencilStateCreateInfo
                {
                    SType = StructureType.PipelineDepthStencilStateCreateInfo,
                    DepthTestEnable = false,
                    DepthWriteEnable = false,
                    DepthCompareOp = CompareOp.Always,
                    StencilTestEnable = false
                };

                PipelineColorBlendAttachmentState blendAttachment = CreateBlendAttachment(blendMode);
                var blend = new PipelineColorBlendStateCreateInfo
                {
                    SType = StructureType.PipelineColorBlendStateCreateInfo,
                    LogicOpEnable = false,
                    AttachmentCount = 1,
                    PAttachments = &blendAttachment
                };

                DynamicState* dynamicStates = stackalloc DynamicState[2] { DynamicState.Viewport, DynamicState.Scissor };
                var dynamic = new PipelineDynamicStateCreateInfo
                {
                    SType = StructureType.PipelineDynamicStateCreateInfo,
                    DynamicStateCount = 2,
                    PDynamicStates = dynamicStates
                };

                var createInfo = new GraphicsPipelineCreateInfo
                {
                    SType = StructureType.GraphicsPipelineCreateInfo,
                    StageCount = 2,
                    PStages = stages,
                    PVertexInputState = &vertexInput,
                    PInputAssemblyState = &inputAssembly,
                    PViewportState = &viewportState,
                    PRasterizationState = &raster,
                    PMultisampleState = &multisample,
                    PDepthStencilState = &depthStencil,
                    PColorBlendState = &blend,
                    PDynamicState = &dynamic,
                    Layout = pipelineLayout,
                    RenderPass = renderPass,
                    Subpass = 0
                };

                Pipeline pipeline = default;
                VulkanDevice.Check(vk.CreateGraphicsPipelines(device.Device, pipelineCache: default, createInfoCount: 1, &createInfo, null, &pipeline), "vkCreateGraphicsPipelines");
                return pipeline;
            }
            finally
            {
                SilkMarshal.Free((nint)stageName);
            }
        }

        private static PipelineColorBlendAttachmentState CreateBlendAttachment(SpriteBlendMode mode)
        {
            if (mode == SpriteBlendMode.Opaque)
            {
                return new PipelineColorBlendAttachmentState
                {
                    BlendEnable = false,
                    ColorWriteMask =
                        ColorComponentFlags.ColorComponentRBit |
                        ColorComponentFlags.ColorComponentGBit |
                        ColorComponentFlags.ColorComponentBBit |
                        ColorComponentFlags.ColorComponentABit
                };
            }

            (BlendFactor srcColor, BlendFactor dstColor, BlendFactor srcAlpha, BlendFactor dstAlpha) = mode switch
            {
                // Matches legacy D3D blend semantics used by the original client.
                SpriteBlendMode.AlphaBlend => (BlendFactor.SrcAlpha, BlendFactor.OneMinusSrcAlpha, BlendFactor.One, BlendFactor.One),
                SpriteBlendMode.Additive => (BlendFactor.SrcAlpha, BlendFactor.One, BlendFactor.One, BlendFactor.One),
                SpriteBlendMode.Multiply => (BlendFactor.Zero, BlendFactor.SrcColor, BlendFactor.Zero, BlendFactor.SrcAlpha),
                SpriteBlendMode.SourceColorAdd => (BlendFactor.SrcColor, BlendFactor.One, BlendFactor.SrcAlpha, BlendFactor.One),
                SpriteBlendMode.BeBlend => (BlendFactor.SrcAlpha, BlendFactor.OneMinusSrcColor, BlendFactor.SrcAlpha, BlendFactor.OneMinusSrcAlpha),
                SpriteBlendMode.Shadow => (BlendFactor.Zero, BlendFactor.OneMinusSrcAlpha, BlendFactor.Zero, BlendFactor.OneMinusSrcAlpha),
                SpriteBlendMode.InverseMultiply => (BlendFactor.Zero, BlendFactor.OneMinusSrcColor, BlendFactor.Zero, BlendFactor.SrcAlpha),
                SpriteBlendMode.SourceColor => (BlendFactor.SrcColor, BlendFactor.OneMinusSrcColor, BlendFactor.SrcAlpha, BlendFactor.OneMinusSrcAlpha),
                SpriteBlendMode.FxAnti => (BlendFactor.OneMinusDstColor, BlendFactor.One, BlendFactor.One, BlendFactor.One),
                _ => (BlendFactor.SrcAlpha, BlendFactor.OneMinusSrcAlpha, BlendFactor.One, BlendFactor.One)
            };

            return new PipelineColorBlendAttachmentState
            {
                BlendEnable = true,
                SrcColorBlendFactor = srcColor,
                DstColorBlendFactor = dstColor,
                ColorBlendOp = BlendOp.Add,
                SrcAlphaBlendFactor = srcAlpha,
                DstAlphaBlendFactor = dstAlpha,
                AlphaBlendOp = BlendOp.Add,
                ColorWriteMask =
                    ColorComponentFlags.ColorComponentRBit |
                    ColorComponentFlags.ColorComponentGBit |
                    ColorComponentFlags.ColorComponentBBit |
                    ColorComponentFlags.ColorComponentABit
            };
        }
    }
}
