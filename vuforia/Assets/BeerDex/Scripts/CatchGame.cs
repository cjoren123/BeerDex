using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Extra: het vangspel. Voor het echte flesje huppelt een 3D-flesje heen en weer
/// (sinus en cosinus, zoals de vissen en de duikboot in Sea World). Veeg omhoog om een bierdop te gooien.
/// Raak je het flesje (Vector3.Distance, zoals CheckDistanceDinos in Dino Battle), dan is het bier gevangen.
/// De knop "Vang dit bier!" op het AR-kaartje start het spel; het resultaat gaat via BeerDexBridge naar Firestore.
/// </summary>
public class CatchGame : MonoBehaviour
{
    [Header("Spel")]
    public int caps = 3;
    public float flightTime = 0.55f;
    [Tooltip("Hoogte van het 3D-flesje als deel van het scherm.")]
    [Range(0.2f, 0.6f)] public float bottleOnScreen = 0.42f;

    [Header("Materialen (ingevuld door de setup)")]
    public Material bottleMaterial;
    public Material particleMaterial;

    public bool IsPlaying { get; private set; }
    public int CapsLeft { get; private set; }

    private BeerTarget target;
    private Beer beer;
    private GameObject bottle;
    private GameObject cap;
    private ParticleSystem confetti;
    private float distance;              // afstand van de camera tot het 3D-flesje
    private float bottleHeight;          // hoogte van het 3D-flesje in wereldeenheden
    private Vector2 anchor;              // onderkant van het flesje op het scherm (0 = midden, 0.5 = rand)
    private float speed;
    private float startTime;
    private bool capFlying;
    private bool finished;

    private Vector2 pressPosition;
    private bool pressing;

    private BeerDexBridge bridge;
    private SoundEffects sounds;

    void Start()
    {
        bridge = GetComponent<BeerDexBridge>();
        sounds = FindFirstObjectByType<SoundEffects>();
        if (bottleMaterial != null) BottleBuilder.BaseMaterial = bottleMaterial;
    }

    // Hoogte van het 3D-flesje: daarmee schalen we de rest van het spel
    private float H { get { return bottleHeight; } }

    // Grootte van het beeld op de afstand van het flesje
    private Vector2 ViewSize
    {
        get
        {
            Matrix4x4 m = Camera.main.projectionMatrix;
            return new Vector2(2f * distance / m.m00, 2f * distance / m.m11);
        }
    }

    public void StartGame(BeerTarget target, Beer beer)
    {
        StopGame(false);
        if (target == null || beer == null) return;

        this.target = target;
        this.beer = beer;
        CapsLeft = caps;
        speed = 1.2f;
        finished = false;
        capFlying = false;
        pressing = false;
        IsPlaying = true;
        startTime = Time.time;

        target.HideCard();

        // Het flesje krijgt een vaste grootte op het scherm, zodat het altijd goed zichtbaar is,
        // hoe klein of hoe ver het echte flesje ook is.
        Transform cam = Camera.main.transform;
        distance = Mathf.Clamp(cam.InverseTransformPoint(target.WorldCenter).z, 0.15f, 2f);
        bottleHeight = ViewSize.y * bottleOnScreen;
        anchor = WantedAnchor();

        // Geen kind van het target, want dan zou Vuforia het verbergen telkens als het etiket even kwijt is.
        bottle = new GameObject("CatchBottle");
        BottleBuilder.Build(bottle.transform, beer.id, beer.GetColor(), bottleHeight);
        MoveBottle();

        CreateCap();
        CreateConfetti();

        if (bridge != null) bridge.CatchStarted(beer, CapsLeft);
    }

    public void StopGame(bool showCard)
    {
        if (bottle != null) Destroy(bottle);
        if (cap != null) Destroy(cap);
        if (confetti != null) Destroy(confetti.gameObject, 3f);
        bottle = null;
        cap = null;
        confetti = null;
        bool wasPlaying = IsPlaying;
        IsPlaying = false;

        if (wasPlaying && showCard)
        {
            ScanManager scanManager = FindFirstObjectByType<ScanManager>();
            if (scanManager != null) scanManager.ShowCardAgain();
        }
    }

    // ------------------------------------------------------------------ elke frame

    void Update()
    {
        if (!IsPlaying || bottle == null || target == null) return;

        MoveBottle();
        if (!capFlying && !finished)
        {
            HoldCapInFrontOfCamera();
            HandleSwipe();
        }
    }

