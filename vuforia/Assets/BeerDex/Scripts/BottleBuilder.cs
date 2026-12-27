using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bouwt een 3D-bierflesje en een bierdop.
/// Het flesje is een "gedraaide" mesh: een profiel (straal per hoogte) dat rond de y-as loopt.
/// Staat er een foto van het etiket in Resources/Labels/{beerId}, dan komt die op het flesje.
/// De onderkant ligt op y = 0, de voorkant van het etiket kijkt naar +z.
/// </summary>
public static class BottleBuilder
{
    public static Material BaseMaterial;

    private const int Segments = 40;

    // Zelfde kleuren als de rand rond de etiketfoto's, zodat je geen overgang ziet
    private static readonly Color32 BrownGlass = new Color32(77, 41, 15, 255);
    private static readonly Color32 GreenGlass = new Color32(20, 82, 34, 255);

    // Profiel van een flesje van 25-33 cl: (straal, hoogte) als deel van de totale hoogte
    private static readonly Vector2[] Profile =
    {
        new Vector2(0.000f, 0.000f), new Vector2(0.095f, 0.000f), new Vector2(0.112f, 0.012f),
        new Vector2(0.118f, 0.035f), new Vector2(0.118f, 0.500f), new Vector2(0.114f, 0.535f),
        new Vector2(0.102f, 0.570f), new Vector2(0.086f, 0.605f), new Vector2(0.077f, 0.640f),
        new Vector2(0.073f, 0.690f), new Vector2(0.060f, 0.890f), new Vector2(0.060f, 0.905f),
        new Vector2(0.066f, 0.912f), new Vector2(0.066f, 0.940f), new Vector2(0.056f, 0.950f),
        new Vector2(0.056f, 0.970f), new Vector2(0.000f, 0.970f)
    };

    public static GameObject Build(Transform parent, string beerId, Color labelColor, float height)
    {
        GameObject bottle = new GameObject("Bottle");
        bottle.transform.SetParent(parent, false);

        Color glass = beerId == "stella_artois" ? GreenGlass : BrownGlass;
        Part(bottle.transform, "Glass", Lathe(Profile, height, 360f), glass, null, 0.85f);

        Texture2D front = Resources.Load<Texture2D>("Labels/" + beerId);
        Texture2D neck = Resources.Load<Texture2D>("Labels/" + beerId + "_hals");
        if (front != null)
        {
            // De foto toont het etiket van -78 tot +78 graden
            Part(bottle.transform, "Label", Lathe(Ring(0.085f, 0.400f), height, 156f), Color.white, front, 0.35f);
            if (neck != null)
                Part(bottle.transform, "NeckLabel", Lathe(Ring(0.715f, 0.885f), height, 132f), Color.white, neck, 0.35f);
        }
        else
        {
            // Geen foto: effen etiketten in de kleur van het bier
            Part(bottle.transform, "Label", Lathe(Ring(0.120f, 0.400f), height, 360f), labelColor, null, 0.2f);
            Part(bottle.transform, "NeckLabel", Lathe(Ring(0.740f, 0.840f), height, 360f), labelColor, null, 0.2f);
        }

        BuildCap(bottle.transform, new Vector3(0, 0.975f * height, 0), 0.136f * height);
        return bottle;
    }

    // Stukje van het profiel, net iets dikker dan het glas (voor een etiket)
    private static Vector2[] Ring(float bottom, float top)
    {
        const float extra = 0.0012f;
        return new Vector2[]
        {
            new Vector2(RadiusAt(bottom) + extra, bottom),
            new Vector2(RadiusAt(top) + extra, top)
        };
    }

    private static float RadiusAt(float y)
    {
        for (int i = 2; i < Profile.Length; i++)
        {
            if (y > Profile[i].y) continue;
            return Mathf.Lerp(Profile[i - 1].x, Profile[i].x, Mathf.InverseLerp(Profile[i - 1].y, Profile[i].y, y));
        }
        return Profile[2].x;
    }

    // Draait een profiel rond de y-as, over 'degrees' graden met het midden op +z.
    private static Mesh Lathe(Vector2[] profile, float height, float degrees)
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        float yMin = profile[0].y, yMax = profile[profile.Length - 1].y;

        for (int p = 0; p < profile.Length; p++)
        {
            Vector2 before = profile[Mathf.Max(0, p - 1)], after = profile[Mathf.Min(profile.Length - 1, p + 1)];
            Vector2 slope = (after - before).normalized;   // de normaal staat loodrecht op het profiel
            for (int s = 0; s <= Segments; s++)
            {
                float u = (float)s / Segments;
                float angle = (0.5f - u) * degrees * Mathf.Deg2Rad;
                Vector3 outward = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                vertices.Add((outward * profile[p].x + Vector3.up * profile[p].y) * height);
                normals.Add((outward * slope.y - Vector3.up * slope.x).normalized);
                uvs.Add(new Vector2(u, Mathf.InverseLerp(yMin, yMax, profile[p].y)));
            }
        }

        int row = Segments + 1;
        for (int p = 0; p < profile.Length - 1; p++)
        {
            for (int s = 0; s < Segments; s++)
            {
                int a = p * row + s;
                triangles.AddRange(new int[] { a, a + row, a + 1, a + 1, a + row, a + row + 1 });
            }
        }

        Mesh mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        return mesh;
    }

    // Kroonkurk: platte gouden dop met een rand
    public static GameObject BuildCap(Transform parent, Vector3 localPosition, float diameter)
    {
        GameObject cap = new GameObject("Cap");
        cap.transform.SetParent(parent, false);
        cap.transform.localPosition = localPosition;
        Color gold = new Color(0.95f, 0.72f, 0.15f);
        Vector2[] top =
        {
            new Vector2(0.56f, -0.14f), new Vector2(0.55f, -0.02f), new Vector2(0.50f, 0.08f),
            new Vector2(0.42f, 0.12f), new Vector2(0.00f, 0.13f)
        };
        Part(cap.transform, "Top", Lathe(top, diameter, 360f), gold, null, 0.7f);
        // Onderkant: hetzelfde schijfje, ondersteboven
        Vector2[] disc = { new Vector2(0.56f, 0.14f), new Vector2(0.00f, 0.10f) };
        GameObject under = Part(cap.transform, "Inside", Lathe(disc, diameter, 360f), gold * 0.7f, null, 0.4f);
        under.transform.localRotation = Quaternion.Euler(180, 0, 0);
        return cap;
    }

    private static GameObject Part(Transform parent, string name, Mesh mesh, Color color, Texture2D texture, float smoothness)
    {
        // Geen colliders: anders blokkeren ze de raycasts op het infokaartje
        GameObject part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        part.transform.SetParent(parent, false);
        part.GetComponent<MeshFilter>().sharedMesh = mesh;

        // Eigen kopie van het URP Lit-materiaal (BaseMaterial wordt in de scene ingesteld,
        // zodat de shader zeker mee in de build zit).
        Material mat = BaseMaterial != null
            ? new Material(BaseMaterial)
            : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = color;
        if (texture != null) mat.mainTexture = texture;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        part.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return part;
    }
}
