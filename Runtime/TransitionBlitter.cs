using UnityEngine;
using UnityEngine.Rendering;

namespace UnityCoder.SimpleScreenTransition
{
    public static class TransitionBlitter
    {
        public static Material CreateMaterial()
        {
            Shader shader = Resources.Load<Shader>("SimpleScreenTransition");
            return shader != null ? new Material(shader) { hideFlags = HideFlags.HideAndDontSave } : null;
        }

        public static void Configure(Material material, TransitionSettings settings,
            Texture target, float progress, float aspect)
        {
            material.SetFloat("_Effect", (int)settings.effect);
            material.SetFloat("_Progress", Mathf.Clamp01(progress));
            material.SetColor("_TransitionColor", settings.color);
            material.SetTexture("_TargetTex", target != null ? target : Texture2D.blackTexture);
            material.SetFloat("_HasTarget", target != null ? 1 : 0);
            material.SetFloat("_Angle", settings.angle * Mathf.Deg2Rad);
            material.SetVector("_Center", new Vector4(settings.center.x, settings.center.y, 0, 0));
            material.SetFloat("_Softness", settings.softness);
            material.SetFloat("_Detail", Mathf.Max(1, settings.detail));
            material.SetFloat("_Intensity", settings.intensity);
            material.SetFloat("_Seed", settings.seed);
            material.SetFloat("_Aspect", Mathf.Max(0.01f, aspect));
            material.SetTexture("_MaskTex", settings.mask != null ? settings.mask : Texture2D.whiteTexture);
            material.SetFloat("_HasMask", settings.mask != null ? 1 : 0);
            material.SetFloat("_MaskChannel", (int)settings.maskChannel);
            material.SetFloat("_InvertMask", settings.invertMask ? 1 : 0);
            material.SetFloat("_ReversePattern", settings.reversePattern ? 1 : 0);
            material.SetFloat("_MaskAspect", settings.preserveMaskAspect && settings.mask != null
                ? (float)settings.mask.width / Mathf.Max(settings.mask.height, 1) : aspect);
        }

        // Source and destination can be the same RenderTexture. A temporary prevents feedback.
        public static void Blit(Texture source, RenderTexture destination, Material material,
            TransitionSettings settings, Texture target, float progress)
        {
            if (source == null || destination == null || material == null) return;
            RenderTexture previous = RenderTexture.active;
            RenderTexture temporary = null;
            try
            {
                Texture actualSource = source;
                // A target that aliases destination also needs a read-only copy.
                if (source == destination || target == destination)
                {
                    var desc = destination.descriptor;
                    desc.depthBufferBits = 0;
                    desc.msaaSamples = 1;
                    temporary = RenderTexture.GetTemporary(desc);
                    Graphics.Blit(destination, temporary);
                    if (source == destination) actualSource = temporary;
                    if (target == destination) target = temporary;
                }
                Configure(material, settings, target, progress,
                    (float)destination.width / Mathf.Max(1, destination.height));
                Graphics.Blit(actualSource, destination, material, 1);
            }
            finally
            {
                RenderTexture.active = previous;
                if (temporary != null) RenderTexture.ReleaseTemporary(temporary);
            }
        }

        internal static void DestroyMaterial(Material material)
        {
            if (material == null) return;
            if (Application.isPlaying) Object.Destroy(material);
            else Object.DestroyImmediate(material);
        }
    }
}
