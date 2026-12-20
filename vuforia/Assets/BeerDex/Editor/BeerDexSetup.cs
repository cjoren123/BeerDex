using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using Vuforia;

/// <summary>
/// Editor-hulp voor BeerDex (zit niet in de app zelf). Menu "BeerDex" in Unity:
/// 1. Maak scene: AR Camera + licht + het GameObject "FlutterBridge" met alle scripts, materialen en geluiden.
/// 2. Koppel bier-targets: zet BeerTarget op elke Image Target in de scene en koppelt
///    BeerFound/BeerLost aan On Target Found/Lost van de DefaultObserverEventHandler.
/// Exporteren naar Flutter gebeurt daarna via het menu Flutter Embed (zie README).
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

        // FlutterBridge: de naam moet exact zo zijn, Flutter stuurt berichten naar dit GameObject.
        var bridge = new GameObject("FlutterBridge");
        bridge.AddComponent<BeerDatabase>();
        bridge.AddComponent<ScanManager>();
        var catchGame = bridge.AddComponent<CatchGame>();
        catchGame.bottleMaterial = LitMaterial();
        catchGame.particleMaterial = ParticleMaterial();
        bridge.AddComponent<BeerDexBridge>();

        var audioGo = new GameObject("Sounds");
        audioGo.transform.SetParent(bridge.transform, false);
        audioGo.AddComponent<AudioSource>().playOnAwake = false;
        var sounds = audioGo.AddComponent<SoundEffects>();
        sounds.click = Clip("click");
        sounds.scan = Clip("scan");
        sounds.throwCap = Clip("throw");
        sounds.hit = Clip("hit");
        sounds.caught = Clip("caught");
        sounds.miss = Clip("miss");
        sounds.escaped = Clip("escaped");

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        Debug.Log("BeerDex: scene gemaakt in " + ScenePath
            + ". Voeg nu je Image Targets toe en kies BeerDex > 2. Koppel bier-targets.");
    }

    [MenuItem("BeerDex/2. Koppel bier-targets")]
    public static void LinkTargets()
    {
        // Testdata uit Resources/beers.json om te controleren of de target-namen kloppen.
        var testDatabase = new GameObject("TestDatabase").AddComponent<BeerDatabase>();
        testDatabase.LoadEditorTestData();

        int linked = 0;
        string unknown = "";

        foreach (var observer in Object.FindObjectsByType<ObserverBehaviour>(FindObjectsSortMode.None))
        {
            if (!(observer is ImageTargetBehaviour || observer is CylinderTargetBehaviour)) continue;

            var beerTarget = observer.GetComponent<BeerTarget>();
            if (beerTarget == null) beerTarget = observer.gameObject.AddComponent<BeerTarget>();
            if (string.IsNullOrEmpty(beerTarget.beerId)) beerTarget.beerId = (observer.TargetName ?? "").ToLower();

            // Grootte van het etiket meten via de preview in de editor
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

            if (testDatabase.GetBeer(beerTarget.beerId) == null) unknown += "\n- " + beerTarget.beerId;
            linked++;
        }
        Object.DestroyImmediate(testDatabase.gameObject);

        if (linked > 0)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }

        string message = linked + " target(s) gekoppeld.";
        if (unknown.Length > 0)
            message += "\n\nDeze target-namen zijn geen bier-id (geef het target dezelfde naam als het id in Firestore, bv. duvel):" + unknown;
        if (linked == 0)
            message = "Nog geen Image Targets in de scene.\nVoeg ze toe via GameObject > Vuforia Engine > Image Target en kies daarna dit menu opnieuw.";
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
}
