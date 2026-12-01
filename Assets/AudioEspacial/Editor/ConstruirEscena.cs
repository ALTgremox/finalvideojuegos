using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Menú "Audio Espacial → Construir todo (P2 + P3)".
/// Genera los clips, el Audio Mixer y la escena completa de la demo.
/// </summary>
public static class ConstruirEscena
{
    public const string RutaEscena = "Assets/AudioEspacial/Escenas/DemoAudioEspacial.unity";
    const string CarpetaMat = "Assets/AudioEspacial/Materiales";

    [MenuItem("Audio Espacial/Construir todo (P2 + P3)", priority = 0)]
    public static void ConstruirTodo()
    {
        if (!Application.isBatchMode &&
            System.IO.File.Exists(RutaEscena) &&
            !EditorUtility.DisplayDialog("Audio Espacial", "La escena ya existe. ¿Reconstruirla? (se pierden cambios hechos en ella)", "Reconstruir", "Cancelar"))
            return;

        GeneradorAudio.GenerarTodos();
        var mixer = CreadorMixer.CrearSiNoExiste();
        Construir(mixer);
    }

    static void Construir(AudioMixer mixer)
    {
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        AudioMixerGroup G(string n) => mixer != null ? mixer.FindMatchingGroups(n)[0] : null;
        AudioClip C(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{GeneradorAudio.Carpeta}/{n}.wav");

        // ---------------- Entorno ----------------
        var luz = new GameObject("Luz direccional").AddComponent<Light>();
        luz.type = LightType.Directional;
        luz.intensity = 1.1f;
        luz.shadows = LightShadows.Soft;
        luz.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientLight = new Color(0.35f, 0.38f, 0.45f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;

        var suelo = Prim(PrimitiveType.Plane, "Suelo", Vector3.zero, new Vector3(16f, 1f, 16f), Mat("Cesped", new Color(0.33f, 0.45f, 0.28f)));
        suelo.isStatic = true;

        // ---------------- Jugador + AudioListener ----------------
        var jugador = new GameObject("Jugador");
        jugador.transform.position = new Vector3(0f, 1f, 0f);
        var cc = jugador.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.35f;
        var cam = new GameObject("Camara (AudioListener)");
        cam.tag = "MainCamera";
        cam.transform.SetParent(jugador.transform, false);
        cam.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        cam.AddComponent<Camera>().nearClipPlane = 0.05f;
        cam.AddComponent<AudioListener>();   // el "oído" de la escena (solo uno por escena)

        var pasos = jugador.AddComponent<AudioSource>();
        pasos.playOnAwake = false;
        pasos.spatialBlend = 0f;           // 2D: los pasos los escuchamos "dentro de la cabeza"
        pasos.reverbZoneMix = 1f;          // ...pero sí reciben la reverb de la cueva
        pasos.volume = 0.6f;
        pasos.outputAudioMixerGroup = G("SFX");

        var fp = jugador.AddComponent<JugadorPrimeraPersona>();
        fp.camara = cam.transform;
        fp.fuentePasos = pasos;
        fp.clipPaso = C("paso");

        var observables = new List<AudioSource>();

        // ================= P2 =================
        var p2 = new GameObject("=== P2 · Audio 3D ===");

        // Mini demo: fuente que orbita al Listener
        var orb = Prim(PrimitiveType.Sphere, "P2_FuenteOrbital", new Vector3(6f, 1.6f, 0f), Vector3.one * 0.5f, Mat("Amarillo", new Color(1f, 0.85f, 0.2f)));
        Object.DestroyImmediate(orb.GetComponent<Collider>());
        orb.transform.SetParent(p2.transform, true);
        var srcOrb = Fuente3D(orb, C("pulso"), G("SFX"), AudioRolloffMode.Logarithmic, 1f, 25f, false);
        srcOrb.dopplerLevel = 0f;   // girando no queremos Doppler, solo localización y rolloff
        orb.AddComponent<OrbitaFuente>();
        observables.Add(srcOrb);

        // Carretera + auto con Doppler
        Prim(PrimitiveType.Cube, "P2_Carretera", new Vector3(0f, 0.01f, 15f), new Vector3(160f, 0.02f, 6f), Mat("Asfalto", new Color(0.15f, 0.15f, 0.17f))).transform.SetParent(p2.transform, true);
        var auto = Prim(PrimitiveType.Cube, "P2_Auto", new Vector3(-70f, 0.6f, 15f), new Vector3(2f, 1f, 4f), Mat("Rojo", new Color(0.8f, 0.1f, 0.1f)));
        Object.DestroyImmediate(auto.GetComponent<Collider>());
        auto.transform.SetParent(p2.transform, true);
        var cabina = Prim(PrimitiveType.Cube, "Cabina", Vector3.zero, Vector3.one, Mat("Vidrio", new Color(0.2f, 0.3f, 0.4f)));
        Object.DestroyImmediate(cabina.GetComponent<Collider>());
        cabina.transform.SetParent(auto.transform, false);
        cabina.transform.localPosition = new Vector3(0f, 0.8f, -0.1f);
        cabina.transform.localScale = new Vector3(0.9f, 0.6f, 0.5f);
        var srcAuto = Fuente3D(auto, C("motor"), G("SFX"), AudioRolloffMode.Logarithmic, 4f, 90f, false);
        srcAuto.dopplerLevel = 1f;
        srcAuto.spread = 30f;
        auto.AddComponent<AutoDoppler>();
        observables.Add(srcAuto);

        // NPC que habla: 3D con rolloff LINEAL
        var npc = Prim(PrimitiveType.Capsule, "P2_NPC", new Vector3(3f, 1f, 9f), Vector3.one, Mat("Azul", new Color(0.2f, 0.4f, 0.9f)));
        npc.transform.SetParent(p2.transform, true);
        npc.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
        var srcNpc = Fuente3D(npc, C("voz"), G("Voces"), AudioRolloffMode.Linear, 1f, 15f, false);
        var hablante = npc.AddComponent<NPCHablante>();
        observables.Add(srcNpc);

        // ================= P3 =================
        var p3 = new GameObject("=== P3 · Reverb y Mixer ===");

        // Cueva (detrás del jugador)
        var cueva = new GameObject("P3_Cueva");
        cueva.transform.SetParent(p3.transform, false);
        var roca = Mat("Roca", new Color(0.32f, 0.29f, 0.27f));
        void Pared(string n, Vector3 p, Vector3 s) => Prim(PrimitiveType.Cube, n, p, s, roca).transform.SetParent(cueva.transform, true);
        Pared("Pared izquierda", new Vector3(-6.5f, 3f, -40f), new Vector3(1f, 6f, 21f));
        Pared("Pared derecha", new Vector3(6.5f, 3f, -40f), new Vector3(1f, 6f, 21f));
        Pared("Fondo", new Vector3(0f, 3f, -50.5f), new Vector3(14f, 6f, 1f));
        Pared("Techo", new Vector3(0f, 6.5f, -40f), new Vector3(14f, 1f, 22f));
        Pared("Frente izq", new Vector3(-4.25f, 3f, -29.5f), new Vector3(3.5f, 6f, 1f));
        Pared("Frente der", new Vector3(4.25f, 3f, -29.5f), new Vector3(3.5f, 6f, 1f));
        Pared("Dintel", new Vector3(0f, 5f, -29.5f), new Vector3(5f, 2f, 1f));

        var antorcha = new GameObject("Luz cueva").AddComponent<Light>();
        antorcha.type = LightType.Point;
        antorcha.color = new Color(1f, 0.6f, 0.3f);
        antorcha.range = 16f;
        antorcha.intensity = 1.6f;
        antorcha.transform.position = new Vector3(0f, 4.5f, -42f);
        antorcha.transform.SetParent(cueva.transform, true);

        // Audio Reverb Zone: dentro de Min = reverb completa; entre Min y Max = transición; fuera de Max = nada
        var zona = new GameObject("P3_ReverbZone_Cueva");
        zona.transform.SetParent(p3.transform, false);
        zona.transform.position = new Vector3(0f, 2f, -42f);
        var rz = zona.AddComponent<AudioReverbZone>();
        rz.reverbPreset = AudioReverbPreset.Cave;
        rz.minDistance = 5f;
        rz.maxDistance = 12f;

        // Cambio de Snapshot al entrar en la cueva
        var zs = new GameObject("P3_ZonaSnapshot_Cueva").AddComponent<ZonaSnapshot>();
        zs.transform.SetParent(p3.transform, false);
        zs.transform.position = new Vector3(0f, 3f, -40f);
        zs.tamano = new Vector3(12f, 6f, 20f);

        // Goteo dentro de la cueva (sonido seco: la reverb le pone la cola)
        var gota = new GameObject("P3_Goteo");
        gota.transform.SetParent(p3.transform, false);
        gota.transform.position = new Vector3(2f, 4f, -46f);
        var srcGota = Fuente3D(gota, C("goteo"), G("SFX"), AudioRolloffMode.Logarithmic, 1.5f, 30f, true);
        observables.Add(srcGota);

        // Música (2D) y viento exterior (2D) – no deben recibir reverb
        var musica = new GameObject("P3_Musica (2D)").AddComponent<AudioSource>();
        musica.transform.SetParent(p3.transform, false);
        Fuente2D(musica, C("musica"), G("Musica"), 0.7f);
        var viento = new GameObject("P3_Viento exterior (2D)").AddComponent<AudioSource>();
        viento.transform.SetParent(p3.transform, false);
        Fuente2D(viento, C("viento"), G("Ambiente"), 0.6f);

        // ---------------- Gestión del Mixer + HUD ----------------
        var sistema = new GameObject("Sistema de Audio");
        var gm = sistema.AddComponent<GestorMezcla>();
        gm.mixer = mixer;
        if (mixer != null)
        {
            gm.snapshotNormal = mixer.FindSnapshot("Normal");
            gm.snapshotPausa = mixer.FindSnapshot("Pausa");
            gm.snapshotCueva = mixer.FindSnapshot("Cueva");
        }
        gm.npc = hablante;
        var hud = sistema.AddComponent<HUDAudio>();
        hud.fuentesObservables = observables;

        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(RutaEscena));
        EditorSceneManager.SaveScene(escena, RutaEscena);

        var lista = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!lista.Exists(s => s.path == RutaEscena))
        {
            lista.Insert(0, new EditorBuildSettingsScene(RutaEscena, true));
            EditorBuildSettings.scenes = lista.ToArray();
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[AudioEspacial] Escena creada: " + RutaEscena);
    }

    // ------------------------------------------------------------------ ayudantes

    static AudioSource Fuente3D(GameObject go, AudioClip clip, AudioMixerGroup grupo, AudioRolloffMode modo, float min, float max, bool playOnAwake)
    {
        var s = go.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = true;
        s.playOnAwake = playOnAwake;
        s.spatialBlend = 1f;      // 100 % 3D
        s.rolloffMode = modo;
        s.minDistance = min;
        s.maxDistance = max;
        s.outputAudioMixerGroup = grupo;
        return s;
    }

    static void Fuente2D(AudioSource s, AudioClip clip, AudioMixerGroup grupo, float vol)
    {
        s.clip = clip;
        s.loop = true;
        s.playOnAwake = true;
        s.spatialBlend = 0f;
        s.reverbZoneMix = 0f;
        s.dopplerLevel = 0f;
        s.volume = vol;
        s.outputAudioMixerGroup = grupo;
    }

    static GameObject Prim(PrimitiveType t, string nombre, Vector3 pos, Vector3 escala, Material m)
    {
        var go = GameObject.CreatePrimitive(t);
        go.name = nombre;
        go.transform.position = pos;
        go.transform.localScale = escala;
        if (m != null) go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    static Material Mat(string nombre, Color c)
    {
        System.IO.Directory.CreateDirectory(CarpetaMat);
        string ruta = $"{CarpetaMat}/{nombre}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m != null) return m;
        m = new Material(Shader.Find("Standard")) { color = c };
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }
}
