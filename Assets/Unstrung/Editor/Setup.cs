using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Unstrung.EditorTools
{
    /// One-shot project setup: a 3D forward+ renderer, UI panel, boot scene and build settings.
    public static class Setup
    {
        const string S = "Assets/Settings/";
        static void P(SerializedObject o, string n, object v) { var p = o.FindProperty(n); if (p == null) { Debug.LogWarning("no property " + n); return; } switch (v) { case bool b: p.boolValue = b; break; case int i: p.intValue = i; break; case float f: p.floatValue = f; break; case Object u: p.objectReferenceValue = u; break; } }
        [MenuItem("Unstrung/Set up project")]
        public static void Run()
        {
            var rd = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(S + "Renderer2D.asset"); AssetDatabase.DeleteAsset(S + "Unstrung_Renderer.asset");
            var pa = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(S + "UniversalRP.asset"); var so = new SerializedObject(pa); var list = so.FindProperty("m_RendererDataList"); list.arraySize = 1; list.GetArrayElementAtIndex(0).objectReferenceValue = rd; P(so, "m_DefaultRendererIndex", 0); P(so, "m_SupportsHDR", true); P(so, "m_MSAA", 1); P(so, "m_MainLightShadowsSupported", true); P(so, "m_MainLightShadowmapResolution", 4096); P(so, "m_AdditionalLightsRenderingMode", 1); P(so, "m_AdditionalLightsPerObjectLimit", 8); P(so, "m_AdditionalLightShadowsSupported", true); P(so, "m_AdditionalLightsShadowmapResolution", 2048); P(so, "m_ShadowDistance", 60f); P(so, "m_ShadowCascadeCount", 1); P(so, "m_SoftShadowsSupported", true); P(so, "m_SoftShadowQuality", 2); P(so, "m_ShadowDepthBias", .6f); P(so, "m_ShadowNormalBias", .4f); P(so, "m_RequireDepthTexture", false); P(so, "m_UseSRPBatcher", true); so.ApplyModifiedProperties(); EditorUtility.SetDirty(pa);
            GraphicsSettings.defaultRenderPipeline = pa; for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = pa; } QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1, true);
            const string pp = "Assets/Unstrung/Resources/UI/Panel.asset"; var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(pp); if (!ps) { ps = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(ps, pp); } ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Unstrung/Resources/UI/Theme.tss"); ps.scaleMode = PanelScaleMode.ScaleWithScreenSize; ps.referenceResolution = new Vector2Int(1920, 1080); ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; ps.match = 1; EditorUtility.SetDirty(ps);
            // kept as assets: a shader only ever looked up by name is stripped from builds
            foreach (var (n, sh) in new[] { ("SpriteLit", "Universal Render Pipeline/2D/Sprite-Lit-Default"), ("SpriteUnlit", "Universal Render Pipeline/2D/Sprite-Unlit-Default") }) { var mp = "Assets/Unstrung/Resources/Shaders/" + n + ".mat"; if (!AssetDatabase.LoadAssetAtPath<Material>(mp)) AssetDatabase.CreateAsset(new Material(Shader.Find(sh)), mp); }
            PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.unstrung.game"); PlayerSettings.SplashScreen.showUnityLogo = false;
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Game").AddComponent<Game>(); System.IO.Directory.CreateDirectory("Assets/Unstrung/Scenes"); EditorSceneManager.SaveScene(sc, "Assets/Unstrung/Scenes/Unstrung.unity"); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Unstrung/Scenes/Unstrung.unity", true) }; AssetDatabase.SaveAssets(); Debug.Log("Unstrung project set up");
        }
        /// The picture in the Dock. Lives outside Resources, so the game itself does not carry a second copy.
        static void Icon()
        {
            const string p = "Assets/Unstrung/Icon/app.png"; var im = (TextureImporter)AssetImporter.GetAtPath(p); if (im.textureType != TextureImporterType.Default || im.textureCompression != TextureImporterCompression.Uncompressed || im.maxTextureSize != 1024 || im.mipmapEnabled) { im.textureType = TextureImporterType.Default; im.textureCompression = TextureImporterCompression.Uncompressed; im.maxTextureSize = 1024; im.mipmapEnabled = false; im.alphaIsTransparency = true; im.npotScale = TextureImporterNPOTScale.None; im.SaveAndReimport(); }
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); var to = UnityEditor.Build.NamedBuildTarget.Standalone; var all = new Texture2D[PlayerSettings.GetIconSizes(to, IconKind.Application).Length]; for (int i = 0; i < all.Length; i++) all[i] = t; PlayerSettings.SetIcons(to, all, IconKind.Application); PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { t }, IconKind.Any); AssetDatabase.SaveAssets();
        }
        [MenuItem("Unstrung/Build Mac app")]
        public static void Build()
        {
            Icon();
            UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.ARM64; var r = BuildPipeline.BuildPlayer(new[] { "Assets/Unstrung/Scenes/Unstrung.unity" }, "Build/UNSTRUNG.app", BuildTarget.StandaloneOSX, BuildOptions.CompressWithLz4HC); Debug.Log("build " + r.summary.result + " " + r.summary.totalErrors + " errors " + r.summary.totalSize / 1048576 + " MB");
        }
        /// What people download: no dev mode, one Mac app for both kinds of Mac. See tools/release/release.sh.
        public static void ReleaseMac() => Release(BuildTarget.StandaloneOSX, "Build/release/mac/UNSTRUNG.app");
        public static void ReleaseWindows() => Release(BuildTarget.StandaloneWindows64, "Build/release/windows/UNSTRUNG.exe");
        static void Release(BuildTarget to, string path)
        {
            // A copy taken while the editor was open can have lost track of the one script everything hangs on. It still builds, and then starts to nothing.
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Unstrung/Scenes/Unstrung.unity"); if (UnityEngine.Object.FindFirstObjectByType<Game>() == null) { Debug.LogError("release Failed: the Game script is missing from the scene. Copy the project again, with Unity closed."); if (Application.isBatchMode) EditorApplication.Exit(3); return; }
            Icon(); UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64ARM64;
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Unstrung/Scenes/Unstrung.unity" }, locationPathName = path, target = to, targetGroup = BuildTargetGroup.Standalone, options = BuildOptions.CompressWithLz4HC, extraScriptingDefines = new[] { "UNSTRUNG_RELEASE" } });
            Debug.Log("release " + to + " " + r.summary.result + " " + r.summary.totalErrors + " errors " + r.summary.totalSize / 1048576 + " MB"); if (Application.isBatchMode && r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
    class ImportRules : AssetPostprocessor
    {
        public override uint GetVersion() => 7;
        void OnPreprocessTexture()
        {
            if (assetPath.Contains("Unstrung/Resources/Art/")) { var a = (TextureImporter)assetImporter; string n = System.IO.Path.GetFileNameWithoutExtension(assetPath); bool both = n == "fill" || assetPath.Contains("tile/deep") || assetPath.Contains("tile/molten") || assetPath.Contains("tile/iceslab") || assetPath.Contains("tile/draft"), strip = both || n is "top" or "side" or "under" or "far" or "mid" or "near" || assetPath.Contains("thread/") || assetPath.Contains("tile/plank") || assetPath.Contains("tile/pins") || assetPath.Contains("tile/surface") || assetPath.Contains("tile/icetop") || assetPath.Contains("tile/iceedge"); a.textureType = TextureImporterType.Default; a.sRGBTexture = true; a.alphaIsTransparency = true; a.npotScale = TextureImporterNPOTScale.None; a.mipmapEnabled = true; a.wrapModeU = strip ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; a.wrapModeV = both ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; a.maxTextureSize = 4096; a.textureCompression = TextureImporterCompression.Uncompressed; a.filterMode = FilterMode.Trilinear; return; } if (!assetPath.Contains("Unstrung/Resources/Textures")) return; var t = (TextureImporter)assetImporter; t.textureType = TextureImporterType.Default; t.sRGBTexture = false; t.wrapMode = TextureWrapMode.Repeat; t.mipmapEnabled = true; t.anisoLevel = 8; t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.textureCompression = TextureImporterCompression.CompressedHQ; }
        /// Art is BC7: a quarter of the size, no visible loss, and every PC and every Mac reads it (ASTC turns to noise on anything but Apple chips).
        /// It wants sides that divide by four. The others stay uncompressed; for a release tools/release/prepare.py resizes those first.
        /// Each mip is compressed by itself: Unity's importer refuses pictures of these shapes, and CompressTexture on the whole shears every mip whose sides don't divide by four.
        void OnPostprocessTexture(Texture2D t)
        {
            if (!assetPath.Contains("Unstrung/Resources/Art/") || t.width % 4 != 0 || t.height % 4 != 0) return; var all = new System.IO.MemoryStream();
            for (int m = 0; m < t.mipmapCount; m++)
            {
                int w = Mathf.Max(1, t.width >> m), h = Mathf.Max(1, t.height >> m), W = (w + 3) / 4 * 4, H = (h + 3) / 4 * 4; var a = t.GetPixels32(m); var b = a;
                if (W != w || H != h) { b = new Color32[W * H]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) b[y * W + x] = a[Mathf.Min(y, h - 1) * w + Mathf.Min(x, w - 1)]; }
                var one = new Texture2D(W, H, TextureFormat.RGBA32, false); one.SetPixels32(b); one.Apply(false); EditorUtility.CompressTexture(one, TextureFormat.BC7, TextureCompressionQuality.Normal); var raw = one.GetRawTextureData(); all.Write(raw, 0, raw.Length); Object.DestroyImmediate(one);
            }
            EditorUtility.CompressTexture(t, TextureFormat.BC7, TextureCompressionQuality.Fast); t.LoadRawTextureData(all.ToArray()); t.Apply(false);
        }
        void OnPreprocessAudio() { if (!assetPath.Contains("Unstrung/Resources/Audio")) return; var a = (AudioImporter)assetImporter; bool mus = assetPath.Contains("/Music/"); var s = a.defaultSampleSettings; s.loadType = mus ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = mus ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = .8f; a.defaultSampleSettings = s; }
    }
}
