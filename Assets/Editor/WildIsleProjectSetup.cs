using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WildIsle.EditorTools
{
    [InitializeOnLoad]
    public static class WildIsleProjectSetup
    {
        const string PipelinePath = "Assets/Settings/WildIsleURP.asset";
        const string RendererPath = "Assets/Settings/WildIsleRenderer.asset";
        const string ScenePath = "Assets/Scenes/Main.unity";

        static int tries;
        static bool done;

        static WildIsleProjectSetup()
        {
            EditorApplication.delayCall += Tick;
        }

        [MenuItem("Wild Isle/Setup Project")]
        public static void SetupMenu()
        {
            done = false;
            tries = 0;
            Tick();
        }

        [MenuItem("Wild Isle/Build Android AAB")]
        public static void BuildAndroid()
        {
            SetupMenu();
            if (!File.Exists(ScenePath))
            {
                Debug.LogError("Wild Isle: scene missing. Run Wild Isle/Setup Project after scripts compile.");
                return;
            }
            Directory.CreateDirectory("Builds");
            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/JackWildIsle.aab",
                target = BuildTarget.Android
            });
            Debug.Log("Wild Isle Android build: " + report.summary.result + " → Builds/JackWildIsle.aab");
        }

        static void Tick()
        {
            if (done) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                Retry();
                return;
            }
            try
            {
                EnsureFolders();
                bool pipeline = EnsurePipeline();
                int shaders = EnsureShaders();
                EnsurePlayer();
                bool scene = EnsureScene();
                AssetDatabase.SaveAssets();
                if (!pipeline || shaders < 3 || !scene)
                {
                    Retry();
                    return;
                }
                done = true;
                Debug.Log("Wild Isle: URP, Android identity and Main scene are ready. Press Play.");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Wild Isle setup: " + e.Message);
                Retry();
            }
        }

        static void Retry()
        {
            if (tries++ > 30) return;
            EditorApplication.delayCall += Tick;
        }

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
                AssetDatabase.CreateFolder("Assets", "Settings");
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");
        }

        static bool EnsurePipeline()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.name = "WildIsleRenderer";
                AssetDatabase.CreateAsset(renderer, RendererPath);

                pipeline = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
                pipeline.name = "WildIsleURP";
                AssetDatabase.CreateAsset(pipeline, PipelinePath);

                var so = new SerializedObject(pipeline);
                var list = so.FindProperty("m_RendererDataList");
                if (list != null)
                {
                    list.arraySize = 1;
                    list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
                }
                var index = so.FindProperty("m_DefaultRendererIndex");
                if (index != null) index.intValue = 0;
                var shadows = so.FindProperty("m_ShadowDistance");
                if (shadows != null) shadows.floatValue = 90f;
                var msaa = so.FindProperty("m_MSAA");
                if (msaa != null) msaa.intValue = 2;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pipeline);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            string[] names = QualitySettings.names;
            for (int i = 0; i < names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            if (names.Length > 0)
                QualitySettings.SetQualityLevel(Mathf.Clamp(current, 0, names.Length - 1), false);
            QualitySettings.shadowDistance = 90f;
            return pipeline != null;
        }

        static int EnsureShaders()
        {
            string[] names =
            {
                "WildIsle/Terrain",
                "WildIsle/Water",
                "WildIsle/Sky",
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Unlit",
                "Universal Render Pipeline/Particles/Unlit",
                "Universal Render Pipeline/Simple Lit",
                "Shader Graphs/glTF-pbrMetallicRoughness",
                "Shader Graphs/glTF-unlit",
                "glTF/PbrMetallicRoughness",
                "glTF/Unlit"
            };
            int found = 0;
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (assets == null || assets.Length == 0) return 0;
            var so = new SerializedObject(assets[0]);
            var arrayProp = so.FindProperty("m_AlwaysIncludedShaders");
            if (arrayProp == null || !arrayProp.isArray) return 0;
            bool changed = false;
            for (int n = 0; n < names.Length; n++)
            {
                Shader shader = Shader.Find(names[n]);
                if (shader == null) continue;
                found++;
                bool has = false;
                for (int i = 0; i < arrayProp.arraySize; i++)
                {
                    if (arrayProp.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    {
                        has = true;
                        break;
                    }
                }
                if (has) continue;
                int idx = arrayProp.arraySize;
                arrayProp.InsertArrayElementAtIndex(idx);
                arrayProp.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
                changed = true;
            }
            if (changed) so.ApplyModifiedProperties();
            return found;
        }

        static void EnsurePlayer()
        {
            PlayerSettings.companyName = "Artemiev";
            PlayerSettings.productName = "Jack: Wild Isle";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.artemiev.jackwildisle");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.artemiev.jackwildisle");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.androidTVCompatibility = false;
            PlayerSettings.stripEngineCode = false;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
        }

        static bool EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                var go = new GameObject("WildIsle");
                go.AddComponent<WildIsle.WildIsleApp>();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            var list = EditorBuildSettings.scenes;
            bool listed = false;
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i].path == ScenePath) listed = true;
            }
            if (!listed)
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            return File.Exists(ScenePath);
        }
    }
}
