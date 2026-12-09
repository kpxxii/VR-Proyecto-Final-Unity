using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Presenta los residuos uno por uno y compara la categoría con el bote elegido.
[DisallowMultipleComponent]
public sealed class ClasificacionBasura : MonoBehaviour
{
    // Cada entrada conserva juntas su imagen y la respuesta correcta.
    [Serializable]
    private struct Residuo
    {
        public Texture2D imagen;
        public CategoriaResiduo categoria;
    }

    private enum Estado
    {
        Inactiva,
        EsperandoBote,
        MostrandoRespuesta,
        Terminada
    }

    // Referencias para apuntar desde el centro de la cámara y mostrar la tarjeta del turno.
    [SerializeField] private Camera camaraJugador;
    [SerializeField] private Transform jugador;
    [SerializeField, Min(0.1f)] private float alcance = 20f;
    [SerializeField] private Residuo[] residuos;
    [SerializeField] private GameObject tarjetaResiduo;
    [SerializeField] private RawImage imagenResiduo;
    [SerializeField] private AspectRatioFitter proporcionResiduo;
    [SerializeField] private TMP_Text textoObjetivo;

    // Las fuentes separadas permiten que el sonido de la tarjeta y la respuesta terminen por sí solos.
    [SerializeField] private AudioSource audioTarjeta;
    [SerializeField] private AudioSource audioRespuesta;
    [SerializeField] private AudioClip[] sonidosCorrectos;
    [SerializeField] private AudioClip[] sonidosIncorrectos;
    [SerializeField] private RawImage imagenRespuesta;
    [SerializeField] private Texture2D paloma;
    [SerializeField] private Texture2D tache;

    // La pausa comienza cuando termina el sonido del último acierto.
    [SerializeField, Min(0f)] private float segundosAntesDelFinal = 3f;
    [SerializeField] private GameObject pantallaFinal;
    [SerializeField] private TMP_Text textoPuntuacionFinal;
    [SerializeField] private AudioClip sonidoFin;

    private Residuo[] ordenPartida;
    private Estado estado;
    private int indice;
    private int aciertos;
    private int intentosIncorrectos;
    private bool clicAnterior;

    private void Awake()
    {
        // Las tarjetas y la respuesta aparecen únicamente cuando empieza la clasificación.
        tarjetaResiduo.SetActive(false);
        imagenRespuesta.gameObject.SetActive(false);
        pantallaFinal.SetActive(false);
    }

    public void Iniciar()
    {
        if (estado != Estado.Inactiva || residuos.Length == 0)
            return;

        // Fisher-Yates mezcla una copia y conserva unidas la imagen y su categoría.
        ordenPartida = (Residuo[])residuos.Clone();
        for (int i = ordenPartida.Length - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (ordenPartida[i], ordenPartida[j]) = (ordenPartida[j], ordenPartida[i]);
        }

        PresentarResiduo();
    }

    private void Update()
    {
        var mouse = Mouse.current;
        bool pulsado = mouse != null && mouse.leftButton.isPressed;
        bool clicNuevo = !clicAnterior && mouse != null && (pulsado || mouse.leftButton.wasPressedThisFrame);
        clicAnterior = pulsado;

        // Una pulsación solo puede dar una respuesta y debe ocurrir con la mira activa.
        if (clicNuevo && estado == Estado.EsperandoBote && Cursor.lockState == CursorLockMode.Locked)
            SeleccionarBoteApuntado();
    }

    private void SeleccionarBoteApuntado()
    {
        if (estado != Estado.EsperandoBote)
            return;

        BoteClasificacion bote = EncontrarBote();
        if (!bote)
            return;

        estado = Estado.MostrandoRespuesta;
        bool correcto = ordenPartida[indice].categoria == bote.Categoria;
        if (correcto)
            aciertos++;
        else
            intentosIncorrectos++;

        StartCoroutine(MostrarRespuesta(correcto));
    }

    private BoteClasificacion EncontrarBote()
    {
        // El impacto más próximo decide el clic. Los objetos sólidos pueden tapar un bote.
        Ray mira = camaraJugador.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        var impactos = Physics.RaycastAll(mira, alcance, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Collide);

        float menorDistancia = float.PositiveInfinity;
        BoteClasificacion seleccionado = null;
        foreach (var impacto in impactos)
        {
            var collider = impacto.collider;
            if (impacto.distance >= menorDistancia || collider.transform.IsChildOf(jugador))
                continue;

            var bote = collider.GetComponentInParent<BoteClasificacion>();
            if (!bote && collider.isTrigger)
                continue;

            menorDistancia = impacto.distance;
            seleccionado = bote;
        }

        return seleccionado;
    }

    private void PresentarResiduo()
    {
        // La misma tarjeta conserva su posición y ajusta la proporción de cada imagen.
        var textura = ordenPartida[indice].imagen;
        imagenResiduo.texture = textura;
        proporcionResiduo.aspectRatio = (float)textura.width / textura.height;
        tarjetaResiduo.SetActive(true);
        audioTarjeta.Play();
        estado = Estado.EsperandoBote;
    }

    private IEnumerator MostrarRespuesta(bool correcto)
    {
        // Elegir un efecto de la carpeta que corresponde al resultado.
        var sonidos = correcto ? sonidosCorrectos : sonidosIncorrectos;
        audioRespuesta.clip = sonidos[UnityEngine.Random.Range(0, sonidos.Length)];
        imagenRespuesta.texture = correcto ? paloma : tache;
        var rect = imagenRespuesta.rectTransform;
        rect.localScale = Vector3.one * 0.84f;
        imagenRespuesta.gameObject.SetActive(true);
        audioRespuesta.Play();

        // La imagen crece al entrar y sigue visible mientras se reproduce el efecto.
        float tiempo = 0f;
        do
        {
            yield return null;
            tiempo += Time.unscaledDeltaTime;
            rect.localScale = Vector3.one * Mathf.Lerp(0.84f, 1f, tiempo / 0.13f);
        }
        while (audioRespuesta.isPlaying);

        imagenRespuesta.gameObject.SetActive(false);

        // El error devuelve el control con la misma tarjeta y sin repetir su sonido de entrada.
        if (!correcto)
        {
            estado = Estado.EsperandoBote;
            yield break;
        }

        indice++;

        if (indice < ordenPartida.Length)
        {
            PresentarResiduo();
            yield break;
        }

        // Bloquear las selecciones y dejar una pausa antes del resultado y su sonido.
        tarjetaResiduo.SetActive(false);
        estado = Estado.Terminada;
        textoObjetivo.text = "Clasificación completada.";
        yield return new WaitForSecondsRealtime(segundosAntesDelFinal);

        textoPuntuacionFinal.text = $"Puntuación: {aciertos} / {ordenPartida.Length}\n"
            + $"<size=75%>Intentos incorrectos: {intentosIncorrectos}</size>";
        pantallaFinal.SetActive(true);
        audioRespuesta.clip = sonidoFin;
        audioRespuesta.Play();
    }
}
