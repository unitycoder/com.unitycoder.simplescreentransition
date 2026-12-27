# Simple Screen Transition

Simple GPU screen transitions for Unity 6.7 and the Universal Render Pipeline (Render Graph). 44 built-in effects, a custom Inspector preview, reusable effect profiles, and three output workflows. No scene overlay, third-party library or separate effect prefab is required.

## Installation

This repository is a Unity Package Manager package. Place its contents (including package.json) at the root of your GitHub repository.

In Unity, open Window > Package Management > Package Manager > + > Install package from git URL.

Example, after publishing to your own GitHub account:

```
https://github.com/unitycoder/com.unitycoder.simplescreentransition.git
```

Local testing: choose Install package from disk and select package.json, or install the supplied .tgz through Install package from tarball. Unity 6.7 (6000.7), URP 17 or newer, Render Graph enabled, desktop non-XR cameras are the intended initial target. URP is a dependency; use the version bundled with your Unity editor/project.

## Quick setup (camera)

1. Open GameObject > UnityCoder > Simple Screen Transition.
2. Select the new component, then press Install Renderer Feature. This offers to add the feature to each editable Universal Renderer in the active URP asset. Alternatively, select the renderer data asset and add Screen Transition Renderer Feature manually.
3. Leave Source Camera blank to use a camera on the same GameObject, or the tagged MainCamera. You can explicitly assign one.
4. Choose an effect, duration and target (Color is the default).
5. Press Play Preview to see the effect in the Inspector, or enable Preview on output to preview the real Game view in Edit mode. Reset or deselect to restore the previous progress.
6. Call Cover(), Reveal() or CoverAndReveal() in gameplay; or set Play On Start.

Render Graph is required for Camera output. Compatibility Mode is not implemented. The renderer pass defaults to AfterRenderingPostProcessing; configure the injection point in the renderer feature if needed (keep it before the final back-buffer blit). If a custom renderer uses the back buffer directly, set Intermediate Texture to Always in Universal Renderer settings.

## Output workflows

| Mode | Source A | Destination | Requires renderer feature |
|---|---|---|---|
| Camera | Selected camera color buffer | Same camera's color output | Yes |
| RenderTexture | Source Texture, or Source Camera's Target Texture | Output Texture | No |
| Manual | Any Texture passed to Blit() | Any RenderTexture passed to Blit() | No |

Camera mode does not modify camera targets. RenderTexture mode updates when the Source Camera finishes rendering; use a separate output texture so the input remains clean. If no camera is available, or update timing must be controlled, call RenderToTexture() yourself or use Manual mode. When combining two live cameras, render the target camera first (e.g. lower camera priority/depth) so its Target Texture contains the current frame. The component never enables, disables, or reroutes cameras automatically.

### Target B

- Color: cover the camera with the configured transition color.
- Texture: transition to a Texture2D or a RenderTexture.
- Camera Texture: transition to the existing Target Texture of a second camera.
- Captured Frame: transition to the snapshot captured with CaptureCurrentFrame().

Progress 0 = source A; progress 1 = target B. Cover increases progress, Reveal decreases it. Fade and Crossfade use the same blend operator: use Color for a fade and a texture/capture for a crossfade. Dip To Color uses the selected color between A and B.

## Effects

| Category | Effects |
|---|---|
| General | Fade, Crossfade, Dip To Color, Flash |
| Wipes | Linear, Diagonal, Clock, Radial, Iris, Diamond, Box, Heart, Star, Spiral, Barn Doors |
| Classic TV and retro | Venetian Blinds, Checkerboard, Polka Dots, Curtain, Waterfall, Retro TV, Scanlines, Horizontal Split, Vertical Split |
| Movement | Slide, Push, Zoom, Cross Zoom, Spin, Cube, Page Turn |
| Distortion | Zoom Blur, Dream Blur, Ripple, Swirl, RGB Split, Glitch |
| Particles / blocks | Pixelate, Mosaic, Dissolve, Film Burn, Shatter |
| Custom imagery | Mask Wipe, Logo Zoom |

All effects are GPU-only approximations; Shatter uses animated triangular sampling, not simulated geometry. Page Turn and Cube are stylized 2D perspective effects rather than mesh-based simulations.

### Mask and logo wipe

For Mask Wipe, assign a grayscale transition map and select Luminance or Red. Dark pixels reveal first, bright pixels last; select Invert Mask to switch. Import numerical maps without sRGB if the values should be literal.

