using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// GDD 2.7: draws player 2's view and the line between the views into the picture of the main camera, under the UI.
public class SplitScreenFeature : ScriptableRendererFeature
{
    [SerializeField]
    private Shader _shader;

    private Material _material;
    private SplitPass _pass;

    public override void Create()
    {
        // Create can run again without Dispose when the feature is changed in the Inspector.
        CoreUtils.Destroy(_material);
        _material = null;

        if (_shader != null)
        {
            _material = CoreUtils.CreateEngineMaterial(_shader);
        }

        // The second view is already finished, so it must not go through post-processing again.
        _pass = new SplitPass(_material);
        _pass.renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (_material == null) return;
        if (!SplitScreenCamera.IsSplitOn(renderingData.cameraData.camera)) return;

        renderer.EnqueuePass(_pass);
    }

    protected override void Dispose(bool disposing)
    {
        CoreUtils.Destroy(_material);
        _material = null;
    }

    private class SplitPass : ScriptableRenderPass
    {
        private readonly Material _material;

        private class PassData
        {
            public Material material;
        }

        public SplitPass(Material material)
        {
            _material = material;

            // Without a texture in between, the pass would draw straight to the screen, which can be upside down.
            requiresIntermediateTexture = true;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resources = frameData.Get<UniversalResourceData>();

            using (var builder = renderGraph.AddRasterRenderPass<PassData>("Split screen", out PassData passData))
            {
                passData.material = _material;

                builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);

                builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
                {
                    context.cmd.DrawProcedural(Matrix4x4.identity, data.material, 0, MeshTopology.Triangles, 3);
                });
            }
        }
    }
}
