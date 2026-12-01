using UnityEngine;

/// <summary>
/// P2 - Mini demo: un AudioSource que gira alrededor del Listener.
/// Al girar se percibe la localización (ITD/ILD); al variar el radio se escucha la curva de Rolloff.
/// Teclas: 1 = encender/apagar, 4 = Spread 0/180, R = cambiar modo de Rolloff.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class OrbitaFuente : MonoBehaviour
{
    public Transform centro;               // Si queda vacío se usa el AudioListener
    public float velocidadGrados = 45f;

    [Header("Radio")]
    public bool variarRadio = true;
    public float radioFijo = 6f;
    public float radioMin = 1.5f;
    public float radioMax = 22f;
    public float periodoRadio = 14f;       // segundos para ir de cerca a lejos y volver

    [Header("Teclas")]
    public KeyCode teclaActivar = KeyCode.Alpha1;
    public KeyCode teclaSpread = KeyCode.Alpha4;
    public KeyCode teclaRolloff = KeyCode.R;

    AudioSource src;
    float angulo;
    float t;

    public float RadioActual { get; private set; }

    void Awake()
    {
        src = GetComponent<AudioSource>();
    }

    void Start()
    {
        if (centro == null)
        {
            var l = FindFirstObjectByType<AudioListener>();
            if (l != null) centro = l.transform;
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(teclaActivar))
        {
            if (src.isPlaying) src.Stop(); else { t = 0f; src.Play(); }
        }
        if (Input.GetKeyDown(teclaSpread))
            src.spread = src.spread < 1f ? 180f : 0f;
        if (Input.GetKeyDown(teclaRolloff))
            CambiarRolloff();

        if (!src.isPlaying || centro == null) return;

        t += Time.deltaTime;
        angulo += velocidadGrados * Time.deltaTime;
        RadioActual = variarRadio
            ? Mathf.Lerp(radioMin, radioMax, 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * t / periodoRadio))
            : radioFijo;

        float rad = angulo * Mathf.Deg2Rad;
        Vector3 c = centro.position;
        transform.position = new Vector3(c.x + Mathf.Cos(rad) * RadioActual, c.y, c.z + Mathf.Sin(rad) * RadioActual);
    }

    /// Logarithmic -> Linear -> Custom -> Logarithmic
    void CambiarRolloff()
    {
        switch (src.rolloffMode)
        {
            case AudioRolloffMode.Logarithmic:
                src.rolloffMode = AudioRolloffMode.Linear;
                break;
            case AudioRolloffMode.Linear:
                // Curva personalizada: el eje X está normalizado (0 = la fuente, 1 = Max Distance)
                var curva = new AnimationCurve(
                    new Keyframe(0f, 1f, 0f, 0f),
                    new Keyframe(0.3f, 0.9f),
                    new Keyframe(0.6f, 0.25f),
                    new Keyframe(1f, 0f, 0f, 0f));
                src.SetCustomCurve(AudioSourceCurveType.CustomRolloff, curva);
                src.rolloffMode = AudioRolloffMode.Custom;
                break;
            default:
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                break;
        }
    }

    void OnDrawGizmos()
    {
        if (centro == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, centro.position);
    }
}
