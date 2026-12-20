using System;
using System.Collections;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine.Networking;

/// <summary>
/// Schrijft naar Firestore via de REST-API (:commit), net als in workshop 3.
/// Het ID-token komt telkens vers van Flutter (getIdToken(true)) en wordt nooit gelogd.
/// </summary>
public static class FirestoreRest
{
    static string Root(string projectId)
    {
        return "projects/" + projectId + "/databases/(default)/documents";
    }

    // users/{uid}/beers/{beerId}: één veld (favorite, rating of caught) + updatedAt (en caughtAt bij vangen).
    public static JObject UserBeerWrite(string projectId, string uid, string beerId,
        string field, JObject value)
    {
        var transforms = new JArray {
            new JObject { ["fieldPath"] = "updatedAt", ["setToServerValue"] = "REQUEST_TIME" }
        };
        if (field == "caught")
            transforms.Add(new JObject { ["fieldPath"] = "caughtAt", ["setToServerValue"] = "REQUEST_TIME" });

        return new JObject {
            ["update"] = new JObject {
                ["name"] = Root(projectId) + "/users/" + uid + "/beers/" + beerId,
                ["fields"] = new JObject { [field] = value }
            },
            ["updateMask"] = new JObject { ["fieldPaths"] = new JArray(field) },
            ["updateTransforms"] = transforms
        };
    }

    // users/{uid}/scans/{scanId}: nieuw document met beerId + scannedAt.
    public static JObject ScanWrite(string projectId, string uid, string scanId, string beerId)
    {
        return new JObject {
            ["update"] = new JObject {
                ["name"] = Root(projectId) + "/users/" + uid + "/scans/" + scanId,
                ["fields"] = new JObject {
                    ["beerId"] = new JObject { ["stringValue"] = beerId }
                }
            },
            ["currentDocument"] = new JObject { ["exists"] = false },
            ["updateTransforms"] = new JArray {
                new JObject { ["fieldPath"] = "scannedAt", ["setToServerValue"] = "REQUEST_TIME" }
            }
        };
    }

    public static JObject Bool(bool value) { return new JObject { ["booleanValue"] = value }; }

    // Firestore REST verwacht een integer als tekst.
    public static JObject Int(int value) { return new JObject { ["integerValue"] = value.ToString() }; }

    public static IEnumerator Commit(string projectId, string idToken, JObject write,
        Action success, Action<string> failure)
    {
        var body = new JObject { ["writes"] = new JArray { write } };

        string url = "https://firestore.googleapis.com/v1/" + Root(projectId) + ":commit";
        using (var request = new UnityWebRequest(url, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body.ToString()));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = 20;
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + idToken);
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success) success();
            else failure("Opslaan mislukt (HTTP " + request.responseCode
                + "). Controleer je verbinding, login en de Firestore-regels.");
        }
    }
}
