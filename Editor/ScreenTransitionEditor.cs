using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UnityCoder.SimpleScreenTransition.Editor
{
    [CustomEditor(typeof(ScreenTransition))]
    public sealed class ScreenTransitionEditor : UnityEditor.Editor
    {
        private Material previewMaterial;
        private Texture2D demoA, demoB;
        private RenderTexture previewTexture;
        private float previewProgress = 0.5f;
        private double startTime;
        private bool animating, live, useDemo = true;
        private float originalProgress;

        private void OnEnable() { EditorApplication.update += Tick; }
        private void OnDisable()
        {
            EditorApplication.update -= Tick;
            RestoreLive();
            if (previewMaterial != null) DestroyImmediate(previewMaterial);
            if (demoA != null) DestroyImmediate(demoA);
            if (demoB != null) DestroyImmediate(demoB);
            if (previewTexture != null) { previewTexture.Release(); DestroyImmediate(previewTexture); }
        }

        public override void OnInspectorGUI()
        {
            var controller = (ScreenTransition)target;
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("output"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("sourceCamera"));
            var output = (TransitionOutput)serializedObject.FindProperty("output").enumValueIndex;
            if (output == TransitionOutput.RenderTexture)
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("sourceTexture"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("outputTexture"));
            }
            else if (output == TransitionOutput.Manual)
                EditorGUILayout.PropertyField(serializedObject.FindProperty("sourceTexture"));

            EditorGUILayout.PropertyField(serializedObject.FindProperty("target"));
            var mode = (TransitionTarget)serializedObject.FindProperty("target").enumValueIndex;
            if (mode == TransitionTarget.Texture) EditorGUILayout.PropertyField(serializedObject.FindProperty("targetTexture"));
            if (mode == TransitionTarget.CameraTexture) EditorGUILayout.PropertyField(serializedObject.FindProperty("targetCamera"));
            var profile = serializedObject.FindProperty("profile");
            EditorGUILayout.PropertyField(profile);
            if (profile.objectReferenceValue == null)
                DrawSettings(serializedObject.FindProperty("settings"));
            else
            {
                var asset = new SerializedObject(profile.objectReferenceValue);
                asset.Update();
                DrawSettings(asset.FindProperty("settings"));
                asset.ApplyModifiedProperties();
            }
            EditorGUILayout.PropertyField(serializedObject.FindProperty("progress"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("unscaledTime"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("playOnStart"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("onCovered"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("onRevealed"));
            serializedObject.ApplyModifiedProperties();

            DrawValidation(controller);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Transition preview", EditorStyles.boldLabel);
            useDemo = EditorGUILayout.Toggle("Use demo images", useDemo);
            bool nextLive = EditorGUILayout.Toggle("Preview on output", live);
            if (nextLive != live)
            {
                if (nextLive) { originalProgress = controller.Progress; live = true; }
                else RestoreLive();
            }
            EditorGUI.BeginChangeCheck();
            previewProgress = EditorGUILayout.Slider("Preview progress", previewProgress, 0, 1);
            if (EditorGUI.EndChangeCheck())
            {
                animating = false;
                ApplyLive(controller);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(animating ? "Restart Preview" : "Play Preview"))
                {
                    startTime = EditorApplication.timeSinceStartup;
                    animating = true;
                    previewProgress = 0;
                    ApplyLive(controller);
                }
                if (GUILayout.Button("Stop / Reset"))
                {
                    animating = false;
                    previewProgress = 0;
                    RestoreLive();
                }
            }

            var rect = GUILayoutUtility.GetAspectRect(16f / 9f);
            if (Event.current.type == EventType.Repaint)
            {
                EnsurePreview();
                Texture a = useDemo ? demoA : controller.ResolveSourceTexture();
                if (a == null) a = demoA;
                Texture b = useDemo ? demoB : controller.ResolveTargetTexture();
                TransitionBlitter.Blit(a, previewTexture, previewMaterial, controller.Settings, b, previewProgress);
                EditorGUI.DrawPreviewTexture(rect, previewTexture, null, ScaleMode.ScaleToFit);
            }

            if (Application.isPlaying)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Cover")) controller.Cover();
                    if (GUILayout.Button("Reveal")) controller.Reveal();
                    if (GUILayout.Button("Capture")) controller.CaptureCurrentFrame();
                }
                using (new EditorGUI.DisabledScope(!controller.HasCapture))
                    if (GUILayout.Button("Reveal From Capture")) controller.RevealFromCapture();
            }
        }

        private static void DrawSettings(SerializedProperty p)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Effect settings", EditorStyles.boldLabel);
            var effect = p.FindPropertyRelative("effect");
            EditorGUILayout.PropertyField(effect);
            string[] common = { "color", "duration", "easing", "angle", "center", "softness",
                "detail", "intensity", "seed", "reversePattern" };
            foreach (var name in common) EditorGUILayout.PropertyField(p.FindPropertyRelative(name));
            var fx = (TransitionEffect)effect.enumValueIndex;
            if (fx == TransitionEffect.MaskWipe || fx == TransitionEffect.LogoZoom)
            {
                foreach (var name in new[] { "mask", "maskChannel", "invertMask", "preserveMaskAspect" })
                    EditorGUILayout.PropertyField(p.FindPropertyRelative(name));
                if (p.FindPropertyRelative("mask").objectReferenceValue == null)
                    EditorGUILayout.HelpBox("Assign a grayscale mask or a transparent silhouette. Without one, this effect uses a circular wipe.", MessageType.Info);
            }
        }

        private static void DrawValidation(ScreenTransition c)
        {
            if (c.output == TransitionOutput.Camera)
            {
                if (c.SourceCamera == null)
                    EditorGUILayout.HelpBox("Assign a source camera or tag a camera MainCamera.", MessageType.Warning);
                if (!TransitionSetup.HasFeature())
                {
                    EditorGUILayout.HelpBox("Camera output requires a Screen Transition Renderer Feature on the camera's URP renderer.", MessageType.Warning);
                    if (GUILayout.Button("Install Renderer Feature")) TransitionSetup.Install();
                }
                else EditorGUILayout.HelpBox("Renderer feature found in the active URP asset. Ensure the source camera uses that renderer.", MessageType.Info);
            }
            if (c.output == TransitionOutput.RenderTexture)
            {
                if (c.ResolveSourceTexture() == null || c.outputTexture == null)
                    EditorGUILayout.HelpBox("Assign an input texture (or source camera Target Texture) and a destination RenderTexture.", MessageType.Warning);
                if (c.SourceCamera == null)
                    EditorGUILayout.HelpBox("No source camera: invoke RenderToTexture() manually after the input is updated.", MessageType.Info);
                if (c.outputTexture == c.ResolveSourceTexture() && c.outputTexture != null)
                    EditorGUILayout.HelpBox("In-place blit is supported, but use distinct textures if the source is not redrawn each frame.", MessageType.Info);
            }
            if (c.target == TransitionTarget.CameraTexture &&
                (c.targetCamera == null || c.targetCamera.targetTexture == null))
                EditorGUILayout.HelpBox("Assign a second camera with an existing Target Texture.", MessageType.Warning);
        }

        private void Tick()
        {
            if (!animating || target == null) return;
            var c = (ScreenTransition)target;
            double seconds = Mathf.Max(.01f,c.Settings.duration);
            float t = Mathf.Clamp01((float)((EditorApplication.timeSinceStartup-startTime)/seconds));
            previewProgress = c.Settings.Evaluate(t);
            ApplyLive(c);
            if (t >= 1) animating = false;
            Repaint();
        }

        private void ApplyLive(ScreenTransition c)
        {
            if (!live) return;
            c.SetProgress(previewProgress);
            if (c.output == TransitionOutput.RenderTexture) c.RenderToTexture();
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }

        private void RestoreLive()
        {
            if (!live) return;
            live = false;
            if (target == null) return;
            var c = (ScreenTransition)target;
            c.SetProgress(originalProgress);
            if (c.output == TransitionOutput.RenderTexture) c.RenderToTexture();
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }

        private void EnsurePreview()
        {
            if (previewMaterial == null) previewMaterial = TransitionBlitter.CreateMaterial();
            if (demoA == null) demoA = CreateDemo(false);
            if (demoB == null) demoB = CreateDemo(true);
            if (previewTexture == null)
            {
                previewTexture = new RenderTexture(512,288,0,RenderTextureFormat.ARGB32)
                    { hideFlags = HideFlags.HideAndDontSave };
                previewTexture.Create();
            }
        }

        private static Texture2D CreateDemo(bool alternate)
        {
            const int w=512,h=288;
            var tex = new Texture2D(w,h,TextureFormat.RGBA32,false)
                { hideFlags=HideFlags.HideAndDontSave, wrapMode=TextureWrapMode.Clamp };
            var pixels = new Color32[w*h];
            Color sky = alternate ? new Color(.92f,.40f,.20f) : new Color(.12f,.58f,.78f);
            Color land = alternate ? new Color(.25f,.10f,.42f) : new Color(.06f,.24f,.30f);
            for (int y=0;y<h;y++)
            for (int x=0;x<w;x++)
            {
                float u=(float)x/w,v=(float)y/h;
                float mountains=.32f+.13f*Mathf.Sin(u*21+(alternate?2:0))+.07f*Mathf.Cos(u*43);
                Color color=Color.Lerp(sky,Color.white,v*.36f);
                if (v<mountains) color=Color.Lerp(land,sky,v*.3f);
                float dx=(u-(alternate?.73f:.25f))*w/h,dy=v-.72f;
                if(dx*dx+dy*dy<.065f*.065f) color=new Color(1,.92f,.62f);
                if (v<.18f) color=Color.Lerp(land,sky,(.18f-v)*.8f);
                if (Mathf.Abs(v-.09f)<.004f || Mathf.Abs(u-.5f)<.003f && v<.4f)
                    color=Color.Lerp(color,Color.white,.6f);
                pixels[y*w+x]=color;
            }
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            return tex;
        }
    }
}