    // Waar het flesje op het scherm hoort: bij het echte flesje, maar altijd volledig in beeld
    private Vector2 WantedAnchor()
    {
        Vector3 local = Camera.main.transform.InverseTransformPoint(target.WorldBottom);
        if (local.z < 0.02f) return anchor;
        Matrix4x4 m = Camera.main.projectionMatrix;
        Vector2 screen = new Vector2(local.x / local.z * m.m00, local.y / local.z * m.m11) * 0.5f;
        return new Vector2(Mathf.Clamp(screen.x, -0.12f, 0.12f), Mathf.Clamp(screen.y, -0.22f, -0.05f));
    }

    // Het flesje huppelt (|sin|) en schuift heen en weer (sin), steeds sneller na elke misser.
    private void MoveBottle()
    {
        if (finished) return;
        float t = (Time.time - startTime) * speed;
        Transform cam = Camera.main.transform;

        // Het echte flesje rustig volgen (trillingen van de tracking wegfilteren)
        if (target.IsTracked) anchor = Vector2.Lerp(anchor, WantedAnchor(), 1f - Mathf.Exp(-2f * Time.deltaTime));

        Vector2 view = ViewSize;
        float side = Mathf.Sin(t * 1.4f) * 0.26f;
        float hop = Mathf.Abs(Mathf.Sin(t * 4.5f)) * 0.08f;
        bottle.transform.position = cam.TransformPoint(new Vector3((anchor.x + side) * view.x, (anchor.y + hop) * view.y, distance));

        // Een beetje kantelen in de richting waarin het beweegt (cosinus = helling van de sinus)
        float tilt = Mathf.Cos(t * 1.4f) * 12f;
        bottle.transform.rotation = Quaternion.AngleAxis(tilt, -cam.forward) * Quaternion.LookRotation(-cam.forward, cam.up);
    }

    private Vector3 BottleCenter
    {
        get { return bottle.transform.position + Camera.main.transform.up * (H * 0.45f); }
    }

    private float DistanceToBottle
    {
        get { return Vector3.Distance(Camera.main.transform.position, BottleCenter); }
    }

    // ------------------------------------------------------------------ de bierdop

    private void CreateCap()
    {
        cap = new GameObject("ThrowCap");
        GameObject visual = BottleBuilder.BuildCap(cap.transform, Vector3.zero, 1f);
        visual.transform.localRotation = Quaternion.Euler(-70, 0, 0);   // bovenkant naar de camera
        HoldCapInFrontOfCamera();
    }

    // De dop ligt onderaan in beeld, klaar om te gooien
    private void HoldCapInFrontOfCamera()
    {
        if (cap == null) return;
        Transform cam = Camera.main.transform;
        float d = Mathf.Max(DistanceToBottle * 0.35f, 0.05f);
        float viewHeight = 2f * d / Camera.main.projectionMatrix.m11;
        cap.transform.position = cam.position + cam.forward * d - cam.up * (viewHeight * 0.38f);
        cap.transform.rotation = cam.rotation;
        cap.transform.localScale = Vector3.one * (viewHeight * 0.09f);   // groot genoeg om vast te pakken
        cap.SetActive(true);
    }

    private void HandleSwipe()
    {
        if (Pointer.current == null) return;

        if (Pointer.current.press.wasPressedThisFrame)
        {
            pressing = !(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject());
            pressPosition = Pointer.current.position.ReadValue();
        }

        if (pressing && Pointer.current.press.wasReleasedThisFrame)
        {
            pressing = false;
            Vector2 release = Pointer.current.position.ReadValue();
            Vector2 swipe = release - pressPosition;
            if (swipe.y > Screen.height * 0.05f)
            {
                // Mik op het punt waar de veegbeweging naartoe wijst
                Vector2 aim = release + swipe * 0.6f;
                aim.x = Mathf.Clamp(aim.x, 0, Screen.width);
                aim.y = Mathf.Clamp(aim.y, 0, Screen.height);
                StartCoroutine(ThrowCap(aim));
            }
        }
    }

    private IEnumerator ThrowCap(Vector2 aimScreen)
    {
        capFlying = true;
        if (sounds != null) sounds.Play(sounds.throwCap);

        Camera cam = Camera.main;
        Vector3 start = cap.transform.position;
        Vector3 startScale = cap.transform.localScale;
        Ray ray = cam.ScreenPointToRay(aimScreen);
        Vector3 end = ray.GetPoint(DistanceToBottle);
        Vector3 up = cam.transform.up;
        float arc = H * 0.3f;

        bool hit = false;
        float time = 0;
        while (time < flightTime)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / flightTime);
            // Parabool: rechte lijn + boogje 4·t·(1-t)
            Vector3 pos = Vector3.Lerp(start, end, t) + up * (4 * t * (1 - t) * arc);
            cap.transform.position = pos;
            cap.transform.localScale = Vector3.Lerp(startScale, Vector3.one * (H * 0.14f), t);
            cap.transform.Rotate(0, 0, 900 * Time.deltaTime, Space.Self);

