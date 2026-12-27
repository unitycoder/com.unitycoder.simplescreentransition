using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UnityCoder.SimpleScreenTransition
{
    [ExecuteAlways, DisallowMultipleComponent]
    [AddComponentMenu("UnityCoder/Simple Screen Transition")]
    public sealed class ScreenTransition : MonoBehaviour
    {
        public TransitionOutput output = TransitionOutput.Camera;
        [Tooltip("Defaults to a camera on this object, then Camera.main.")]
        public Camera sourceCamera;
        public TransitionTarget target = TransitionTarget.Color;
        public Texture targetTexture;
        [Tooltip("Uses this camera's existing Target Texture. It does not change camera settings.")]
        public Camera targetCamera;
        [Tooltip("Optional source texture in RenderTexture mode; otherwise uses the source camera's Target Texture.")]
        public Texture sourceTexture;
        public RenderTexture outputTexture;
        public TransitionProfile profile;
        public TransitionSettings settings = new TransitionSettings();
        public bool unscaledTime = true;
        public bool playOnStart;
        [SerializeField, Range(0, 1)] private float progress;
        public UnityEvent onCovered = new UnityEvent();
        public UnityEvent onRevealed = new UnityEvent();

        internal static readonly List<ScreenTransition> Instances = new List<ScreenTransition>();
        private Material material;
        private RTHandle snapshot;
        private bool captureRequested, captureReady, playing;
        private float start, end, elapsed, seconds;
        private Action completion;

        public TransitionSettings Settings => profile != null ? profile.settings : settings;
        public float Progress => progress;
        public bool IsPlaying => playing;
        public bool HasCapture => captureReady && snapshot != null;
        public Camera SourceCamera => sourceCamera != null ? sourceCamera :
            (GetComponent<Camera>() != null ? GetComponent<Camera>() : Camera.main);
        internal Material Material => material != null ? material : material = TransitionBlitter.CreateMaterial();
        internal bool CaptureRequested => captureRequested;
        internal RTHandle Snapshot => snapshot;

        private void OnEnable()
        {
            if (!Instances.Contains(this)) Instances.Add(this);
            RenderPipelineManager.endCameraRendering += OnEndCamera;
        }
        private void Start() { if (Application.IsPlaying(gameObject) && playOnStart) Cover(); }
        private void OnDisable()
        {
            Instances.Remove(this);
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            Stop();
            ReleaseCapture();
            TransitionBlitter.DestroyMaterial(material);
            material = null;
        }

        private void Update()
        {
            if (!Application.IsPlaying(gameObject) || !playing) return;
            elapsed += unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / seconds);
            progress = Mathf.LerpUnclamped(start, end, Settings.Evaluate(t));
            if (t >= 1)
            {
                progress = end;
                playing = false;
                Action callback = completion;
                completion = null;
                if (end == 1) onCovered.Invoke();
                if (end == 0) onRevealed.Invoke();
                callback?.Invoke();
            }
        }

        private void OnEndCamera(ScriptableRenderContext context, Camera camera)
        {
            if (output != TransitionOutput.RenderTexture || camera != SourceCamera) return;
            RenderToTexture();
        }

        private void OnValidate() { progress = Mathf.Clamp01(progress); }

        // Registers at component activation, avoiding one-frame latency for camera-produced textures.
        private void OnDestroy() { RenderPipelineManager.endCameraRendering -= OnEndCamera; }

        public void SetProgress(float value) { Stop(); progress = Mathf.Clamp01(value); }
        public void Stop() { playing = false; completion = null; }
        public void Cover(float duration = -1, Action finished = null) => PlayTo(1, duration, finished);
        public void Reveal(float duration = -1, Action finished = null) => PlayTo(0, duration, finished);
        public void PlayTo(float value, float duration = -1, Action finished = null)
        {
            start = progress;
            end = Mathf.Clamp01(value);
            seconds = Mathf.Max(0.001f, duration < 0 ? Settings.duration : duration);
            elapsed = 0;
            completion = finished;
            playing = true;
        }

        public void CoverAndReveal(Action midpoint, float duration = -1)
        {
            Cover(duration, () => { midpoint?.Invoke(); if (this != null && isActiveAndEnabled) Reveal(duration); });
        }

        // Camera mode: renderer feature captures unmodified camera color on the next render.
        // RenderTexture/manual modes: capture immediately from the assigned input.
        public void CaptureCurrentFrame()
        {
            if (output == TransitionOutput.Camera)
            {
                captureRequested = true;
                captureReady = false;
            }
            else CaptureTexture(ResolveSourceTexture());
        }

        public bool CaptureTexture(Texture texture)
        {
            if (texture == null) return false;
            var desc = new RenderTextureDescriptor(texture.width, texture.height,
                RenderTextureFormat.ARGBHalf, 0) { msaaSamples = 1 };
            if (texture is RenderTexture rt)
            {
                desc = rt.descriptor;
                desc.depthBufferBits = 0;
                desc.msaaSamples = 1;
            }
            AllocateCapture(desc);
            Graphics.Blit(texture, snapshot.rt);
            MarkCaptureRecorded();
            return true;
        }

        internal void AllocateCapture(RenderTextureDescriptor desc)
        {
            desc.depthBufferBits = 0;
            desc.msaaSamples = 1;
            desc.bindMS = false;
            desc.useMipMap = false;
            desc.autoGenerateMips = false;
            desc.enableRandomWrite = false;
            RenderingUtils.ReAllocateHandleIfNeeded(ref snapshot, desc,
                FilterMode.Bilinear, TextureWrapMode.Clamp, name: "ScreenTransition Snapshot");
        }

        internal void MarkCaptureRecorded() { captureRequested = false; captureReady = true; }
        public void ReleaseCapture()
        {
            snapshot?.Release();
            snapshot = null;
            captureRequested = captureReady = false;
        }

        // Call after HasCapture is true, then change scene or camera content while covered.
        public bool RevealFromCapture(float duration = -1, Action finished = null)
        {
            if (!HasCapture) return false;
            target = TransitionTarget.CapturedFrame;
            SetProgress(1);
            Reveal(duration, finished);
            return true;
        }

        public Texture ResolveSourceTexture()
        {
            if (sourceTexture != null) return sourceTexture;
            return SourceCamera != null ? SourceCamera.targetTexture : null;
        }

        public Texture ResolveTargetTexture()
        {
            switch (target)
            {
                case TransitionTarget.Texture: return targetTexture;
                case TransitionTarget.CameraTexture: return targetCamera != null ? targetCamera.targetTexture : null;
                case TransitionTarget.CapturedFrame: return HasCapture ? snapshot.rt : null;
                default: return null;
            }
        }

        public void RenderToTexture() => Blit(ResolveSourceTexture(), outputTexture);
        public void Blit(Texture source, RenderTexture destination)
        {
            TransitionBlitter.Blit(source, destination, Material, Settings, ResolveTargetTexture(), progress);
        }

        internal static ScreenTransition FindForCamera(Camera camera)
        {
            // Last enabled matching component wins.
            for (int i = Instances.Count - 1; i >= 0; i--)
            {
                var item = Instances[i];
                if (item != null && item.isActiveAndEnabled && item.output == TransitionOutput.Camera &&
                    item.SourceCamera == camera) return item;
            }
            return null;
        }
    }
}
