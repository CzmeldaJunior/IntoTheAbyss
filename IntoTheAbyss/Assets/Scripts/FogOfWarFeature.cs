using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// GDD 7.1: draws the fog of war over the finished picture of the game camera, under the UI.
public class FogOfWarFeature : ScriptableRendererFeature
{
    [SerializeField]
    private Shader _shader;

    private Material _material;
    private FogPass _pass;

    public override void Create()
    {
        // Create can run again without Dispose when the feature is changed in the Inspector.
        CoreUtils.Destroy(_material);
        _material = null;

        if (_shader != null)
        {
            _material = CoreUtils.CreateEngineMaterial(_shader);
        }

        _pass = new FogPass(_material);
        _pass.renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        _pass.ConfigureInput(ScriptableRenderPassInput.Depth);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (_material == null) return;
        if (renderingData.cameraData.cameraType != CameraType.Game) return;
        if (!FogOfWarManager.IsFogActive) return;

        renderer.EnqueuePass(_pass);
    }

    protected override void Dispose(bool disposing)
    {
        CoreUtils.Destroy(_material);
        _material = null;
    }

    private class FogPass : ScriptableRenderPass
    {
        private readonly Material _material;

        private class PassData
        {
            public Material material;
        }

        public FogPass(Material material)
        {
            _material = material;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resources = frameData.Get<UniversalResourceData>();

            using (var builder = renderGraph.AddRasterRenderPass<PassData>("Fog of war", out PassData passData))
            {
                passData.material = _material;

                builder.UseTexture(resources.cameraDepthTexture);
                builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);

                builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
                {
                    context.cmd.DrawProcedural(Matrix4x4.identity, data.material, 0, MeshTopology.Triangles, 3);
                });
            }
        }
    }
}
