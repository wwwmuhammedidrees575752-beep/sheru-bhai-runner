using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sheru.EditorTools
{
    /// <summary>
    /// Menu: Sheru Bhai > 1. Setup Project
    /// Configures Player Settings for Google Play, creates the Main scene, keeps the shaders/fog variants the
    /// procedural visuals need, and adds the scene to the build.
    /// </summary>
    public static class SheruSetup
    {
        public const string PackageName = "com.sherubhai.runner";   // change to your own before the first upload!
        public const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Sheru Bhai/1. Setup Project", priority = 1)]
        public static void Setup()
        {
            ConfigurePlayer();
            IncludeShaders();
            CreateScene();
            EnsureFolders();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (Application.isBatchMode) { Debug.Log("[Sheru] Project configured (batch mode)."); return; }
            EditorUtility.DisplayDialog("Sheru Bhai Runner",
                "Project configured!\n\n" +
                "- Package: " + PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) + "\n" +
                "- IL2CPP, ARM64 + ARMv7, min API 24, portrait\n" +
                "- Scene: " + ScenePath + "\n\n" +
                "Press Play to test (keyboard: Space/Arrows/WASD).", "Jhakaas!");
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Sheru Bhai Studios";
            PlayerSettings.productName = "Sheru Bhai Runner";
            if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android).StartsWith("com.DefaultCompany") ||
                string.IsNullOrEmpty(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)))
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, PackageName);
            }
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "0.1")
                PlayerSettings.bundleVersion = "1.0.0";
            if (PlayerSettings.Android.bundleVersionCode < 1) PlayerSettings.Android.bundleVersionCode = 1;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;          // required by AdMob 11
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;     // highest installed (Play needs the current year's level)
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.SplashScreen.showUnityLogo = false;

            var logo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/logo.png");
            if (logo != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { logo }, IconKind.Any);
        }

        /// <summary>Shaders created at runtime must be "Always Included", and fog variants must not be stripped.</summary>
        static void IncludeShaders()
        {
            var gsAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (gsAsset == null || gsAsset.Length == 0) return;
            var so = new SerializedObject(gsAsset[0]);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            foreach (var name in new[] { "Skybox/Procedural", "Sprites/Default", "Standard" })
            {
                var shader = Shader.Find(name);
                if (shader == null) continue;
                bool found = false;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) found = true;
                if (found) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            }
            SetInt(so, "m_FogStripping", 1);   // custom
            SetInt(so, "m_FogKeepLinear", 1);
            SetInt(so, "m_FogKeepExp", 1);
            SetInt(so, "m_FogKeepExp2", 1);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetInt(SerializedObject so, string prop, int v)
        {
            var p = so.FindProperty(prop);
            if (p != null) p.intValue = v;
        }

        static void CreateScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                // A directional light with shadows + fog in the saved scene keeps those shader variants in builds.
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.shadows = LightShadows.Hard;
                sun.transform.rotation = Quaternion.Euler(14f, 160f, 0f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;

                Directory.CreateDirectory("Assets/_Sheru/Materials");
                var skyShader = Shader.Find("Skybox/Procedural");
                if (skyShader != null)
                {
                    var sky = new Material(skyShader);
                    AssetDatabase.CreateAsset(sky, "Assets/_Sheru/Materials/SunsetSky.mat");
                    RenderSettings.skybox = sky;
                }
                var note = new GameObject("README - GameManager boots automatically at runtime");
                note.hideFlags = HideFlags.None;
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void EnsureFolders()
        {
            foreach (var dir in new[] { "Assets/Resources/sheru/sprites", "Assets/Resources/audio", "Assets/Resources/obstacles", "Assets/Resources/fonts" })
                Directory.CreateDirectory(dir);
        }

        [MenuItem("Sheru Bhai/Open Main Scene", priority = 2)]
        static void OpenScene()
        {
            if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
            else Setup();
        }

        [MenuItem("Sheru Bhai/Reset Save Data", priority = 50)]
        static void ResetSave()
        {
            PlayerPrefs.DeleteAll();
            Debug.Log("[Sheru] Save data cleared.");
        }

        [MenuItem("Sheru Bhai/Give 50,000 Test Coins", priority = 51)]
        static void TestCoins()
        {
            SaveSystem.Load();
            SaveSystem.AddCoins(50000);
            Debug.Log("[Sheru] +50,000 coins");
        }
    }

    /// <summary>Imports your art with the right settings automatically.</summary>
    public class SheruAssetImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            var ti = (TextureImporter)assetImporter;
            string p = assetPath.Replace('\\', '/');
            if (p.Contains("/Resources/sheru/sprites/"))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.spritePivot = new Vector2(0.5f, 0f);
            }
            else if (p.EndsWith("/Resources/logo.png"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.npotScale = TextureImporterNPOTScale.None;   // keep the logo's real aspect ratio
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
            }
        }
    }
}
