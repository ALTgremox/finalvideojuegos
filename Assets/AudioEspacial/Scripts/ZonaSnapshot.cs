using UnityEngine;

/// <summary>
/// P3 - Detecta si el Listener está dentro de la cueva y le pide al GestorMezcla
/// que pase al Snapshot "Cueva" (baja el viento exterior y la música).
/// La reverberación en sí la aplica el componente Audio Reverb Zone.
/// </summary>
public class ZonaSnapshot : MonoBehaviour
{
    public Vector3 tamano = new Vector3(12f, 6f, 20f);
    Transform listener;
    bool dentro;

    void Start()
    {
        var l = FindFirstObjectByType<AudioListener>();
        if (l != null) listener = l.transform;
    }

    void Update()
    {
        if (listener == null || GestorMezcla.Instancia == null) return;
        bool d = new Bounds(transform.position, tamano).Contains(listener.position);
        if (d != dentro)
        {
            dentro = d;
            GestorMezcla.Instancia.SetEnCueva(d);
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0f, 1f, 1f, 0.6f);
        Gizmos.DrawWireCube(transform.position, tamano);
    }
}
