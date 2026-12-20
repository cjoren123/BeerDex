using UnityEngine;

/// <summary>
/// Alle geluiden van de app via een Audio Source (zoals de roar in Dino Battle).
/// De clips staan in Assets/BeerDex/Sounds en worden in de Inspector gekoppeld.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class SoundEffects : MonoBehaviour
{
    public AudioClip click;
    public AudioClip scan;
    public AudioClip throwCap;
    public AudioClip hit;
    public AudioClip caught;
    public AudioClip miss;
    public AudioClip escaped;

    private AudioSource audioSource;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
    }

    public void Play(AudioClip clip)
    {
        if (clip == null) return;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        audioSource.PlayOneShot(clip);
    }
}
