using UnityEngine;

/// <summary>
/// Jugador en primera persona. La cámara hija lleva el AudioListener (el "oído" de la escena).
/// También reproduce pasos (2D) para escuchar cómo cambian al entrar a la cueva (Reverb Zone).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class JugadorPrimeraPersona : MonoBehaviour
{
    [Header("Referencias")]
    public Transform camara;

    [Header("Movimiento")]
    public float velocidad = 4f;
    public float velocidadCorrer = 7f;
    public float sensibilidadRaton = 2f;
    public float gravedad = -20f;

    [Header("Pasos (P3: se escuchan con reverb dentro de la cueva)")]
    public AudioSource fuentePasos;
    public AudioClip clipPaso;
    public float intervaloPasos = 0.5f;

    CharacterController cc;
    float pitch;
    float velocidadVertical;
    float temporizadorPaso;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        if (camara == null && Camera.main != null) camara = Camera.main.transform;
    }

    void Update()
    {
        // Bloqueo de cursor: clic para mirar, Esc/Tab para liberarlo.
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            transform.Rotate(0f, Input.GetAxis("Mouse X") * sensibilidadRaton, 0f);
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensibilidadRaton, -80f, 80f);
            if (camara != null) camara.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        bool corriendo = Input.GetKey(KeyCode.LeftShift);
        Vector3 dir = transform.right * h + transform.forward * v;
        if (dir.sqrMagnitude > 1f) dir.Normalize();

        if (cc.isGrounded && velocidadVertical < 0f) velocidadVertical = -2f;
        velocidadVertical += gravedad * Time.deltaTime;

        Vector3 mov = dir * (corriendo ? velocidadCorrer : velocidad);
        mov.y = velocidadVertical;
        cc.Move(mov * Time.deltaTime);

        // Pasos
        if (cc.isGrounded && dir.sqrMagnitude > 0.01f && fuentePasos != null && clipPaso != null)
        {
            temporizadorPaso -= Time.deltaTime * (corriendo ? 1.5f : 1f);
            if (temporizadorPaso <= 0f)
            {
                fuentePasos.pitch = Random.Range(0.9f, 1.1f);
                fuentePasos.PlayOneShot(clipPaso, Random.Range(0.8f, 1f));
                temporizadorPaso = intervaloPasos;
            }
        }
        else
        {
            temporizadorPaso = 0.05f;
        }
    }
}
