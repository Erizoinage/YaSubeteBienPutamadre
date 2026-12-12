using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class BotonHoverAnimadoUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private enum EtiquetaBoton
    {
        Arma = 0,
        Consumible = 1,
        Huir = 2
    }

    [Header("Referencias")]
    [SerializeField] private Button boton;
    [SerializeField] private Graphic graficoHitbox;
    [SerializeField] private Animator animadorFondo;

    [Header("Animacion")]
    [SerializeField] private EtiquetaBoton etiquetaBoton;

    [Header("Eventos opcionales")]
    [SerializeField] private UnityEvent alEntrarEnHover = new UnityEvent();
    [SerializeField] private UnityEvent alSalirDeHover = new UnityEvent();

    private bool punteroDentro;
    private bool hoverActivo;
    private bool idlePendiente;
    private bool tieneParametroHover;
    private bool tieneParametroTipoBoton;
    private int hashParametroHover;
    private int hashParametroTipoBoton;

    private const string ParametroHover = "Hover";
    private const string ParametroTipoBoton = "TipoBoton";
    private const string EstadoIdle = "Idle";
    private const string EstadoAtaque = "BotonSeleccionAtq";
    private const string EstadoConsumible = "BotonSeleccionItem";
    private const string EstadoHuir = "BotonSeleccionHuir";

    private static readonly Dictionary<Animator, List<BotonHoverAnimadoUI>>
        botonesBajoCursorPorAnimator =
            new Dictionary<Animator, List<BotonHoverAnimadoUI>>();

    private void Awake()
    {
        if (boton == null)
        {
            boton = GetComponent<Button>();
        }

        if (graficoHitbox == null)
        {
            graficoHitbox = boton.targetGraphic;
        }

        boton.transition = Selectable.Transition.None;

        if (graficoHitbox == null)
        {
            Debug.LogError(
                "BotonHoverAnimadoUI necesita un Graphic para la zona clicable.",
                this
            );
        }
        else
        {
            Color color = graficoHitbox.color;
            color.a = 0f;
            graficoHitbox.color = color;
            graficoHitbox.raycastTarget = true;
        }

        if (animadorFondo == null)
        {
            Debug.LogError("Asigna el Animator del fondo.", this);
            return;
        }

        hashParametroHover = Animator.StringToHash(ParametroHover);
        hashParametroTipoBoton = Animator.StringToHash(ParametroTipoBoton);

        foreach (AnimatorControllerParameter parametro in animadorFondo.parameters)
        {
            if (parametro.name == ParametroHover &&
                parametro.type == AnimatorControllerParameterType.Bool)
            {
                tieneParametroHover = true;
            }

            if (parametro.name == ParametroTipoBoton &&
                parametro.type == AnimatorControllerParameterType.Int)
            {
                tieneParametroTipoBoton = true;
            }
        }

        if (!tieneParametroHover || !tieneParametroTipoBoton)
        {
            Debug.LogError(
                "El Animator de FONDO necesita un Bool 'Hover' y un Int 'TipoBoton'.",
                this
            );
        }
    }

    private void OnDisable()
    {
        bool estabaEnHover = hoverActivo;
        punteroDentro = false;
        hoverActivo = false;

        if (estabaEnHover)
        {
            QuitarDelRegistro(false);
        }
    }

    private void LateUpdate()
    {
        if (!idlePendiente)
        {
            return;
        }

        idlePendiente = false;

        if (animadorFondo == null)
        {
            return;
        }

        if (botonesBajoCursorPorAnimator.TryGetValue(animadorFondo, out List<BotonHoverAnimadoUI> activos) &&
            activos.Count > 0)
        {
            return;
        }

        AplicarHover(false);
        ReproducirEstado(EstadoIdle);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        punteroDentro = true;
        ActualizarHover(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        punteroDentro = false;
        ActualizarHover(false);
    }

    private void ActualizarHover(bool notificar)
    {
        bool nuevoEstado = boton != null &&
            boton.IsInteractable() &&
            punteroDentro;

        if (nuevoEstado == hoverActivo)
        {
            return;
        }

        hoverActivo = nuevoEstado;
        if (nuevoEstado)
        {
            RegistrarBajoCursor();
        }
        else
        {
            QuitarDelRegistro(true);
        }

        if (!notificar)
        {
            return;
        }

        if (nuevoEstado)
        {
            alEntrarEnHover.Invoke();
        }
        else
        {
            alSalirDeHover.Invoke();
        }
    }

    private void RegistrarBajoCursor()
    {
        if (animadorFondo == null)
        {
            return;
        }

        if (!botonesBajoCursorPorAnimator.TryGetValue(animadorFondo, out List<BotonHoverAnimadoUI> activos))
        {
            activos = new List<BotonHoverAnimadoUI>();
            botonesBajoCursorPorAnimator.Add(animadorFondo, activos);
        }

        activos.Remove(this);
        activos.Add(this);
        idlePendiente = false;
        AplicarBotonActivo(this);
    }

    private void QuitarDelRegistro(bool esperarFinDelFrame)
    {
        if (animadorFondo == null)
        {
            return;
        }

        if (botonesBajoCursorPorAnimator.TryGetValue(animadorFondo, out List<BotonHoverAnimadoUI> activos))
        {
            activos.Remove(this);

            if (activos.Count > 0)
            {
                AplicarBotonActivo(activos[activos.Count - 1]);
                return;
            }

            botonesBajoCursorPorAnimator.Remove(animadorFondo);
        }

        if (esperarFinDelFrame)
        {
            idlePendiente = true;
        }
        else
        {
            AplicarHover(false);
            ReproducirEstado(EstadoIdle);
        }
    }

    private void AplicarBotonActivo(BotonHoverAnimadoUI botonActivo)
    {
        if (botonActivo == null || botonActivo.animadorFondo != animadorFondo)
        {
            return;
        }

        AplicarTipoBoton(botonActivo.etiquetaBoton);
        AplicarHover(true);
        ReproducirEstado(botonActivo.ObtenerEstadoSeleccion());
    }

    private string ObtenerEstadoSeleccion()
    {
        switch (etiquetaBoton)
        {
            case EtiquetaBoton.Consumible:
                return EstadoConsumible;
            case EtiquetaBoton.Huir:
                return EstadoHuir;
            default:
                return EstadoAtaque;
        }
    }

    private void AplicarTipoBoton(EtiquetaBoton etiqueta)
    {
        if (!AnimatorDisponible() || !tieneParametroTipoBoton)
        {
            return;
        }

        animadorFondo.SetInteger(hashParametroTipoBoton, (int)etiqueta);
    }

    private void AplicarHover(bool activo)
    {
        if (!AnimatorDisponible() || !tieneParametroHover)
        {
            return;
        }

        animadorFondo.SetBool(hashParametroHover, activo);
    }

    private bool AnimatorDisponible()
    {
        return animadorFondo != null &&
            animadorFondo.isActiveAndEnabled &&
            animadorFondo.gameObject.activeInHierarchy;
    }

    private void ReproducirEstado(string nombreEstado)
    {
        if (AnimatorDisponible())
        {
            animadorFondo.Play(nombreEstado, 0, 0f);
        }
    }
}