For Logo Zoom, assign a transparent PNG with a solid white silhouette or an alpha mask of your own logo/emblem. Select Alpha for transparency, or Luminance for a black-and-white mask. The silhouette grows about Center until it resolves into a full-screen reveal. Adjust Intensity for scale, Angle for rotation, Softness for the edge and Preserve Mask Aspect for the logo proportions. This supports original comic-style emblem transitions with any user-provided artwork. No third-party logos are bundled.

### Controls

Duration and Easing set the timing of Cover / Reveal. Angle, Center, Softness, Detail, Intensity, Seed and Reverse Pattern are shared effect controls; only relevant parameters are used by each effect. Reverse Pattern reverses directional and threshold-based wipes, not every effect. SetProgress() takes raw 0-1 progress for Timeline/animation/custom code. Create a reusable profile from Assets > Create > UnityCoder > Screen Transition Profile. Assigning a profile replaces local settings; Inspector edits are then edits to the shared asset.

## Scripting

```csharp
using UnityCoder.SimpleScreenTransition;
using UnityEngine;

public class TransitionDemo : MonoBehaviour
{
    public ScreenTransition transition;

    public void SwitchMenu()
    {
        transition.target = TransitionTarget.Color;
        transition.CoverAndReveal(() =>
        {
            // Change the menu or scene content while covered.
        });
    }

    public void ManualBlit(Texture source, RenderTexture destination)
    {
        transition.SetProgress(0.5f);
        transition.Blit(source, destination);
    }
}
```

Cover(float duration = -1, Action finished = null) and Reveal(...) use the effect duration when duration is negative. PlayTo(value) animates to an arbitrary progress; Stop() leaves the current progress intact. onCovered and onRevealed UnityEvents fire when the corresponding endpoint is reached by playback. SetProgress() cancels playback without events.

### Captured-frame crossfade

For camera A to new scene content, capture the old frame before changing the view:

```csharp
IEnumerator Crossfade()
{
    transition.SetProgress(0);
    transition.CaptureCurrentFrame();
    float timeout = Time.realtimeSinceStartup + 2;
    while (!transition.HasCapture && Time.realtimeSinceStartup < timeout)
        yield return null;
    if (!transition.HasCapture)
        yield break;

    // Change the view here. Keep the transition component active.
    transition.settings.effect = TransitionEffect.Crossfade;
    transition.RevealFromCapture();
}
```

If using a profile, set its effect or select a Crossfade profile instead. Camera capture is scheduled for the next render and marks HasCapture during recording. Wait for the next update (as above) before changing content; the capture frame itself is unmodified. RevealFromCapture chooses the stored frame as B, starts at progress 1, and reveals the new live A. ReleaseCapture() frees the snapshot when no longer needed. For scene loading, keep the controller alive with DontDestroyOnLoad and reassign Source Camera if needed, or route via the new scene's tagged MainCamera. For RenderTexture and Manual modes capture is immediate from the assigned input; CaptureTexture(texture) accepts an explicit texture.

## Editor preview

The Inspector preview uses two generated demo images by default (no camera necessary). Disable Use Demo Images to use the available source/target textures and selected transition color. A screen camera without a Target Texture cannot be sampled by that thumbnail, so it substitutes demo source A. Enable Preview on Output to preview the real camera in Game view (feature must be installed), or the actual RenderTexture. Live preview temporarily changes progress; reset or deselect to restore it. The thumbnail can scrub all effects independently of the live game.

## Limits and testing

- Initial implementation targets standard mono URP cameras, full viewport, Forward/Forward+/Deferred. XR, camera stacking, dynamic resolution, WebGL/mobile, and other pipelines have not been validated; do not assume camera stacking or XR texture-array targets work.
- Screen Space Overlay Canvas renders after the camera effect. Use Screen Space Camera or World Space for UI that should transition with the scene.
- One controller per source camera is recommended. If multiple match, the most recently enabled one wins.
- Camera mode allocates one transient color target when progress is greater than zero; inactive mode skips the effect pass. The snapshot is allocated only on request and kept until released or the controller is disabled.
- Manual/RenderTexture mode supports 2D textures, not texture arrays. In-place blits are protected with a temporary copy, but repeated in-place blits accumulate unless the texture is refreshed.
- Unity was not available in the package-building environment. The initial package needs import, shader compilation, and visual/runtime verification in Unity 6.7. See Documentation~/Testing.md for a smoke-test checklist.
