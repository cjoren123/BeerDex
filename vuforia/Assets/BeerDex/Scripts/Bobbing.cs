using UnityEngine;

/// <summary>
/// Laat een object zacht op en neer zweven met een sinus, net als FishBobbing in Sea World (workshop 3).
/// bobHeight is relatief: het wordt vermenigvuldigd met 'scale' zodat het werkt voor elke grootte van target.
/// </summary>
public class Bobbing : MonoBehaviour
{
    [Header("Bobbing Settings")]
    public float bobSpeed = 2f;
    public float bobHeight = 0.03f;
    public float scale = 1f;

    private float startY;
    private float randomOffset;

    void Start()
    {
        ResetStartY();
        randomOffset = Random.Range(0f, 10f);
    }

    // Opnieuw de beginhoogte bepalen, bv. nadat het object verplaatst is.
    public void ResetStartY()
    {
        startY = transform.localPosition.y;
    }

    void Update()
    {
        float timeVal = (Time.time + randomOffset) * bobSpeed;
        float wave = Mathf.Sin(timeVal);
        float newY = startY + wave * bobHeight * scale;
        transform.localPosition = new Vector3(transform.localPosition.x, newY, transform.localPosition.z);
    }
}
