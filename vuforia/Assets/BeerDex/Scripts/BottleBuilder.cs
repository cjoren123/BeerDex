using UnityEngine;

/// <summary>
/// Bouwt een 3D-bierflesje en een bierdop uit Unity-primitieven (cilinders en een bol).
/// De onderkant van het flesje ligt op y = 0, de hoogte is 'height' (in lokale eenheden van de parent).
/// </summary>
public static class BottleBuilder
{
    public static Material BaseMaterial;

    public static GameObject Build(Transform parent, Color glassColor, Color labelColor, float height)
    {
        GameObject bottle = new GameObject("Bottle");
        bottle.transform.SetParent(parent, false);

        float r = height * 0.16f;          // straal van het flesje
        float body = height * 0.58f;       // hoogte van het lichaam

        Part(bottle.transform, PrimitiveType.Cylinder, "Body", glassColor,
            new Vector3(0, body / 2, 0), new Vector3(r * 2, body / 2, r * 2), 0.85f);
        Part(bottle.transform, PrimitiveType.Sphere, "Shoulder", glassColor,
            new Vector3(0, body, 0), new Vector3(r * 2, r * 1.6f, r * 2), 0.85f);
        Part(bottle.transform, PrimitiveType.Cylinder, "Neck", glassColor,
            new Vector3(0, body + height * 0.17f, 0), new Vector3(r * 0.85f, height * 0.13f, r * 0.85f), 0.85f);
        Part(bottle.transform, PrimitiveType.Cylinder, "Label", labelColor,
            new Vector3(0, body * 0.48f, 0), new Vector3(r * 2.04f, body * 0.26f, r * 2.04f), 0.2f);
        Part(bottle.transform, PrimitiveType.Cylinder, "NeckLabel", labelColor,
            new Vector3(0, body + height * 0.2f, 0), new Vector3(r * 0.9f, height * 0.035f, r * 0.9f), 0.2f);
        BuildCap(bottle.transform, new Vector3(0, body + height * 0.31f, 0), r * 0.95f);
        return bottle;
    }

    // Kroonkurk: platte gouden cilinder met een rand
    public static GameObject BuildCap(Transform parent, Vector3 localPosition, float diameter)
    {
        GameObject cap = new GameObject("Cap");
        cap.transform.SetParent(parent, false);
        cap.transform.localPosition = localPosition;
        Color gold = new Color(0.95f, 0.72f, 0.15f);
        Part(cap.transform, PrimitiveType.Cylinder, "Top", gold,
            Vector3.zero, new Vector3(diameter, diameter * 0.12f, diameter), 0.9f);
        Part(cap.transform, PrimitiveType.Cylinder, "Rim", gold * 0.8f,
            new Vector3(0, -diameter * 0.08f, 0), new Vector3(diameter * 1.12f, diameter * 0.06f, diameter * 1.12f), 0.9f);
        return cap;
    }

    private static GameObject Part(Transform parent, PrimitiveType type, string name, Color color,
        Vector3 localPosition, Vector3 localScale, float smoothness)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        // Geen colliders: anders blokkeren ze de raycasts op het infokaartje
        Collider col = part.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);

        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;

        Renderer renderer = part.GetComponent<Renderer>();
        // Eigen kopie van het URP Lit-materiaal (BaseMaterial wordt in de scene ingesteld,
        // zodat de shader zeker mee in de build zit).
        if (BaseMaterial != null) renderer.sharedMaterial = new Material(BaseMaterial);
        Material mat = renderer.material;
        mat.color = color;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        return part;
    }
}
