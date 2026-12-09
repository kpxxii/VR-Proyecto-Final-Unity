
using UnityEngine;
using UnityEngine.InputSystem;

// Lee WASD en cada cuadro y mueve el Rigidbody en el ciclo de física.
public class PlayerMovement : MonoBehaviour
{
    private Rigidbody rb;

    public float velocidadMovimiento = 5f;

    // La cámara determina hacia dónde están adelante y derecha para el jugador.
    public Transform camaraJugador;

    [SerializeField] private AudioSource audioInicio;

    private Vector3 direccion;
    private bool audioInicioReproducido;

    void Start()
    {
        // Obtener el Rigidbody de PLAYER una sola vez para reutilizarlo al mover.
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        float x = 0f;
        float z = 0f;

        // Sin teclado se cancela la dirección que se guardó en el cuadro anterior.
        var teclado = Keyboard.current;
        if (teclado == null)
        {
            direccion = Vector3.zero;
            return;
        }

        // La primera entrada WASD dispara el audio, incluso si la tecla se soltó en el mismo cuadro.
        if (!audioInicioReproducido && audioInicio &&
            (teclado.wKey.wasPressedThisFrame || teclado.aKey.wasPressedThisFrame ||
             teclado.sKey.wasPressedThisFrame || teclado.dKey.wasPressedThisFrame ||
             teclado.wKey.isPressed || teclado.aKey.isPressed ||
             teclado.sKey.isPressed || teclado.dKey.isPressed))
        {
            audioInicio.Play();
            audioInicioReproducido = true;
        }

        // Traducir WASD a dos ejes. Las teclas opuestas se cancelan.
        if (teclado.wKey.isPressed)
            z += 1f;

        if (teclado.sKey.isPressed)
            z -= 1f;

        if (teclado.aKey.isPressed)
            x -= 1f;

        if (teclado.dKey.isPressed)
            x += 1f;

        // Proyectar la dirección de la cámara sobre el suelo para caminar en horizontal.
        Vector3 adelante = camaraJugador.forward;
        Vector3 derecha = camaraJugador.right;

        adelante.y = 0f;
        derecha.y = 0f;

        adelante = adelante.normalized;
        derecha = derecha.normalized;

        // Normalizar el vector final mantiene la misma velocidad al caminar en diagonal.
        direccion = (adelante * z + derecha * x).normalized;
    }

    void FixedUpdate()
    {
        // Reemplazar solo la velocidad horizontal mantiene la gravedad que aplica el Rigidbody.
        rb.linearVelocity = new Vector3(
            direccion.x * velocidadMovimiento,
            rb.linearVelocity.y,
            direccion.z * velocidadMovimiento
        );
    }
}
