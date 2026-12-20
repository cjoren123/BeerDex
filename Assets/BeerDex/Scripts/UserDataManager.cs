using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

[Serializable]
public class Account
{
    public string username;
    public string passwordHash;   // nooit het wachtwoord zelf bewaren
    public string birthDate;      // "dd/mm/jjjj"
}

[Serializable]
public class AccountList
{
    public List<Account> accounts = new List<Account>();
}

[Serializable]
public class CaughtBeer
{
    public string beerId;
    public string date;
}

[Serializable]
public class ScanEntry
{
    public string beerId;
    public string date;
}

[Serializable]
public class BeerRating
{
    public string beerId;
    public bool favorite;
    public int score;        // 0 = nog geen score, anders 1 - 5
    public string note;
}

// Alles wat we per gebruiker bijhouden (verzameling, scangeschiedenis, favorieten en scores).
[Serializable]
public class UserProfile
{
    public string username;
    public string birthDate;
    public List<CaughtBeer> caught = new List<CaughtBeer>();
    public List<ScanEntry> scans = new List<ScanEntry>();
    public List<BeerRating> ratings = new List<BeerRating>();
}

/// <summary>
/// Login, registratie en alle gebruikersdata.
/// Alles wordt als JSON (JsonUtility) bewaard in Application.persistentDataPath op de gsm,
/// de laatst ingelogde gebruiker onthouden we met PlayerPrefs.
/// </summary>
public class UserDataManager : MonoBehaviour
{
    public const int MinimumAge = 16;

    public UserProfile Profile { get; private set; }
    public bool IsLoggedIn { get { return Profile != null; } }

    // Wordt opgeroepen telkens er iets verandert (favoriet, score, gevangen, ...), zodat de UI kan updaten.
    public event Action OnChanged;

    private AccountList accountList = new AccountList();

    private string AccountsPath { get { return Path.Combine(Application.persistentDataPath, "accounts.json"); } }
    private string ProfilePath(string username) { return Path.Combine(Application.persistentDataPath, "profile_" + username.ToLower() + ".json"); }

    void Awake()
    {
        if (File.Exists(AccountsPath))
        {
            accountList = JsonUtility.FromJson<AccountList>(File.ReadAllText(AccountsPath));
        }
    }

    // ------------------------------------------------------------------ login / registratie

    /// <returns>null als het gelukt is, anders de foutmelding.</returns>
    public string Register(string username, string password, string birthDate)
    {
        username = username.Trim();
        if (username.Length < 3) return "Kies een gebruikersnaam van minstens 3 tekens.";
        if (password.Length < 4) return "Kies een wachtwoord van minstens 4 tekens.";
        if (FindAccount(username) != null) return "Die gebruikersnaam bestaat al.";

        DateTime birth;
        if (!TryParseDate(birthDate, out birth)) return "Vul je geboortedatum in als dd/mm/jjjj.";
        if (GetAge(birth) < MinimumAge) return "BeerDex is enkel voor wie " + MinimumAge + " jaar of ouder is.";

        Account account = new Account();
        account.username = username;
        account.passwordHash = Hash(username.ToLower() + ":" + password);
        account.birthDate = birth.ToString("dd/MM/yyyy");
        accountList.accounts.Add(account);
        File.WriteAllText(AccountsPath, JsonUtility.ToJson(accountList, true));

        UserProfile profile = new UserProfile();
        profile.username = username;
        profile.birthDate = account.birthDate;
        Profile = profile;
        Save();
        PlayerPrefs.SetString("lastUser", username);
        return null;
    }

    public string Login(string username, string password)
    {
        Account account = FindAccount(username.Trim());
        if (account == null || account.passwordHash != Hash(account.username.ToLower() + ":" + password))
        {
            return "Gebruikersnaam of wachtwoord klopt niet.";
        }
        LoadProfile(account);
        PlayerPrefs.SetString("lastUser", account.username);
        return null;
    }

    // Automatisch opnieuw inloggen bij het opstarten van de app.
    public bool TryAutoLogin()
    {
        string last = PlayerPrefs.GetString("lastUser", "");
        Account account = FindAccount(last);
        if (account == null) return false;
        LoadProfile(account);
        return true;
    }

    public void Logout()
    {
        Profile = null;
        PlayerPrefs.DeleteKey("lastUser");
    }

    public int GetUserAge()
    {
        DateTime birth;
        return Profile != null && TryParseDate(Profile.birthDate, out birth) ? GetAge(birth) : 0;
    }

    private Account FindAccount(string username)
    {
        foreach (Account account in accountList.accounts)
        {
            if (account.username.ToLower() == username.ToLower()) return account;
        }
        return null;
    }

