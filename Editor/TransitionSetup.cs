using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UnityCoder.SimpleScreenTransition.Editor
{
    public static class TransitionSetup
    {
        [MenuItem("GameObject/UnityCoder/Simple Screen Transition", false, 10)]
        private static void AddObject(MenuCommand command)
        {
            var obj = new GameObject("Simple Screen Transition");
            Undo.RegisterCreatedObjectUndo(obj, "Create Screen Transition");
            GameObjectUtility.SetParentAndAlign(obj, command.context as GameObject);
            obj.AddComponent<ScreenTransition>();
            Selection.activeGameObject = obj;
        }

        private static List<ScriptableRendererData> RendererData()
        {
            var result = new List<ScriptableRendererData>();
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return result;
            var so = new SerializedObject(urp);
            var list = so.FindProperty("m_RendererDataList");
            if (list == null || !list.isArray) return result;
            for (int i=0;i<list.arraySize;i++)
            {
                var data = list.GetArrayElementAtIndex(i).objectReferenceValue as UniversalRendererData;
                if (data != null && !result.Contains(data)) result.Add(data);
            }
            return result;
        }

        internal static bool HasFeature()
        {
            foreach (var data in RendererData())
                foreach (var feature in data.rendererFeatures)
                    if (feature is ScreenTransitionRendererFeature && feature.isActive) return true;
            return false;
        }

        [MenuItem("Tools/UnityCoder/Simple Screen Transition/Install Renderer Feature")]
        public static void Install()
        {
            var dataList = RendererData();
            if (dataList.Count == 0)
            {
                EditorUtility.DisplayDialog("Screen Transition",
                    "No Universal Renderer Data found in the active URP asset. Add Screen Transition Renderer Feature manually in your renderer asset.", "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog("Install Screen Transition",
                "Add the feature to each editable Universal Renderer in the active URP asset? You can also add it manually.", "Install", "Cancel")) return;

            int installed = 0, skipped = 0;
            foreach (var data in dataList)
            {
                bool exists = false;
                foreach (var feature in data.rendererFeatures)
                {
                    if (!(feature is ScreenTransitionRendererFeature)) continue;
                    exists = true;
                    if (!feature.isActive) { Undo.RecordObject(feature,"Enable Screen Transition"); feature.SetActive(true); EditorUtility.SetDirty(feature); }
                }
                if (exists) continue;
                string path = AssetDatabase.GetAssetPath(data);
                if (!path.StartsWith("Assets/") || !AssetDatabase.IsOpenForEdit(data))
                { skipped++; continue; }

                Undo.RecordObject(data, "Install Screen Transition");
                var newFeature = ScriptableObject.CreateInstance<ScreenTransitionRendererFeature>();
                newFeature.name = "Simple Screen Transition";
                AssetDatabase.AddObjectToAsset(newFeature,data);
                Undo.RegisterCreatedObjectUndo(newFeature,"Install Screen Transition");
                newFeature.Create();
                data.rendererFeatures.Add(newFeature);
                EditorUtility.SetDirty(data);
                var serialized = new SerializedObject(data);
                var map = serialized.FindProperty("m_RendererFeatureMap");
                if (map != null && map.isArray &&
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(newFeature,out string guid,out long id))
                {
                    int index = data.rendererFeatures.Count-1;
                    if (map.arraySize <= index) map.arraySize = index+1;
                    map.GetArrayElementAtIndex(index).longValue = id;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                data.SetDirty();
                AssetDatabase.SaveAssets();
                installed++;
            }
            Debug.Log("Simple Screen Transition: installed on " + installed + " renderer(s); skipped " + skipped +
                " non-editable renderer(s). Existing features were not duplicated.");
        }

        [MenuItem("Tools/UnityCoder/Simple Screen Transition/Validate")]
        public static void ValidateSetup()
        {
            Debug.Log(HasFeature() ? "Simple Screen Transition: renderer feature installed in active URP asset."
                : "Simple Screen Transition: no active feature found. RenderTexture and manual modes do not require one.");
        }
    }
}
