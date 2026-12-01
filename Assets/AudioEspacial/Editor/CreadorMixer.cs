using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Crea automáticamente el Audio Mixer de la demo (P3):
///
///   Master  (expuesto: VolumenMaster)
///   ├── Musica    [Attenuation, Lowpass Simple, Duck Volume]  (expuestos: VolumenMusica, CorteMusica)
///   ├── Voces     [Attenuation, Send → Duck Volume de Musica] (expuesto: NivelEnvioDucking)
///   ├── SFX       [Attenuation]                               (expuesto: VolumenSFX)
///   └── Ambiente  [Attenuation, Lowpass Simple]
///
///   Snapshots: Normal, Pausa (música más baja y sin agudos), Cueva (viento y música bajan)
///
/// Unity no ofrece una API pública para construir Mixers, así que se usa la API interna del editor
/// (reflexión). Probado en Unity 6000.3. Si fallara en otra versión, el README explica cómo crearlo a mano.
/// </summary>
public static class CreadorMixer
{
    public const string Ruta = "Assets/AudioEspacial/Mixer/MezclaPrincipal.mixer";
    const BindingFlags BF = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    [MenuItem("Audio Espacial/Pasos sueltos/Crear Audio Mixer")]
    public static AudioMixer CrearSiNoExiste()
    {
        var existente = AssetDatabase.LoadAssetAtPath<AudioMixer>(Ruta);
        if (existente != null) return existente;
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Ruta));

        object mixer = Llamar(Tipo("AudioMixerController"), "CreateMixerControllerAtPath", Ruta);
        object master = Obtener(mixer, "masterGroup");

        object gMusica = NuevoGrupo(mixer, master, "Musica");
        object gVoces = NuevoGrupo(mixer, master, "Voces");
        object gSFX = NuevoGrupo(mixer, master, "SFX");
        object gAmbiente = NuevoGrupo(mixer, master, "Ambiente");

        object lpMusica = NuevoEfecto(mixer, gMusica, "Lowpass Simple");
        object duck = NuevoEfecto(mixer, gMusica, "Duck Volume");
        object envio = NuevoEfecto(mixer, gVoces, "Send");
        object lpAmbiente = NuevoEfecto(mixer, gAmbiente, "Lowpass Simple");
        Fijar(envio, "sendTarget", duck);
        Llamar(mixer, "OnSubAssetChanged");

        // ---------- Snapshot "Normal" (el que viene por defecto) ----------
        var snaps = (Array)Obtener(mixer, "snapshots");
        object sNormal = snaps.GetValue(0);
        ((UnityEngine.Object)sNormal).name = "Normal";

        Volumen(mixer, sNormal, gMusica, -6f);
        Volumen(mixer, sNormal, gVoces, 0f);
        Volumen(mixer, sNormal, gSFX, 0f);
        Volumen(mixer, sNormal, gAmbiente, -8f);
        Param(mixer, sNormal, lpMusica, "Cutoff freq", 22000f);
        Param(mixer, sNormal, lpAmbiente, "Cutoff freq", 22000f);
        Llamar(envio, "SetValueForMixLevel", mixer, sNormal, 0f);   // Send a 0 dB
        Param(mixer, sNormal, duck, "Threshold", -35f);             // la voz supera este nivel → la música baja
        // Ojo: internamente Ratio va de 0.2 a 10 (el Inspector lo muestra ×100 en %),
        // y los tiempos se guardan en segundos (el Inspector los muestra en ms).
        Param(mixer, sNormal, duck, "Ratio", 4f);                   // 400 %
        Param(mixer, sNormal, duck, "Attack Time", 0.08f);          // 80 ms
        Param(mixer, sNormal, duck, "Release Time", 0.4f);          // 400 ms

        // ---------- Snapshot "Pausa" ----------
        object sPausa = ClonarSnapshot(mixer, sNormal, "Pausa");
        Volumen(mixer, sPausa, gMusica, -14f);
        Volumen(mixer, sPausa, gVoces, -25f);
        Volumen(mixer, sPausa, gSFX, -25f);
        Volumen(mixer, sPausa, gAmbiente, -20f);
        Param(mixer, sPausa, lpMusica, "Cutoff freq", 600f);
        Param(mixer, sPausa, lpAmbiente, "Cutoff freq", 600f);

        // ---------- Snapshot "Cueva" ----------
        object sCueva = ClonarSnapshot(mixer, sNormal, "Cueva");
        Volumen(mixer, sCueva, gMusica, -12f);
        Volumen(mixer, sCueva, gAmbiente, -22f);
        Param(mixer, sCueva, lpAmbiente, "Cutoff freq", 900f);

        Fijar(mixer, "TargetSnapshot", sNormal);
        try { Fijar(mixer, "startSnapshot", sNormal); } catch { /* opcional */ }

        // ---------- Parámetros expuestos ----------
        Exponer(mixer, master, null, null, "VolumenMaster");
        Exponer(mixer, gMusica, null, null, "VolumenMusica");
        Exponer(mixer, gSFX, null, null, "VolumenSFX");
        Exponer(mixer, gMusica, lpMusica, "Cutoff freq", "CorteMusica");
        Exponer(mixer, gVoces, envio, null, "NivelEnvioDucking");

        EditorUtility.SetDirty((UnityEngine.Object)mixer);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(Ruta);
        Debug.Log("[AudioEspacial] Mixer creado en " + Ruta);
        return AssetDatabase.LoadAssetAtPath<AudioMixer>(Ruta);
    }

    // ------------------------------------------------------------------ ayudantes

    static object NuevoGrupo(object mixer, object padre, string nombre)
    {
        object g = Llamar(mixer, "CreateNewGroup", nombre, false);
        Llamar(mixer, "AddChildToParent", g, padre);
        return g;
    }

    static object NuevoEfecto(object mixer, object grupo, string nombre)
    {
        object e = Activator.CreateInstance(Tipo("AudioMixerEffectController"), BF, null, new object[] { nombre }, null);
        var efectos = (Array)Obtener(grupo, "effects");
        Llamar(grupo, "InsertEffect", e, efectos.Length);
        AssetDatabase.AddObjectToAsset((UnityEngine.Object)e, (UnityEngine.Object)mixer);
        Llamar(e, "PreallocateGUIDs");
        return e;
    }

    static object ClonarSnapshot(object mixer, object origen, string nombre)
    {
        Fijar(mixer, "TargetSnapshot", origen);
        Llamar(mixer, "CloneNewSnapshotFromTarget", false);
        object nuevo = Obtener(mixer, "TargetSnapshot");
        ((UnityEngine.Object)nuevo).name = nombre;
        return nuevo;
    }

    static void Volumen(object mixer, object snap, object grupo, float db) =>
        Llamar(grupo, "SetValueForVolume", mixer, snap, db);

    static void Param(object mixer, object snap, object efecto, string param, float v) =>
        Llamar(efecto, "SetValueForParameter", mixer, snap, param, v);

    /// efecto == null → volumen del grupo; param == null con efecto → Mix Level (nivel del Send)
    static void Exponer(object mixer, object grupo, object efecto, string param, string nombre)
    {
        object guid;
        object ruta;
        if (efecto == null)
        {
            guid = Llamar(grupo, "GetGUIDForVolume");
            ruta = Activator.CreateInstance(Tipo("AudioGroupParameterPath"), BF, null, new[] { grupo, guid }, null);
        }
        else
        {
            guid = param == null ? Llamar(efecto, "GetGUIDForMixLevel") : Llamar(efecto, "GetGUIDForParameter", param);
            ruta = Activator.CreateInstance(Tipo("AudioEffectParameterPath"), BF, null, new[] { grupo, efecto, guid }, null);
        }
        Llamar(mixer, "AddExposedParameter", ruta);

        var arr = (Array)Obtener(mixer, "exposedParameters");
        for (int i = 0; i < arr.Length; i++)
        {
            object el = arr.GetValue(i);
            var campoGuid = el.GetType().GetFields(BF).First(f => f.FieldType == guid.GetType());
            if (campoGuid.GetValue(el).Equals(guid))
            {
                el.GetType().GetField("name", BF).SetValue(el, nombre);
                arr.SetValue(el, i);
            }
        }
        Fijar(mixer, "exposedParameters", arr);
        Llamar(mixer, "OnChangedExposedParameter");
    }

    static Type Tipo(string nombre)
    {
        var t = AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("UnityEditor.Audio." + nombre))
            .FirstOrDefault(x => x != null);
        if (t == null) throw new Exception("No se encontró el tipo interno UnityEditor.Audio." + nombre);
        return t;
    }

    static object Llamar(object objeto, string metodo, params object[] args)
    {
        var tipo = objeto as Type ?? objeto.GetType();
        var mi = tipo.GetMethods(BF).FirstOrDefault(m => m.Name == metodo && m.GetParameters().Length == args.Length && !(m.IsStatic && !(objeto is Type)) );
        if (mi == null) throw new Exception($"No se encontró el método {tipo.Name}.{metodo}");
        return mi.Invoke(objeto is Type ? null : objeto, args);
    }

    static object Obtener(object o, string prop) => o.GetType().GetProperty(prop, BF).GetValue(o);
    static void Fijar(object o, string prop, object v) => o.GetType().GetProperty(prop, BF).SetValue(o, v);
}
