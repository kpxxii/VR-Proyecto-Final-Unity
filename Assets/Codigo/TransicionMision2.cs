using System.Collections;
using TMPro;
using UnityEngine;

// Coordina la celebración, el cambio de lugar y el HUD de clasificación.
[DisallowMultipleComponent]
public sealed class TransicionMision2 : MonoBehaviour
{
    // El cuerpo fija la posición del jugador y la cámara conserva su propio control.
    [SerializeField] private PlayerMovement movimiento;
    [SerializeField] private MouseLook vista;
    [SerializeField] private Rigidbody cuerpo;
    [SerializeField] private Transform spawnMision2;
    [SerializeField] private Transform vistaMision2;

    // Paneles del HUD y cortina negra que cubre el traslado.
    [SerializeField] private GameObject avisoMisionCumplida;
    [SerializeField] private GameObject panelContador;
    [SerializeField] private GameObject leyendaBotes;
    [SerializeField] private TMP_Text textoObjetivo;
    [SerializeField] private CanvasGroup cortina;
    [SerializeField] private ClasificacionBasura clasificacion;

    // La pista de misión tiene una fuente propia para controlar su duración.
    [SerializeField] private AudioSource musicaMision;
    [SerializeField, Min(0f)] private float segundosCelebracion = 5f;
    [SerializeField, Min(0.01f)] private float segundosFundido = 1f;

    private bool iniciada;

    private void Awake()
    {
        // La partida abre con el HUD de recolección y sin los paneles de transición.
        avisoMisionCumplida.SetActive(false);
        leyendaBotes.SetActive(false);
        cortina.alpha = 0f;
        cortina.gameObject.SetActive(false);
    }

    public void Iniciar()
    {
        if (iniciada)
            return;

        iniciada = true;

        // Frenar antes de volver cinemático el cuerpo evita que arrastre el último movimiento.
        movimiento.enabled = false;
        vista.enabled = false;
        cuerpo.linearVelocity = Vector3.zero;
        cuerpo.angularVelocity = Vector3.zero;
        cuerpo.isKinematic = true;

        avisoMisionCumplida.SetActive(true);
        musicaMision.Play();
        StartCoroutine(CelebrarYCambiarDeFase());
    }

    private IEnumerator CelebrarYCambiarDeFase()
    {
        // Usar tiempo real mantiene la duración configurada aunque cambie la escala de tiempo.
        yield return new WaitForSecondsRealtime(segundosCelebracion);
        musicaMision.Stop();

        // Oscurecer antes de mover la cápsula y cambiar los elementos de la pantalla.
        cortina.gameObject.SetActive(true);
        yield return FundirHasta(1f);

        cuerpo.transform.SetPositionAndRotation(spawnMision2.position, spawnMision2.rotation);
        vista.transform.SetPositionAndRotation(vistaMision2.position, vistaMision2.rotation);
        Physics.SyncTransforms();
        vista.SincronizarOrientacion();

        avisoMisionCumplida.SetActive(false);
        panelContador.SetActive(false);
        textoObjetivo.text = "Clasifica cada residuo en el bote que le corresponde.";
        leyendaBotes.SetActive(true);

        // La clasificación comienza con la cápsula fija y la cámara libre para mirar.
        yield return FundirHasta(0f);
        cortina.gameObject.SetActive(false);
        vista.enabled = true;

        // Presentar la primera tarjeta cuando el garaje ya se ve y se puede apuntar.
        if (clasificacion)
            clasificacion.Iniciar();
    }

    private IEnumerator FundirHasta(float opacidadFinal)
    {
        // Interpolar la opacidad durante el fundido y fijar el valor exacto al terminar.
        float opacidadInicial = cortina.alpha;
        float segundos = 0f;
        while (segundos < segundosFundido)
        {
            segundos += Time.unscaledDeltaTime;
            cortina.alpha = Mathf.Lerp(opacidadInicial, opacidadFinal, segundos / segundosFundido);
            yield return null;
        }

        cortina.alpha = opacidadFinal;
    }
}
