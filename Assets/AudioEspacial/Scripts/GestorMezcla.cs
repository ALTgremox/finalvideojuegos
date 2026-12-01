using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// P3 - Control del Audio Mixer en tiempo de ejecución:
///  - Snapshots: Normal / Pausa / Cueva con TransitionTo().
///  - Parámetros expuestos: VolumenMaster (teclas + / -), VolumenMusica, NivelEnvioDucking.
///  - Ducking: por defecto lo hace el Mixer (Send -> Duck Volume). Con K se cambia a ducking por script.
/// </summary>
public class GestorMezcla : MonoBehaviour
{
    public static GestorMezcla Instancia { get; private set; }

    public AudioMixer mixer;
    public AudioMixerSnapshot snapshotNormal;
    public AudioMixerSnapshot snapshotPausa;
    public AudioMixerSnapshot snapshotCueva;
    public float tiempoTransicion = 0.6f;

    [Header("Teclas")]
    public KeyCode teclaPausa = KeyCode.P;
    public KeyCode teclaModoDucking = KeyCode.K;

    [Header("Ducking por script (alternativa al Duck Volume del Mixer)")]
    public NPCHablante npc;
    public float reduccionDuckingDb = -14f;
    public float velocidadDuckingDbPorSeg = 40f;

    // Nombres de los parámetros expuestos en el Mixer
    public const string PARAM_MASTER = "VolumenMaster";
    public const string PARAM_MUSICA = "VolumenMusica";
    public const string PARAM_ENVIO = "NivelEnvioDucking";

    bool pausado, enCueva, duckingPorScript;
    float volumenMasterDb = 0f;
    float volumenMusicaBaseDb = -6f;
    float volumenMusicaActualDb;

    public bool Pausado => pausado;
    public bool EnCueva => enCueva;
    public bool DuckingPorScript => duckingPorScript;
    public float VolumenMasterDb => volumenMasterDb;
    public string SnapshotActual { get; private set; } = "Normal";

    void Awake()
    {
        Instancia = this;
    }

    void Start()
    {
        if (mixer != null)
        {
            mixer.GetFloat(PARAM_MASTER, out volumenMasterDb);
            mixer.GetFloat(PARAM_MUSICA, out volumenMusicaBaseDb);
            volumenMusicaActualDb = volumenMusicaBaseDb;
        }
        Aplicar(0f);
    }

    void Update()
    {
        if (mixer == null) return;

        if (Input.GetKeyDown(teclaPausa))
        {
            pausado = !pausado;
            Aplicar(tiempoTransicion);
        }

        // Parámetro expuesto: volumen general en dB
        if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus) || Input.GetKeyDown(KeyCode.Plus))
            CambiarMaster(+3f);
        if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus))
            CambiarMaster(-3f);

        if (Input.GetKeyDown(teclaModoDucking))
        {
            duckingPorScript = !duckingPorScript;
            if (duckingPorScript)
            {
                mixer.SetFloat(PARAM_ENVIO, -80f);      // apaga el Send hacia el Duck Volume
                volumenMusicaActualDb = volumenMusicaBaseDb;
            }
            else
            {
                mixer.ClearFloat(PARAM_ENVIO);          // vuelve a lo que diga el Snapshot (0 dB)
                mixer.ClearFloat(PARAM_MUSICA);         // devuelve el volumen de música al Snapshot
            }
        }

        if (duckingPorScript)
        {
            float objetivo = (npc != null && npc.Hablando) ? volumenMusicaBaseDb + reduccionDuckingDb : volumenMusicaBaseDb;
            volumenMusicaActualDb = Mathf.MoveTowards(volumenMusicaActualDb, objetivo, velocidadDuckingDbPorSeg * Time.deltaTime);
            mixer.SetFloat(PARAM_MUSICA, volumenMusicaActualDb);
        }
    }

    void CambiarMaster(float deltaDb)
    {
        volumenMasterDb = Mathf.Clamp(volumenMasterDb + deltaDb, -80f, 10f);
        mixer.SetFloat(PARAM_MASTER, volumenMasterDb);
    }

    public void SetEnCueva(bool valor)
    {
        if (enCueva == valor) return;
        enCueva = valor;
        Aplicar(tiempoTransicion * 2f);
    }

    void Aplicar(float t)
    {
        AudioMixerSnapshot s = pausado ? snapshotPausa : (enCueva ? snapshotCueva : snapshotNormal);
        if (s == null) return;
        s.TransitionTo(t);
        SnapshotActual = s.name;
    }
}
