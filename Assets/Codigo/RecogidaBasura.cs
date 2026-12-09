using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Recoge basura desde la mira, actualiza el HUD y avisa al completar el grupo.
[DisallowMultipleComponent]
public sealed class RecogidaBasura : MonoBehaviour
{
    // Referencias de la escena para apuntar y mostrar el progreso.
    [SerializeField] private Camera camaraJugador;
    [SerializeField] private Transform basuraEncontrar;
    [SerializeField] private TMP_Text textoContador;
    [SerializeField] private Image progreso;
    [SerializeField, Min(0.1f)] private float distanciaRecogida = 2.5f;

    // Sonido de recogida y referencia al controlador que inicia la segunda fase.
    [SerializeField] private AudioSource audioEfectos;
    [SerializeField] private AudioClip sonidoRecogida;
    [SerializeField] private TransicionMision2 transicion;

    private int total;
    private int recogidos;
    private bool ePresionadaAnteriormente;

    private void Awake()
    {
        // El total sale de los hijos directos del grupo al cargar la escena.
        total = basuraEncontrar.childCount;
        ActualizarHUD();
    }

    private void Update()
    {
        // La tecla E inicia un intento por pulsación, aunque siga presionada varios cuadros.
        var teclado = Keyboard.current;
        bool ePresionada = teclado != null && teclado.eKey.isPressed;
        bool pulsacionNueva = !ePresionadaAnteriormente &&
            teclado != null && (ePresionada || teclado.eKey.wasPressedThisFrame);
        ePresionadaAnteriormente = ePresionada;

        if (pulsacionNueva)
            RecogerResiduoApuntado();
    }

    private void RecogerResiduoApuntado()
    {
        // Una vez completada la fase, las siguientes pulsaciones salen antes de repetir el aviso.
        if (recogidos == total)
            return;

        Transform residuo = EncontrarResiduo();
        if (!residuo)
            return;

        // Desactivar el residuo lo quita del mapa y conserva el objeto en la jerarquía.
        residuo.gameObject.SetActive(false);
        recogidos++;
        ActualizarHUD();
        audioEfectos.PlayOneShot(sonidoRecogida);

        // La última pieza cierra la interacción con E y da paso a la transición.
        if (recogidos == total && transicion)
        {
            enabled = false;
            transicion.Iniciar();
        }
    }

    private Transform EncontrarResiduo()
    {
        // Las coordenadas 0.5, 0.5 apuntan al centro de la cámara, donde está la mira.
        Ray mira = camaraJugador.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        var impactos = Physics.RaycastAll(mira, distanciaRecogida,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

        float distanciaMenor = float.PositiveInfinity;
        Transform residuo = null;
        foreach (var impacto in impactos)
        {
            // Examinar el impacto más cercano e ignorar los colliders del propio jugador.
            Transform objetivo = impacto.collider.transform;
            if (impacto.distance >= distanciaMenor || objetivo.IsChildOf(transform))
                continue;

            // Subir desde el collider hasta el objeto completo que cuelga del grupo.
            while (objetivo && objetivo.parent != basuraEncontrar)
                objetivo = objetivo.parent;

            // Una pared o un mueble bloquean la mira. Los triggers ajenos al grupo dejan pasar el rayo.
            if (!objetivo && impacto.collider.isTrigger)
                continue;

            distanciaMenor = impacto.distance;
            residuo = objetivo;
        }

        return residuo;
    }

    private void ActualizarHUD()
    {
        textoContador.text = $"{recogidos} / {total}";
        // La barra espera una fracción de 0 a 1. El cast a float conserva los valores intermedios.
        progreso.fillAmount = total > 0 ? (float)recogidos / total : 0f;
    }
}
