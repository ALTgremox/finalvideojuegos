using UnityEngine;

[RequireComponent(typeof(AudioSource), typeof(AudioLowPassFilter))]
public class OclusionAudio : MonoBehaviour
{
    public Transform listener;
    public LayerMask paredes;

    private AudioSource fuente;
    private AudioLowPassFilter filtro;
    private float volumenOriginal;
    private bool efectoActivo = true;

    void Start()
    {
        fuente = GetComponent<AudioSource>();
        filtro = GetComponent<AudioLowPassFilter>();
        volumenOriginal = fuente.volume;
        filtro.cutoffFrequency = 22000f;

        if (listener == null)
        {
            AudioListener encontrado = FindFirstObjectByType<AudioListener>();
            if (encontrado != null) listener = encontrado.transform;
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.O))
            efectoActivo = !efectoActivo;

        if (listener == null) return;

        bool hayPared = efectoActivo &&
            Physics.Linecast(
                transform.position,
                listener.position,
                paredes,
                QueryTriggerInteraction.Ignore
            );

        float volumenObjetivo = hayPared ? volumenOriginal * 0.3f : volumenOriginal;
        float corteObjetivo = hayPared ? 800f : 22000f;
        float suavidad = Mathf.Clamp01(8f * Time.deltaTime);

        fuente.volume = Mathf.Lerp(fuente.volume, volumenObjetivo, suavidad);
        filtro.cutoffFrequency =
            Mathf.Lerp(filtro.cutoffFrequency, corteObjetivo, suavidad);
    }
}