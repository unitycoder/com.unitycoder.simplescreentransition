# Initial smoke tests

Use a fresh Unity 6.7 URP project with Render Graph enabled.

1. Install the package from disk. Verify there are no C# errors or shader errors.
2. Add a MainCamera and a visible scene object. Add the transition controller; install the renderer feature. Confirm a second install does not duplicate it.
3. In Edit mode open the Inspector, play each of the 44 effects, scrub at 0, 0.25, 0.5, 0.75 and 1. Confirm the endpoints show exactly A and B. Verify the default Fade against black by disabling demo images.
4. Turn Preview on output on and off, and deselect during playback. Ensure progress is restored.
5. In Play mode test Cover, Reveal, interrupted playback, unscaled time with Time.timeScale = 0 and UnityEvents. Test with two different colors and a shared profile.
6. Capture frame A; switch a scene object or camera pose, then Reveal From Capture. Confirm A appears at the start and live B at the end. Repeat after resizing Game view. Release capture and disable/re-enable controller.
7. For RenderTexture mode create two 512x288 RenderTextures, set one as the camera target and another as Output Texture. Inspect output during playback, then test Manual mode without renderer feature.
8. Test mask alpha, red, luminance, inversion, softness, aspect and logo zoom with transparent artwork.
9. Test Forward, Forward+, Deferred, HDR on/off and post-processing on/off. Verify Frame Debugger or Render Graph Viewer shows no transition pass at progress 0 (unless capture requested), one transition blit otherwise, and no extra permanent textures except snapshot when requested.
10. Build a desktop player; confirm the shader is included through Resources and run the same endpoint tests.
