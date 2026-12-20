using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Extra: het vangspel. Naast het echte flesje huppelt een 3D-flesje heen en weer
/// (sinus en cosinus, zoals de vissen en de duikboot in Sea World). Veeg omhoog om een bierdop te gooien.
/// Raak je het flesje (Vector3.Distance, zoals CheckDistanceDinos in Dino Battle), dan is het bier gevangen.
/// </summary>
public class CatchGame : MonoBehaviour
{
    [Header("Spel")]
    public int caps = 3;
    public float flightTime = 0.55f;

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
    private Vector3 baseLocal;           // middelpunt van de huppelbaan, lokaal t.o.v. het target
    private float speed;
    private float startTime;
    private bool capFlying;
    private bool finished;

    private Vector2 pressPosition;
    private bool pressing;

    private UserDataManager userData;
    private AppUI appUI;
    private SoundEffects sounds;

    void Start()
    {
        userData = FindFirstObjectByType<UserDataManager>();
        appUI = FindFirstObjectByType<AppUI>();
        sounds = FindFirstObjectByType<SoundEffects>();
        if (bottleMaterial != null) BottleBuilder.BaseMaterial = bottleMaterial;
    }

    // Wereldhoogte van het flesje waarmee we alles schalen
    private float H { get { return target != null ? target.WorldHeight : 0.2f; } }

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

        // Startpunt: op de tafel net vóór het echte flesje (richting camera), zodat het op een
        // smal gsm-scherm (portret) altijd in beeld blijft als het heen en weer huppelt
        Transform cam = Camera.main.transform;
        Vector3 toCamera = Vector3.ProjectOnPlane(cam.position - target.WorldBottom, target.WorldUp).normalized;
        Vector3 basePos = target.WorldBottom + toCamera * (target.WorldWidth * 0.5f + H * 0.35f);
        baseLocal = target.transform.InverseTransformPoint(basePos);

        // 3D-flesje als kind van het target, zodat het meebeweegt met het echte flesje
        float parentScale = Mathf.Max(0.0001f, target.transform.lossyScale.x);
        GameObject holder = new GameObject("CatchBottle");
        holder.transform.SetParent(target.transform, false);
        holder.transform.position = basePos;
        bottle = holder;
        Color glass = new Color(0.30f, 0.16f, 0.06f);
        BottleBuilder.Build(holder.transform, glass, beer.GetColor(), H * 0.75f / parentScale);

        CreateCap();
        CreateConfetti();

        if (appUI != null) appUI.ShowCatchHud(beer, CapsLeft, "Veeg omhoog om de dop naar het flesje te gooien!");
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
            if (scanManager != null && target != null && target.IsTracked) scanManager.OnBeerFound(target);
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

    // Het flesje huppelt (|sin|) en schuift heen en weer (sin), steeds sneller na elke misser.
    private void MoveBottle()
    {
        if (finished) return;
        float t = (Time.time - startTime) * speed;
        Transform cam = Camera.main.transform;
        Vector3 up = target.WorldUp;
        Vector3 right = Vector3.ProjectOnPlane(cam.right, up).normalized;

        Vector3 basePos = target.transform.TransformPoint(baseLocal);
        float side = Mathf.Sin(t * 1.4f) * H * 0.4f;
        float hop = Mathf.Abs(Mathf.Sin(t * 4.5f)) * H * 0.22f;
        bottle.transform.position = basePos + right * side + up * hop;

        // Een beetje kantelen in de richting waarin het beweegt (cosinus = helling van de sinus)
        float tilt = Mathf.Cos(t * 1.4f) * 12f;
        Vector3 forward = Vector3.ProjectOnPlane(cam.position - basePos, up).normalized;
        if (forward == Vector3.zero) forward = Vector3.ProjectOnPlane(target.transform.forward, up).normalized;
        bottle.transform.rotation = Quaternion.AngleAxis(tilt, forward) * Quaternion.LookRotation(forward, up);
    }

    private Vector3 BottleCenter
    {
        get { return bottle.transform.position + target.WorldUp * (H * 0.75f * 0.45f); }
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
        visual.transform.localRotation = Quaternion.Euler(70, 0, 0);
        HoldCapInFrontOfCamera();
    }

    // De dop ligt onderaan in beeld, klaar om te gooien
    private void HoldCapInFrontOfCamera()
    {
        if (cap == null) return;
        Transform cam = Camera.main.transform;
        float d = Mathf.Max(DistanceToBottle * 0.35f, 0.05f);
        cap.transform.position = cam.position + cam.forward * d - cam.up * (d * 0.45f);
        cap.transform.rotation = cam.rotation;
        // Dop even groot laten lijken als een echte dop naast het flesje
        cap.transform.localScale = Vector3.one * (H * 0.16f * d / DistanceToBottle);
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
        float arc = H * 0.5f;

        bool hit = false;
        float time = 0;
        while (time < flightTime)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / flightTime);
            // Parabool: rechte lijn + boogje 4·t·(1-t)
            Vector3 pos = Vector3.Lerp(start, end, t) + up * (4 * t * (1 - t) * arc);
            cap.transform.position = pos;
            cap.transform.localScale = Vector3.Lerp(startScale, Vector3.one * (H * 0.16f), t);
            cap.transform.Rotate(0, 0, 900 * Time.deltaTime, Space.Self);

            // Raak? (afstand tussen dop en flesje)
            if (t > 0.6f && Vector3.Distance(pos, BottleCenter) < H * 0.32f)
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
        Vector3 down = -target.WorldUp;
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
        if (appUI != null) appUI.ShowCatchHud(beer, CapsLeft, "Mis! Nog " + CapsLeft + (CapsLeft == 1 ? " dop." : " doppen."));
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
            bottle.transform.Rotate(target.WorldUp, 720 * Time.deltaTime, Space.World);
            yield return null;
        }
        bottle.SetActive(false);

        if (sounds != null) sounds.Play(sounds.caught);
        bool isNew = !userData.IsCaught(beer.id);
        userData.AddCaught(beer.id);
        if (appUI != null) appUI.OnBeerCaught(beer, isNew);

        yield return new WaitForSeconds(0.2f);
        IsPlaying = false;
        StopGame(false);
    }

    private IEnumerator Escaped()
    {
        finished = true;
        if (sounds != null) sounds.Play(sounds.escaped);

        // Flesje huppelt weg
        Vector3 away = Vector3.ProjectOnPlane(Camera.main.transform.right, target.WorldUp).normalized;
        float time = 0;
        while (time < 1f && bottle != null)
        {
            time += Time.deltaTime;
            bottle.transform.position += away * H * 3f * Time.deltaTime
                + target.WorldUp * Mathf.Cos(time * 18f) * H * 0.04f;
            yield return null;
        }

        if (appUI != null) appUI.OnBeerEscaped(beer);
        IsPlaying = false;
        StopGame(false);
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
        main.startColor = new ParticleSystem.MinMaxGradient(UIKit.Accent, beer.GetColor());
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
