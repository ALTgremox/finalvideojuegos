using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

/// Comprobación rápida (también usada en modo batch): construye todo e imprime el estado del Mixer.
public static class VerificarDemo
{
    [MenuItem("Audio Espacial/Pasos sueltos/Verificar Mixer (consola)")]
    public static void Verificar()
    {
        var m = AssetDatabase.LoadAssetAtPath<AudioMixer>(CreadorMixer.Ruta);
        var sb = new StringBuilder("[AudioEspacial] Verificación\n");
        if (m == null) { Debug.LogError("No hay Mixer en " + CreadorMixer.Ruta); return; }
        foreach (var g in m.FindMatchingGroups("")) sb.AppendLine("Grupo: " + g.name);
        foreach (var n in new[] { "Normal", "Pausa", "Cueva" }) sb.AppendLine($"Snapshot {n}: {(m.FindSnapshot(n) != null ? "OK" : "FALTA")}");
        foreach (var p in new[] { "VolumenMaster", "VolumenMusica", "VolumenSFX", "CorteMusica", "NivelEnvioDucking" })
            sb.AppendLine($"Parámetro {p}: {(m.GetFloat(p, out float v) ? v.ToString("0.##") : "NO EXPUESTO")}");
        Debug.Log(sb.ToString());
    }

    public static void BatchConstruirYVerificar()
    {
        ConstruirEscena.ConstruirTodo();
        Verificar();
    }
}
