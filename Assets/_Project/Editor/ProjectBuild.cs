using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Ceniza.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Ceniza.Editor
{
    public static class ProjectBuild
    {
        private const string ScenePath = "Assets/_Project/Scenes/Cronicas.unity";
        private const string Configuration = "Assets/_Project/Settings/";
        private const string Resources = "Assets/_Project/Resources/";

        [MenuItem("Crónicas/Preparar proyecto")]
        public static void Prepare()
        {
            Directory.CreateDirectory(Configuration);
            Directory.CreateDirectory(Resources+"Audio/");
            PlayerSettings.companyName = "Mao Castillo";
            PlayerSettings.productName = "Crónicas del Rey Demonio";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"com.maocastillo.cronicas");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.bundleVersionCode = 10000;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[] { GraphicsDeviceType.OpenGLES3 });
            var launchIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(Resources+"Art/Aplicacion.png");
            var iconSizes = PlayerSettings.GetIconSizesForTargetGroup(BuildTargetGroup.Unknown);
            if (launchIcon!=null)
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown,iconSizes.Select(_=>launchIcon).ToArray());
            EditorUserBuildSettings.buildAppBundle = false;
            ConfigurePipeline();
            ConfigureTmp();
            MakeFont("Lectura");
            MakeFont("Titulo");
            ConfigureTmp();
            MakeMixer();
            ConfigureTextures();
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var game = new GameObject("Crónicas del Rey Demonio");
                game.AddComponent<Game>();
                EditorSceneManager.SaveScene(scene,ScenePath);
            }
            EditorBuildSettings.scenes = new[]{ new EditorBuildSettingsScene(ScenePath,true) };
            AssetDatabase.SaveAssets();
            Debug.Log("CENIZA_PROJECT_READY");
        }

        private static void ConfigurePipeline()
        {
            string path = Configuration+"CenizaURP.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer,Configuration+"CenizaRenderer.asset");
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline,path);
            }
            pipeline.renderScale = 1;
            pipeline.shadowDistance = 42;
            pipeline.msaaSampleCount = 2;
            pipeline.supportsHDR = false;
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            var graphics = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var shaders = graphics.FindProperty("m_AlwaysIncludedShaders");
            foreach (var name in new[] { "Universal Render Pipeline/Lit","Universal Render Pipeline/Particles/Unlit","TextMeshPro/Distance Field" })
            {
                var shader = Shader.Find(name);
                if (shader == null || Enumerable.Range(0,shaders.arraySize).Any(index=>shaders.GetArrayElementAtIndex(index).objectReferenceValue==shader)) continue;
                int offset = shaders.arraySize++;
                shaders.GetArrayElementAtIndex(offset).objectReferenceValue = shader;
            }
            graphics.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
        }

        private static void MakeFont(string key)
        {
            string path = Resources+"Art/"+key+" SDF.asset";
            if (File.Exists(path)) return;
            var source = AssetDatabase.LoadAssetAtPath<Font>(Resources+"Art/"+key+".ttf");
            var asset = TMP_FontAsset.CreateFontAsset(source,80,8,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic,true);
            asset.name = key+" SDF";
            AssetDatabase.CreateAsset(asset,path);
            AssetDatabase.AddObjectToAsset(asset.atlasTexture,asset);
            AssetDatabase.AddObjectToAsset(asset.material,asset);
            var chars = string.Concat(Enumerable.Range(32,224).Select(c=>(char)c))+"·×−«»¿¡—…♱";
            asset.TryAddCharacters(chars);
            EditorUtility.SetDirty(asset);
        }

        private static void ConfigureTmp()
        {
            const string path = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<TMP_Settings>();
                AssetDatabase.CreateAsset(settings,path);
            }
            var data = new SerializedObject(settings);
            data.FindProperty("m_defaultFontAsset").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Resources+"Art/Lectura SDF.asset");
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void MakeMixer()
        {
            string path = Resources+"Audio/Ceniza.mixer";
            if (File.Exists(path)) return;
            var type = typeof(AudioMixer).Assembly.GetType("UnityEditor.Audio.AudioMixerController") ??
                AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("UnityEditor.Audio.AudioMixerController")).FirstOrDefault(t=>t!=null);
            var create = type?.GetMethod("CreateMixerControllerAtPath",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);
            if (create == null) throw new InvalidOperationException("No se encontró el creador de AudioMixer.");
            create.Invoke(null,new object[]{path});
        }

        private static void ConfigureTextures()
        {
            foreach (string path in Directory.GetFiles(Resources+"Art/","*.png"))
            {
                var texture = AssetImporter.GetAtPath(path) as TextureImporter;
                if (texture == null) continue;
                bool tile = path.EndsWith("trama.png") || path.EndsWith("superficie.png");
                var wrap = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                if (!texture.mipmapEnabled && texture.wrapMode == wrap && texture.alphaIsTransparency) continue;
                texture.mipmapEnabled = false;
                texture.wrapMode = wrap;
                texture.alphaIsTransparency = true;
                texture.SaveAndReimport();
            }
        }

        public static void Android()
        {
            Prepare();
            var keystore = Need("CENIZA_KEYSTORE");
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystore;
            PlayerSettings.Android.keystorePass = Need("CENIZA_KEYSTORE_PASS");
            PlayerSettings.Android.keyaliasName = Need("CENIZA_KEY_ALIAS");
            PlayerSettings.Android.keyaliasPass = Need("CENIZA_KEY_PASS");
            try
            {
                var version = Environment.GetEnvironmentVariable("CENIZA_VERSION");
                if (!string.IsNullOrWhiteSpace(version))
                {
                    version = version.TrimStart('v');
                    var parsed = Version.Parse(version);
                    PlayerSettings.bundleVersion = version;
                    PlayerSettings.Android.bundleVersionCode = parsed.Major*10000+parsed.Minor*100+Math.Max(0,parsed.Build);
                }
                Build(BuildTarget.Android,"Builds/Android/Cronicas-del-Rey-Demonio.apk");
            }
            finally
            {
                PlayerSettings.Android.keystoreName = "";
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasName = "";
                PlayerSettings.Android.keyaliasPass = "";
                PlayerSettings.Android.useCustomKeystore = false;
                AssetDatabase.SaveAssets();
            }
        }

        public static void Desktop() => Build(BuildTarget.StandaloneOSX,"Builds/macOS/Cronicas.app");

        public static void Web() => Build(BuildTarget.WebGL,"Builds/WebGL");

        private static string Need(string key) => Environment.GetEnvironmentVariable(key) ??
            throw new InvalidOperationException("Falta la variable de compilación "+key);

        private static void Build(BuildTarget target, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new[]{ScenePath},path,target,BuildOptions.StrictMode);
            if (report.summary.result!=BuildResult.Succeeded)
                throw new InvalidOperationException("Compilación "+report.summary.result+" con "+report.summary.totalErrors+" errores.");
            Debug.Log("CENIZA_BUILD_OK "+path+" bytes="+report.summary.totalSize+" errors="+report.summary.totalErrors);
        }
    }
}
