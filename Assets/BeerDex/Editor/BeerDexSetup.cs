using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using Vuforia;

/// <summary>
/// Editor-hulp voor BeerDex (zit niet in de app zelf). Menu "BeerDex" in Unity:
/// 1. Maak scene: AR Camera + licht + alle managers + UI-object + materialen en geluiden gekoppeld.
/// 2. Koppel bier-targets: zet BeerTarget op elke Cylinder/Image Target in de scene en koppelt
///    BeerFound/BeerLost aan On Target Found/Lost (wat je in Dino Battle met de hand deed).
/// </summary>
public static class BeerDexSetup
{
    private const string Root = "Assets/BeerDex";
    private const string ScenePath = Root + "/Scenes/BeerDex.unity";

    [MenuItem("BeerDex/1. Maak scene")]
    public static void CreateScene()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Folder(Root, "Scenes");
        Folder(Root, "Materials");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Vuforia AR Camera (zelfde als GameObject > Vuforia Engine > AR Camera)
        bool cameraMade = EditorApplication.ExecuteMenuItem("GameObject/Vuforia Engine/AR Camera");
        if (!cameraMade || Object.FindFirstObjectByType<VuforiaBehaviour>() == null)
        {
            var camGo = new GameObject("ARCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.01f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<VuforiaBehaviour>();
            camGo.AddComponent<DefaultInitializationErrorHandler>();
        }
        var arCamera = Object.FindFirstObjectByType<VuforiaBehaviour>().gameObject;
        arCamera.tag = "MainCamera";

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        lightGo.transform.rotation = Quaternion.Euler(50, -30, 0);

        // Managers
        var managers = new GameObject("BeerDex");
        managers.AddComponent<BeerDatabase>();
        managers.AddComponent<UserDataManager>();
        managers.AddComponent<ScanManager>();
        var catchGame = managers.AddComponent<CatchGame>();
        catchGame.bottleMaterial = LitMaterial();
        catchGame.particleMaterial = ParticleMaterial();

        var audioGo = new GameObject("Sounds");
        audioGo.transform.SetParent(managers.transform, false);
        audioGo.AddComponent<AudioSource>().playOnAwake = false;
        var sounds = audioGo.AddComponent<SoundEffects>();
        sounds.click = Clip("click");
        sounds.scan = Clip("scan");
        sounds.throwCap = Clip("throw");
        sounds.hit = Clip("hit");
        sounds.caught = Clip("caught");
        sounds.miss = Clip("miss");
        sounds.escaped = Clip("escaped");

        // UI (de schermen zelf worden bij het opstarten opgebouwd door AppUI)
        var ui = new GameObject("AppUI", typeof(RectTransform));
        ui.layer = 5;
        ui.AddComponent<AppUI>();

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        LinkTargets();
        Debug.Log("BeerDex: scene gemaakt in " + ScenePath);
    }

    [MenuItem("BeerDex/2. Koppel bier-targets")]
    public static void LinkTargets()
    {
        var database = Object.FindFirstObjectByType<BeerDatabase>();
        int linked = 0;
        string unknown = "";

        foreach (var observer in Object.FindObjectsByType<ObserverBehaviour>(FindObjectsSortMode.None))
        {
            if (!(observer is CylinderTargetBehaviour || observer is ImageTargetBehaviour || observer is ModelTargetBehaviour)) continue;

            var beerTarget = observer.GetComponent<BeerTarget>();
            if (beerTarget == null) beerTarget = observer.gameObject.AddComponent<BeerTarget>();
            if (string.IsNullOrEmpty(beerTarget.beerId)) beerTarget.beerId = (observer.TargetName ?? "").ToLower();

            // Grootte van het flesje meten via de preview in de editor (zoals in Graanregen)
            var renderers = observer.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.GetComponentInParent<BeerTarget>() == beerTarget && !(r is ParticleSystemRenderer)).ToArray();
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                Vector3 ls = observer.transform.lossyScale;
                if (b.size.sqrMagnitude > 1e-8f)
                {
                    beerTarget.hasMeasuredBounds = true;
                    beerTarget.localCenter = observer.transform.InverseTransformPoint(b.center);
                    beerTarget.localSize = new Vector3(b.size.x / ls.x, b.size.y / ls.y, b.size.z / ls.z);
                }
            }

            // BeerFound / BeerLost koppelen aan On Target Found / Lost
            var handler = observer.GetComponent<DefaultObserverEventHandler>();
            if (handler == null) handler = observer.gameObject.AddComponent<DefaultObserverEventHandler>();
            AddListenerOnce(handler.OnTargetFound, beerTarget.BeerFound, "BeerFound");
            AddListenerOnce(handler.OnTargetLost, beerTarget.BeerLost, "BeerLost");
            EditorUtility.SetDirty(handler);
            EditorUtility.SetDirty(beerTarget);

            if (database != null && database.GetBeer(beerTarget.beerId) == null) unknown += "\n- " + beerTarget.beerId;
            linked++;
        }

        if (linked > 0)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }

        string message = linked + " target(s) gekoppeld.";
        if (unknown.Length > 0)
            message += "\n\nDeze target-namen staan niet in beers.json (geef het target dezelfde naam als het id van het bier):" + unknown;
        if (linked == 0)
            message = "Nog geen Cylinder Targets in de scene.\nVoeg ze toe via GameObject > Vuforia Engine > Cylinder Target en kies daarna dit menu opnieuw.";
        Debug.Log("BeerDex: " + message);
        if (!Application.isBatchMode) EditorUtility.DisplayDialog("BeerDex", message, "OK");
    }

    private static void AddListenerOnce(UnityEvent unityEvent, UnityAction action, string methodName)
    {
        for (int i = 0; i < unityEvent.GetPersistentEventCount(); i++)
        {
            if (unityEvent.GetPersistentMethodName(i) == methodName) return;
        }
        UnityEventTools.AddPersistentListener(unityEvent, action);
    }

    // ------------------------------------------------------------------ assets

    private static AudioClip Clip(string name)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Sounds/" + name + ".wav");
    }

    private static Material LitMaterial()
    {
        string path = Root + "/Materials/Bottle.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", 0.8f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material ParticleMaterial()
    {
        string texPath = Root + "/Materials/SoftDot.png";
        if (!File.Exists(texPath))
        {
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 32f;
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1 - d) * 3)));
                }
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(texPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(texPath);
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        string path = Root + "/Materials/Confetti.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
        mat.SetFloat("_Surface", 1);
        mat.SetFloat("_Blend", 0);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }

    private static void Folder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    // ------------------------------------------------------------------ build (voor de command line)

    public static void BuildAndroid()
    {
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/BeerDex.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log("BeerDex build: " + report.summary.result + " (" + report.summary.totalSize / 1048576 + " MB)");
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
