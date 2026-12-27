using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace UnityCoder.SimpleScreenTransition
{
    public sealed class ScreenTransitionRendererFeature : ScriptableRendererFeature
    {
        [SerializeField] private RenderPassEvent injectionPoint = RenderPassEvent.AfterRenderingPostProcessing;
        private TransitionPass pass;

        public override void Create()
        {
            pass = new TransitionPass { renderPassEvent = injectionPoint };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (renderingData.cameraData.cameraType != CameraType.Game) return;
            var controller = ScreenTransition.FindForCamera(renderingData.cameraData.camera);
            if (controller == null || (controller.Progress <= 0 && !controller.CaptureRequested)) return;
            if (controller.Material == null) return;
            pass.renderPassEvent = injectionPoint;
            renderer.EnqueuePass(pass);
        }

        private sealed class TransitionPass : ScriptableRenderPass
        {
            public TransitionPass()
            {
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                var cameraData = frameData.Get<UniversalCameraData>();
                var controller = ScreenTransition.FindForCamera(cameraData.camera);
                if (controller == null || resources.isActiveTargetBackBuffer) return;

                var source = resources.activeColorTexture;
                if (!source.IsValid()) return;

                if (controller.CaptureRequested)
                {
                    var captureDesc = cameraData.cameraTargetDescriptor;
                    controller.AllocateCapture(captureDesc);
                    var capture = graph.ImportTexture(controller.Snapshot);
                    graph.AddBlitPass(source, capture, Vector2.one, Vector2.zero, passName: "Screen Transition Capture");
                    controller.MarkCaptureRecorded();
                    // Do not sample the just-written snapshot in this graph. Next frame is safe.
                    return;
                }

                if (controller.Progress <= 0) return;
                var desc = graph.GetTextureDesc(source);
                desc.name = "Screen Transition Output";
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                desc.depthBufferBits = DepthBits.None;
                var destination = graph.CreateTexture(desc);
                var material = controller.Material;
                TransitionBlitter.Configure(material, controller.Settings, controller.ResolveTargetTexture(),
                    controller.Progress, (float)cameraData.cameraTargetDescriptor.width /
                    Mathf.Max(1, cameraData.cameraTargetDescriptor.height));
                var parameters = new RenderGraphUtils.BlitMaterialParameters(source, destination, material, 0);
                graph.AddBlitPass(parameters, "Simple Screen Transition");
                resources.cameraColor = destination;
            }
        }
    }
}
