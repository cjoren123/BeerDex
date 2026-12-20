using System;
using System.Collections.Generic;
using UnityEngine;

// Eén bier zoals het in Resources/beers.json staat.
[Serializable]
public class Beer
{
    public string id;
    public string name;
    public string breweryId;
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
    public string town;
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
/// Leest alle bieren en brouwerijen uit Resources/beers.json (met JsonUtility)
/// en bewaart ze in een Dictionary, net zoals de targets in TargetLocation (workshop 2).
/// </summary>
public class BeerDatabase : MonoBehaviour
{
    private Dictionary<string, Beer> beers = new Dictionary<string, Beer>();
    private Dictionary<string, Brewery> breweries = new Dictionary<string, Brewery>();
    private List<Beer> allBeers = new List<Beer>();

    void Awake()
    {
        Load();
    }

    private void Load()
    {
        if (allBeers.Count > 0) return;

        TextAsset json = Resources.Load<TextAsset>("beers");
        if (json == null)
        {
            Debug.LogError("Resources/beers.json niet gevonden.");
            return;
        }

        BeerList list = JsonUtility.FromJson<BeerList>(json.text);
        foreach (Brewery brewery in list.breweries)
        {
            breweries.Add(brewery.id, brewery);
        }
        foreach (Beer beer in list.beers)
        {
            beers.Add(beer.id, beer);
            allBeers.Add(beer);
        }
    }

    public List<Beer> GetAllBeers()
    {
        Load();
        return allBeers;
    }

    public Beer GetBeer(string id)
    {
        Load();
        if (string.IsNullOrEmpty(id)) return null;
        id = id.ToLower();
        return beers.ContainsKey(id) ? beers[id] : null;
    }

    public Brewery GetBrewery(string id)
    {
        Load();
        return id != null && breweries.ContainsKey(id) ? breweries[id] : null;
    }

    public string GetBreweryName(Beer beer)
    {
        Brewery brewery = GetBrewery(beer.breweryId);
        return brewery != null ? brewery.name : "Onbekende brouwerij";
    }

    // "Bier van de dag": elke dag een ander bier, voor iedereen hetzelfde.
    public Beer GetBeerOfTheDay()
    {
        Load();
        if (allBeers.Count == 0) return null;
        return allBeers[DateTime.Today.DayOfYear % allBeers.Count];
    }

    public List<string> GetAllStyles()
    {
        List<string> styles = new List<string>();
        foreach (Beer beer in GetAllBeers())
        {
            if (!styles.Contains(beer.style)) styles.Add(beer.style);
        }
        styles.Sort();
        return styles;
    }

    public List<Brewery> GetAllBreweries()
    {
        Load();
        List<Brewery> list = new List<Brewery>(breweries.Values);
        list.Sort((a, b) => a.name.CompareTo(b.name));
        return list;
    }
}
