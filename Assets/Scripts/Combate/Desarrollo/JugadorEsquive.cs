using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Controla al jugador dentro del Canvas de la arena.
[RequireComponent(typeof(RectTransform), typeof(UnityEngine.UI.Image))]
public class JugadorEsquive : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Combatiente stats;
    [SerializeField] private ControlesCombate controles;

    [Header("Movimiento")]
    [SerializeField, Min(0.1f)] private float velocidad = 9f;

    [Header("Parry (espacio)")]
    [SerializeField, Min(0.05f)] private float ventanaParry = 0.15f;
    [SerializeField, Min(0f)] private float enfriamientoParry = 0.6f;
    [SerializeField, Min(0)] private int energiaPorParry = 5;

    [Header("Dash")]
    [SerializeField, Min(1f)] private float multiplicadorVelocidadDash = 3f;
    [SerializeField, Min(0.05f)] private float duracionDash = 0.15f;
    [SerializeField, Min(0f)] private float enfriamientoDash = 0.8f;
    [SerializeField] private bool invulnerableEnDash = true;

    [Header("Daño")]
    [SerializeField, Min(0f)] private float invulnerabilidadTrasGolpe = 1f;

    [Header("Eventos (animaciones / sonidos)")]
    [SerializeField] private UnityEvent alParrear = new UnityEvent();
    [SerializeField] private UnityEvent alRecibirGolpe = new UnityEvent();
    [SerializeField] private UnityEvent alHacerDash = new UnityEvent();

    private RectTransform rectTransform;
    private Image imagen;
    private ArenaEsquive arena;
    private Vector3 posicionReposoLocal;
    private Vector2 ultimaDireccion = Vector2.right;
    private bool controlActivo;
    private bool parryActivo;
    private bool dashEnCurso;
    private bool invulnerableTrasGolpe;
    private float proximoParry;
    private float proximoDash;

    public Vector3 PosicionReposo =>
        transform.parent != null
            ? transform.parent.TransformPoint(posicionReposoLocal)
            : posicionReposoLocal;

    public Vector2 UltimaDireccion => ultimaDireccion;
    public Vector2 MovimientoActual { get; private set; }
    public bool ControlActivo => controlActivo;
    public bool DashEnCurso => dashEnCurso;

    public event Action DashIniciado;
    public event Action DashTerminado;
    public event Action ParryIniciado;
    public event Action ParryExitoso;
    public event Action ImpactoRecibido;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        imagen = GetComponent<Image>();
        posicionReposoLocal = transform.localPosition;
    }

    private void Update()
    {
        if (!controlActivo)
        {
            return;
        }

        if (controles == null || arena == null || stats == null)
        {
            Debug.LogError("JugadorEsquive necesita controles, arena y stats.", this);
            DesactivarControl();
            return;
        }

        Vector2 entrada = Vector2.ClampMagnitude(controles.Mover, 1f);
        MovimientoActual = entrada;

        if (entrada.sqrMagnitude > 0.01f)
        {
            ultimaDireccion = entrada.normalized;
        }

        if (!dashEnCurso)
        {
            Vector2 desplazamiento = arena.ConvertirMovimiento(
                entrada * velocidad * Time.deltaTime
            );
            transform.position = arena.Limitar(
                arena.MoverEnCanvas(transform.position, desplazamiento),
                rectTransform
            );
        }

        if (controles.ParryPresionado && Time.time >= proximoParry)
        {
            StartCoroutine(VentanaDeParry());
        }

        if (controles.DashPresionado && !dashEnCurso && Time.time >= proximoDash)
        {
            StartCoroutine(Dash());
        }
    }

    public void ActivarControl(ArenaEsquive nuevaArena)
    {
        if (nuevaArena == null)
        {
            Debug.LogError("No se puede activar JugadorEsquive sin una arena.", this);
            return;
        }

        arena = nuevaArena;
        controlActivo = true;
    }

    public void DesactivarControl()
    {
        StopAllCoroutines();
        controlActivo = false;
        MovimientoActual = Vector2.zero;
        parryActivo = false;
        dashEnCurso = false;
        invulnerableTrasGolpe = false;
    }

    public void EstablecerVisibilidad(bool visible)
    {
        if (imagen != null)
        {
            imagen.enabled = visible;
        }
    }

    // Lo llama el proyectil cuando su rectángulo visual toca al jugador.
    public bool ProcesarImpacto(Proyectil proyectil)
    {
        if (!controlActivo || stats == null || stats.EstaDerrotado)
        {
            return true;
        }

        if (parryActivo && proyectil.EsParreable)
        {
            proyectil.Destruir();
            stats.RecuperarEnergia(energiaPorParry);
            alParrear.Invoke();
            ParryExitoso?.Invoke();
            return true;
        }

        if (dashEnCurso && invulnerableEnDash)
        {
            return false;
        }

        if (invulnerableTrasGolpe)
        {
            return true;
        }

        stats.RecibirDanio(proyectil.Danio);
        proyectil.Destruir();
        alRecibirGolpe.Invoke();
        ImpactoRecibido?.Invoke();
        StartCoroutine(InvulnerabilidadTrasGolpe());
        return true;
    }

    public bool Contiene(RectTransform otro)
    {
        return arena != null && arena.SeSuperponen(rectTransform, otro);
    }

    public IEnumerator SaltarA(
        Vector3 destino,
        float altura,
        float duracion,
        ArenaEsquive arenaMovimiento,
        System.Action alLlegarAlPuntoMasAlto = null
    )
    {
        if (arenaMovimiento == null)
        {
            yield break;
        }

        RectTransform espacio = arenaMovimiento.EspacioCoordenadas;
        Vector3 inicioLocal = espacio.InverseTransformPoint(transform.position);
        Vector3 destinoLocal = espacio.InverseTransformPoint(destino);
        Vector2 desplazamientoVertical = arenaMovimiento.ConvertirUnidades(
            new Vector2(0f, altura)
        );
        float progreso = 0f;
        float duracionSegura = Mathf.Max(0.01f, duracion);
        bool seNotificoPuntoMasAlto = false;

        while (progreso < 1f)
        {
            progreso += Time.deltaTime / duracionSegura;
            float k = Mathf.Clamp01(progreso);
            Vector3 local = Vector3.Lerp(inicioLocal, destinoLocal, k);
            local.y += desplazamientoVertical.y * 4f * k * (1f - k);
            transform.position = espacio.TransformPoint(local);

            if (!seNotificoPuntoMasAlto && k >= 0.5f)
            {
                seNotificoPuntoMasAlto = true;
                alLlegarAlPuntoMasAlto?.Invoke();
            }

            yield return null;
        }

        transform.position = destino;
    }

    private IEnumerator VentanaDeParry()
    {
        proximoParry = Time.time + enfriamientoParry;
        parryActivo = true;
        ParryIniciado?.Invoke();
        yield return new WaitForSeconds(ventanaParry);
        parryActivo = false;
    }

    private IEnumerator Dash()
    {
        dashEnCurso = true;
        proximoDash = Time.time + enfriamientoDash;
        alHacerDash.Invoke();
        DashIniciado?.Invoke();

        float duracionSegura = Mathf.Max(0.01f, duracionDash);
        float distanciaDash = velocidad * multiplicadorVelocidadDash * duracionSegura;
        Vector2 desplazamiento = arena.ConvertirMovimiento(
            ultimaDireccion * distanciaDash
        );
        Vector3 inicio = transform.position;
        Vector3 destino = arena.Limitar(
            arena.MoverEnCanvas(inicio, desplazamiento),
            rectTransform
        );
        float tiempo = 0f;
        while (tiempo < duracionSegura)
        {
            tiempo += Time.deltaTime;
            transform.position = Vector3.Lerp(inicio, destino, tiempo / duracionSegura);
            yield return null;
        }

        transform.position = destino;
        dashEnCurso = false;
        DashTerminado?.Invoke();
    }

    private IEnumerator InvulnerabilidadTrasGolpe()
    {
        invulnerableTrasGolpe = true;
        yield return new WaitForSeconds(invulnerabilidadTrasGolpe);
        invulnerableTrasGolpe = false;
    }
}
