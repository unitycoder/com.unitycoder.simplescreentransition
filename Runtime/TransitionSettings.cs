using System;
using UnityEngine;

namespace UnityCoder.SimpleScreenTransition
{
    // Do not reorder or reuse IDs: these are also used by the shader.
    public enum TransitionEffect
    {
        Fade = 0, Crossfade = 1, DipToColor = 2,
        LinearWipe = 3, DiagonalWipe = 4, ClockWipe = 5, RadialWipe = 6,
        Iris = 7, Diamond = 8, Box = 9, Heart = 10, Star = 11,
        VenetianBlinds = 12, Checkerboard = 13, BarnDoors = 14,
        Slide = 15, Push = 16, Zoom = 17, ZoomBlur = 18, Spin = 19,
        Pixelate = 20, Mosaic = 21, Dissolve = 22, FilmBurn = 23,
        Glitch = 24, Scanlines = 25, RGBSplit = 26, Shatter = 27,
        PageTurn = 28, Cube = 29, Ripple = 30, Swirl = 31,
        DreamBlur = 32, Flash = 33, MaskWipe = 34, LogoZoom = 35,
        PolkaDots = 36, Spiral = 37, Curtain = 38, Waterfall = 39,
        CrossZoom = 40, RetroTV = 41, HorizontalSplit = 42, VerticalSplit = 43
    }

    public enum TransitionOutput { Camera, RenderTexture, Manual }
    public enum TransitionTarget { Color, Texture, CameraTexture, CapturedFrame }
    public enum TransitionEasing { Linear, SmoothStep, EaseIn, EaseOut, EaseInOut }
    public enum MaskChannel { Luminance, Alpha, Red }

    [Serializable]
    public sealed class TransitionSettings
    {
        public TransitionEffect effect = TransitionEffect.Fade;
        [ColorUsage(true, true)] public Color color = Color.black;
        [Min(0.01f)] public float duration = 0.65f;
        public TransitionEasing easing = TransitionEasing.SmoothStep;
        [Range(0, 360)] public float angle = 0;
        public Vector2 center = new Vector2(0.5f, 0.5f);
        [Range(0, 0.5f)] public float softness = 0.025f;
        [Range(1, 100)] public float detail = 12;
        [Range(0, 2)] public float intensity = 0.65f;
        [Range(0, 1000)] public int seed = 42;
        public Texture mask;
        public MaskChannel maskChannel = MaskChannel.Alpha;
        public bool invertMask;
        public bool reversePattern;
        [Tooltip("Keep the mask in its original aspect ratio.")]
        public bool preserveMaskAspect = true;

        public float Evaluate(float value)
        {
            value = Mathf.Clamp01(value);
            switch (easing)
            {
                case TransitionEasing.SmoothStep: return value * value * (3 - 2 * value);
                case TransitionEasing.EaseIn: return value * value;
                case TransitionEasing.EaseOut: return 1 - (1 - value) * (1 - value);
                case TransitionEasing.EaseInOut:
                    return value < 0.5f ? 2 * value * value : 1 - 2 * (1 - value) * (1 - value);
                default: return value;
            }
        }
    }

}
