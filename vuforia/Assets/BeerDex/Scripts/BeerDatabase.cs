using System;
using System.Collections.Generic;
using UnityEngine;

// Eén bier zoals Flutter het doorstuurt (zelfde velden als het document beers/{beerId} in Firestore).
[Serializable]
public class Beer
{
    public string id;
    public string name;
    public string breweryId;
    public string breweryName;
    public string style;
    public float abv;
    public string color;      // kleur van het bier, bv. "#E8B93A"
    public int bitter;        // smaakprofiel: 0 - 5
    public int sweet;
    public int fruity;
    public int malty;
    public string servingTemp;
    public string glass;
    public string description;

    public Color GetColor()
    {
        Color c;
        return ColorUtility.TryParseHtmlString(color, out c) ? c : new Color(0.9f, 0.7f, 0.2f);
    }
}

[Serializable]
public class Brewery
{
    public string id;
    public string name;
    public string city;
    public int founded;
    public string website;
}

[Serializable]
public class BeerList
{
    public List<Brewery> breweries = new List<Brewery>();
    public List<Beer> beers = new List<Beer>();
}

/// <summary>
/// Houdt de bieren bij die Flutter in het bericht LoadBeers meestuurt, in een Dictionary
/// (net zoals de targets in TargetLocation). Unity leest Firestore zelf niet (workshop 3).
/// In de editor kan je testen met Resources/beers.json.
/// </summary>
public class BeerDatabase : MonoBehaviour
{
    private readonly Dictionary<string, Beer> beers = new Dictionary<string, Beer>();

    public int Count { get { return beers.Count; } }

    public void SetBeers(IEnumerable<Beer> list)
    {
        beers.Clear();
        foreach (Beer beer in list)
        {
            if (beer == null || string.IsNullOrEmpty(beer.id)) continue;
            beers[beer.id.ToLower()] = beer;
        }
    }

    public void Clear()
    {
        beers.Clear();
    }

    public Beer GetBeer(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        Beer beer;
        return beers.TryGetValue(id.ToLower(), out beer) ? beer : null;
    }

    public string GetBreweryName(Beer beer)
    {
        return string.IsNullOrEmpty(beer.breweryName) ? "Onbekende brouwerij" : beer.breweryName;
    }

    /// <summary>Alleen om te testen in de editor: leest Resources/beers.json (dezelfde data als de Firestore-seed).</summary>
    public void LoadEditorTestData()
    {
        TextAsset json = Resources.Load<TextAsset>("beers");
        if (json == null)
        {
            Debug.LogError("Resources/beers.json niet gevonden.");
            return;
        }
        BeerList list = JsonUtility.FromJson<BeerList>(json.text);
        Dictionary<string, string> breweryNames = new Dictionary<string, string>();
        foreach (Brewery brewery in list.breweries) breweryNames[brewery.id] = brewery.name;
        foreach (Beer beer in list.beers)
        {
            string name;
            if (string.IsNullOrEmpty(beer.breweryName) && breweryNames.TryGetValue(beer.breweryId ?? "", out name))
                beer.breweryName = name;
        }
        SetBeers(list.beers);
    }

    public List<Beer> GetAllBeers()
    {
        return new List<Beer>(beers.Values);
    }
}
