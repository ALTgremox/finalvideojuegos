using UnityEngine;

/// <summary>
/// P2 - Un auto que pasa frente al jugador para demostrar el efecto Doppler.
/// Unity calcula la velocidad de la fuente a partir de su movimiento, y con "Doppler Level"
/// sube el tono al acercarse y lo baja al alejarse.
/// Teclas: 2 = auto encendido/apagado, 3 = Doppler activado/desactivado (para comparar).
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class AutoDoppler : MonoBehaviour
{
    public Vector3 puntoA = new Vector3(-70f, 0.6f, 15f);
    public Vector3 puntoB = new Vector3(70f, 0.6f, 15f);
    [Tooltip("m/s (25 m/s = 90 km/h)")]
    public float velocidad = 25f;
    public float pausaEnExtremos = 1.5f;

    public KeyCode teclaActivar = KeyCode.Alpha2;
    public KeyCode teclaDoppler = KeyCode.Alpha3;

    AudioSource src;
    bool activo;
    bool haciaB = true;
    float pausa;
    float dopplerOriginal;

    public bool Activo => activo;
    public float VelocidadKmh => velocidad * 3.6f;

    void Awake()
    {
        src = GetComponent<AudioSource>();
        dopplerOriginal = src.dopplerLevel > 0f ? src.dopplerLevel : 1f;
        transform.position = puntoA;
    }

    void Update()
    {
        if (Input.GetKeyDown(teclaActivar))
        {
            activo = !activo;
            if (activo) src.Play(); else src.Stop();
        }
        if (Input.GetKeyDown(teclaDoppler))
            src.dopplerLevel = src.dopplerLevel > 0f ? 0f : dopplerOriginal;

        if (!activo) return;
        if (pausa > 0f) { pausa -= Time.deltaTime; return; }

        Vector3 destino = haciaB ? puntoB : puntoA;
        transform.position = Vector3.MoveTowards(transform.position, destino, velocidad * Time.deltaTime);
        Vector3 dir = destino - transform.position;
        if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir);

        if ((transform.position - destino).sqrMagnitude < 0.01f)
        {
            haciaB = !haciaB;
            pausa = pausaEnExtremos;
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawLine(puntoA, puntoB);
    }
}
