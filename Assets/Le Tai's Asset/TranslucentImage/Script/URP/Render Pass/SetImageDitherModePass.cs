using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
#if UNITY_2023_3_OR_NEWER
using UnityEngine.Rendering.RenderGraphModule;
#endif
using UnityEngine.Rendering.Universal;

namespace LeTai.Asset.TranslucentImage.UniversalRP
{
class SetImageDitherModePass : ScriptableRenderPass
{
    const string PROFILER_TAG = "Set Translucent Image Dither Mode";

#if UNITY_2023_3_OR_NEWER
    class PassData
    {
        public DitherMode mode;
    }
#endif

    readonly bool useCameraFormat;

    public SetImageDitherModePass(bool useCameraFormat)
    {
        this.useCameraFormat = useCameraFormat;
        renderPassEvent = useCameraFormat
            ? RenderPassEvent.BeforeRenderingTransparents
            : RenderPassEvent.AfterRenderingTransparents;
    }

    DitherMode GetMode(GraphicsFormat cameraFormat)
    {
        return useCameraFormat ? DitherModeUtils.FromFormat(cameraFormat) : DitherMode.Srgb8;
    }

#if UNITY_2023_3_OR_NEWER
    public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
    {
        var cameraData = frameData.Get<UniversalCameraData>();

        using var builder = renderGraph.AddRasterRenderPass<PassData>(PROFILER_TAG, out var data);
        data.mode = GetMode(cameraData.cameraTargetDescriptor.graphicsFormat);
        builder.AllowGlobalStateModification(true);
        builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
        {
            context.cmd.SetGlobalInteger(ShaderID.IMAGE_DITHER_MODE, (int)data.mode);
        });
    }
#endif

#if !UNITY_6000_4_OR_NEWER
    public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
    {
        var cmd = CommandBufferPool.Get(PROFILER_TAG);
        cmd.SetGlobalInteger(ShaderID.IMAGE_DITHER_MODE,
                             (int)GetMode(renderingData.cameraData.cameraTargetDescriptor.graphicsFormat));
        context.ExecuteCommandBuffer(cmd);
        CommandBufferPool.Release(cmd);
    }
#endif
}
}