    private void LoadProfile(Account account)
    {
        string path = ProfilePath(account.username);
        if (File.Exists(path))
        {
            Profile = JsonUtility.FromJson<UserProfile>(File.ReadAllText(path));
        }
        else
        {
            Profile = new UserProfile();
            Profile.username = account.username;
            Profile.birthDate = account.birthDate;
            Save();
        }
    }

    private void Save()
    {
        if (Profile == null) return;
        File.WriteAllText(ProfilePath(Profile.username), JsonUtility.ToJson(Profile, true));
        if (OnChanged != null) OnChanged();
    }

    // ------------------------------------------------------------------ verzameling en scans

    public bool IsCaught(string beerId)
    {
        if (Profile == null) return false;
        foreach (CaughtBeer c in Profile.caught)
        {
            if (c.beerId == beerId) return true;
        }
        return false;
    }

    public void AddCaught(string beerId)
    {
        if (Profile == null || IsCaught(beerId)) return;
        CaughtBeer caught = new CaughtBeer();
        caught.beerId = beerId;
        caught.date = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
        Profile.caught.Add(caught);
        Save();
    }

    public string GetCaughtDate(string beerId)
    {
        if (Profile == null) return null;
        foreach (CaughtBeer c in Profile.caught)
        {
            if (c.beerId == beerId) return c.date;
        }
        return null;
    }

    public void AddScan(string beerId)
    {
        if (Profile == null) return;
        ScanEntry scan = new ScanEntry();
        scan.beerId = beerId;
        scan.date = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
        Profile.scans.Add(scan);
        Save();
    }

    // De laatst gescande bieren, het nieuwste eerst en elk bier maar één keer.
    public List<ScanEntry> GetRecentScans(int max)
    {
        List<ScanEntry> result = new List<ScanEntry>();
        List<string> seen = new List<string>();
        if (Profile == null) return result;
        for (int i = Profile.scans.Count - 1; i >= 0 && result.Count < max; i--)
        {
            if (seen.Contains(Profile.scans[i].beerId)) continue;
            seen.Add(Profile.scans[i].beerId);
            result.Add(Profile.scans[i]);
        }
        return result;
    }

    // ------------------------------------------------------------------ favorieten en scores

    private BeerRating GetRating(string beerId, bool create)
    {
        if (Profile == null) return null;
        foreach (BeerRating r in Profile.ratings)
        {
            if (r.beerId == beerId) return r;
        }
        if (!create) return null;
        BeerRating rating = new BeerRating();
        rating.beerId = beerId;
        rating.note = "";
        Profile.ratings.Add(rating);
        return rating;
    }

    public bool IsFavorite(string beerId)
    {
        BeerRating r = GetRating(beerId, false);
        return r != null && r.favorite;
    }

    public void ToggleFavorite(string beerId)
    {
        BeerRating r = GetRating(beerId, true);
        if (r == null) return;
        r.favorite = !r.favorite;
        Save();
    }

    public int GetScore(string beerId)
    {
        BeerRating r = GetRating(beerId, false);
        return r != null ? r.score : 0;
    }

    public void SetScore(string beerId, int score)
    {
        BeerRating r = GetRating(beerId, true);
        if (r == null) return;
        r.score = Mathf.Clamp(score, 0, 5);
        Save();
    }

    public string GetNote(string beerId)
    {
        BeerRating r = GetRating(beerId, false);
        return r != null && r.note != null ? r.note : "";
    }

    public void SetNote(string beerId, string note)
    {
        BeerRating r = GetRating(beerId, true);
        if (r == null || r.note == note) return;
        r.note = note;
        Save();
    }

    public List<BeerRating> GetFavorites()
    {
        List<BeerRating> list = new List<BeerRating>();
        if (Profile == null) return list;
        foreach (BeerRating r in Profile.ratings) if (r.favorite) list.Add(r);
        return list;
    }

    public List<BeerRating> GetScored()
    {
        List<BeerRating> list = new List<BeerRating>();
        if (Profile == null) return list;
        foreach (BeerRating r in Profile.ratings) if (r.score > 0) list.Add(r);
        list.Sort((a, b) => b.score.CompareTo(a.score));
        return list;
    }

    // ------------------------------------------------------------------ hulpfuncties

    public static bool TryParseDate(string text, out DateTime date)
    {
        string[] formats = { "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy", "dd.MM.yyyy", "ddMMyyyy" };
        bool ok = DateTime.TryParseExact((text ?? "").Trim(), formats,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out date);
        return ok && date < DateTime.Today && date.Year > 1900;
    }

    public static int GetAge(DateTime birth)
    {
        DateTime today = DateTime.Today;
        int age = today.Year - birth.Year;
        if (birth.Date > today.AddYears(-age)) age--;
        return age;
    }

    private static string Hash(string text)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
            StringBuilder sb = new StringBuilder();
            foreach (byte b in bytes) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }
}
