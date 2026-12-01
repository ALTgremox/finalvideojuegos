using UnityEngine;

/// <summary>
/// P2/P3 - NPC que habla. Su AudioSource es 3D con Rolloff LINEAL (Min 1 m, Max 15 m).
/// Está enrutado al grupo "Voces" del Mixer, que activa el Ducking de la música.
/// Tecla: E = empezar/dejar de hablar.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class NPCHablante : MonoBehaviour
{
    public KeyCode tecla = KeyCode.E;
    AudioSource src;
    Vector3 escalaBase;

    public bool Hablando => src != null && src.isPlaying;

    void Awake()
    {
        src = GetComponent<AudioSource>();
        escalaBase = transform.localScale;
    }

    void Update()
    {
        if (Input.GetKeyDown(tecla))
        {
            if (src.isPlaying) src.Stop(); else src.Play();
        }

        // Pequeña animación para que se vea quién está hablando
        float s = Hablando ? 1f + 0.04f * Mathf.Sin(Time.time * 18f) : 1f;
        transform.localScale = new Vector3(escalaBase.x, escalaBase.y * s, escalaBase.z);
    }
}
