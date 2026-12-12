using UnityEngine;
using UnityEngine.Events;

public class AnimacionesCombate : MonoBehaviour
{
    [Header("Sistemas observados")]
    [SerializeField] private GestorCombate gestorCombate;
    [SerializeField] private JugadorEsquive jugadorEsquive;

    [Header("Animadores opcionales")]
    [SerializeField] private Animator animadorJugadorCombate;
    [SerializeField] private Animator animadorJugadorEsquive;

    [Header("Triggers opcionales del combate")]
    [SerializeField] private string triggerAtaque;
    [SerializeField] private string triggerConsumible;
    [SerializeField] private string triggerHuida;
    [SerializeField] private string triggerVictoria;
    [SerializeField] private string triggerDerrota;

    [Header("Triggers opcionales de esquiva")]
    [SerializeField] private string triggerDash;
    [SerializeField] private string triggerFinDash;
    [SerializeField] private string triggerParry;
    [SerializeField] private string triggerGolpe;

    [Header("Eventos de fase")]
    [SerializeField] private UnityEvent alIniciarCombate = new UnityEvent();
    [SerializeField] private UnityEvent alIniciarTurnoJugador = new UnityEvent();
    [SerializeField] private UnityEvent alPrepararTurnoEnemigo = new UnityEvent();
    [SerializeField] private UnityEvent alIniciarTurnoEnemigo = new UnityEvent();
    [SerializeField] private UnityEvent alPrepararTurnoJugador = new UnityEvent();

    [Header("Eventos de acciones")]
    [SerializeField] private UnityEvent alAtacar = new UnityEvent();
    [SerializeField] private UnityEvent alUsarConsumible = new UnityEvent();
    [SerializeField] private UnityEvent alHuir = new UnityEvent();
    [SerializeField] private UnityEvent alHacerDash = new UnityEvent();
    [SerializeField] private UnityEvent alTerminarDash = new UnityEvent();
    [SerializeField] private UnityEvent alHacerParry = new UnityEvent();
    [SerializeField] private UnityEvent alRecibirGolpe = new UnityEvent();
    [SerializeField] private UnityEvent alFinalizarCombate = new UnityEvent();
    [SerializeField] private UnityEvent alGanar = new UnityEvent();
    [SerializeField] private UnityEvent alPerder = new UnityEvent();

    private void OnEnable()
    {
        if (gestorCombate == null)
        {
            gestorCombate = FindAnyObjectByType<GestorCombate>();
        }

        if (jugadorEsquive == null)
        {
            jugadorEsquive = FindAnyObjectByType<JugadorEsquive>();
        }

        if (gestorCombate != null)
        {
            gestorCombate.FaseCambiada += AlCambiarFase;
            gestorCombate.AccionJugadorIniciada += AlIniciarAccion;
        }
        else
        {
            Debug.LogWarning("Animaciones no encontró un GestorCombate.", this);
        }

        if (jugadorEsquive != null)
        {
            jugadorEsquive.DashIniciado += AlHacerDash;
            jugadorEsquive.DashTerminado += AlTerminarDash;
            jugadorEsquive.ParryExitoso += AlHacerParry;
            jugadorEsquive.ImpactoRecibido += AlRecibirGolpe;
        }
        else
        {
            Debug.LogWarning("Animaciones no encontró un JugadorEsquive.", this);
        }
    }

    private void OnDisable()
    {
        if (gestorCombate != null)
        {
            gestorCombate.FaseCambiada -= AlCambiarFase;
            gestorCombate.AccionJugadorIniciada -= AlIniciarAccion;
        }

        if (jugadorEsquive != null)
        {
            jugadorEsquive.DashIniciado -= AlHacerDash;
            jugadorEsquive.DashTerminado -= AlTerminarDash;
            jugadorEsquive.ParryExitoso -= AlHacerParry;
            jugadorEsquive.ImpactoRecibido -= AlRecibirGolpe;
        }
    }

    private void AlCambiarFase(FaseCombate fase)
    {
        switch (fase)
        {
            case FaseCombate.Intro:
                alIniciarCombate.Invoke();
                break;
            case FaseCombate.TurnoJugador:
                alIniciarTurnoJugador.Invoke();
                break;
            case FaseCombate.PreparaTurnoRival:
                alPrepararTurnoEnemigo.Invoke();
                break;
            case FaseCombate.TurnoRival:
                alIniciarTurnoEnemigo.Invoke();
                break;
            case FaseCombate.PreparaTurnoJugador:
                alPrepararTurnoJugador.Invoke();
                break;
            case FaseCombate.Final:
                AlFinalizarCombate();
                break;
        }
    }

    private void AlIniciarAccion(TipoAccion accion)
    {
        switch (accion)
        {
            case TipoAccion.Atacar:
                Disparar(animadorJugadorCombate, triggerAtaque, alAtacar);
                break;
            case TipoAccion.UsarConsumible:
                Disparar(animadorJugadorCombate, triggerConsumible, alUsarConsumible);
                break;
            case TipoAccion.Huir:
                Disparar(animadorJugadorCombate, triggerHuida, alHuir);
                break;
        }
    }

    private void AlHacerDash()
    {
        Disparar(animadorJugadorEsquive, triggerDash, alHacerDash);
    }

    private void AlTerminarDash()
    {
        Disparar(animadorJugadorEsquive, triggerFinDash, alTerminarDash);
    }

    private void AlHacerParry()
    {
        Disparar(animadorJugadorEsquive, triggerParry, alHacerParry);
    }

    private void AlRecibirGolpe()
    {
        Disparar(animadorJugadorEsquive, triggerGolpe, alRecibirGolpe);
    }

    private void AlFinalizarCombate()
    {
        alFinalizarCombate.Invoke();

        if (!gestorCombate.ResultadoActual.HasValue)
        {
            return;
        }

        switch (gestorCombate.ResultadoActual.Value)
        {
            case ResultadoCombate.Victoria:
                Disparar(animadorJugadorCombate, triggerVictoria, alGanar);
                break;
            case ResultadoCombate.Derrota:
                Disparar(animadorJugadorCombate, triggerDerrota, alPerder);
                break;
        }
    }

    private static void Disparar(Animator animador, string trigger, UnityEvent evento)
    {
        evento.Invoke();

        if (animador != null && !string.IsNullOrWhiteSpace(trigger))
        {
            animador.SetTrigger(trigger);
        }
    }
}