            // Raak? (afstand tussen dop en flesje)
            if (t > 0.6f && Vector3.Distance(pos, BottleCenter) < H * 0.4f)
            {
                hit = true;
                break;
            }
            yield return null;
        }

        if (hit)
        {
            StartCoroutine(Caught());
        }
        else
        {
            yield return StartCoroutine(Missed());
        }
    }

    private IEnumerator Missed()
    {
        CapsLeft--;
        if (sounds != null) sounds.Play(sounds.miss);

        // Dop valt naar beneden
        Vector3 down = -Camera.main.transform.up;
        float time = 0;
        while (time < 0.5f && cap != null)
        {
            time += Time.deltaTime;
            cap.transform.position += down * (H * 2f * time) * Time.deltaTime * 4;
            yield return null;
        }

        if (CapsLeft <= 0)
        {
            yield return StartCoroutine(Escaped());
            yield break;
        }

        speed += 0.35f;   // moeilijker na elke misser
        capFlying = false;
        if (bridge != null) bridge.Status("Mis! Nog " + CapsLeft + (CapsLeft == 1 ? " dop." : " doppen."));
    }

    private IEnumerator Caught()
    {
        finished = true;
        if (sounds != null) sounds.Play(sounds.hit);
        cap.SetActive(false);

        // Flesje wordt kleiner en draait rond, met confetti (Particle System, zoals in Sea World)
        confetti.transform.position = BottleCenter;
        confetti.Play();

        Vector3 startScale = bottle.transform.localScale;
        float time = 0;
        while (time < 0.8f)
        {
            time += Time.deltaTime;
            float t = time / 0.8f;
            bottle.transform.localScale = startScale * (1 - t * t);
            bottle.transform.Rotate(Camera.main.transform.up, 720 * Time.deltaTime, Space.World);
            yield return null;
        }
        bottle.SetActive(false);

        if (sounds != null) sounds.Play(sounds.caught);
        if (bridge != null)
        {
            if (!bridge.IsCaught(beer.id)) bridge.AddCaught(beer.id);
            bridge.CatchEnded(beer, true);
        }

        yield return new WaitForSeconds(0.2f);
        StopGame(true);   // kaartje opnieuw tonen (nu met "Gevangen!")
    }

    private IEnumerator Escaped()
    {
        finished = true;
        if (sounds != null) sounds.Play(sounds.escaped);

        // Flesje huppelt weg
        Transform cam = Camera.main.transform;
        float time = 0;
        while (time < 1f && bottle != null)
        {
            time += Time.deltaTime;
            bottle.transform.position += cam.right * H * 2f * Time.deltaTime
                + cam.up * Mathf.Cos(time * 18f) * H * 0.6f * Time.deltaTime;
            yield return null;
        }

        if (bridge != null) bridge.CatchEnded(beer, false);
        StopGame(true);   // kaartje opnieuw tonen
    }

    // ------------------------------------------------------------------ confetti

    private void CreateConfetti()
    {
        GameObject go = new GameObject("Confetti");
        go.transform.SetParent(transform, false);
        confetti = go.AddComponent<ParticleSystem>();
        confetti.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        float h = H;
        ParticleSystem.MainModule main = confetti.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(h * 1.5f, h * 3.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(h * 0.03f, h * 0.07f);
        main.gravityModifier = 0;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new ParticleSystem.MinMaxGradient(UIKit.Yellow, beer.GetColor());
        main.maxParticles = 200;

        ParticleSystem.EmissionModule emission = confetti.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0, 120) });

        ParticleSystem.ShapeModule shape = confetti.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = h * 0.1f;

        // Zwaartekracht geschaald op de grootte van het flesje
        ParticleSystem.ForceOverLifetimeModule force = confetti.forceOverLifetime;
        force.enabled = true;
        force.space = ParticleSystemSimulationSpace.World;
        force.x = new ParticleSystem.MinMaxCurve(0);
        force.y = new ParticleSystem.MinMaxCurve(-h * 6f);
        force.z = new ParticleSystem.MinMaxCurve(0);

        ParticleSystem.SizeOverLifetimeModule size = confetti.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        if (particleMaterial != null) renderer.sharedMaterial = particleMaterial;
    }
}
