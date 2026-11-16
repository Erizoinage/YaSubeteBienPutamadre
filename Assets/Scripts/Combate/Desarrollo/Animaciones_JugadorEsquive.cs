using UnityEngine;

public class Animaciones_JugadorEsquive : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private JugadorEsquive jugador;
    [SerializeField] private Animator animator;

    [Header("Parametros del Animator")]
    [SerializeField] private string parametroMoveX = "MoveX";
    [SerializeField] private string parametroMoveY = "MoveY";
    [SerializeField] private string parametroSpeed = "Speed";
    [SerializeField] private string parametroDash = "Dash";
    [SerializeField] private string triggerParry = "Parry";
    [SerializeField] private string triggerGolpe = "Hit";

    private int hashMoveX;
    private int hashMoveY;
    private int hashSpeed;
    private int hashDash;
    private int hashParry;
    private int hashGolpe;
    private bool tieneMoveX;
    private bool tieneMoveY;
    private bool tieneSpeed;
    private bool tieneDash;
    private bool tieneParry;
    private bool tieneGolpe;
    private bool referenciasValidadas;

    private void Awake()
    {
        if (jugador == null)
        {
            jugador = GetComponent<JugadorEsquive>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>(true);
        }

        if (jugador == null)
        {
            Debug.LogError("Animaciones_JugadorEsquive necesita un JugadorEsquive.", this);
        }

        if (animator == null)
        {
            Debug.LogError("Animaciones_JugadorEsquive necesita un Animator.", this);
        }

        hashMoveX = Animator.StringToHash(parametroMoveX);
        hashMoveY = Animator.StringToHash(parametroMoveY);
        hashSpeed = Animator.StringToHash(parametroSpeed);
        hashDash = Animator.StringToHash(parametroDash);
        hashParry = Animator.StringToHash(triggerParry);
        hashGolpe = Animator.StringToHash(triggerGolpe);

        if (animator != null)
        {
            ValidarParametros();
        }
    }

    private void OnEnable()
    {
        if (jugador == null)
        {
            jugador = GetComponent<JugadorEsquive>();
        }

        if (jugador != null)
        {
            jugador.ParryIniciado += ReproducirParry;
            jugador.ImpactoRecibido += ReproducirGolpe;
        }
    }

    private void OnDisable()
    {
        if (jugador != null)
        {
            jugador.ParryIniciado -= ReproducirParry;
            jugador.ImpactoRecibido -= ReproducirGolpe;
        }
    }

    private void Update()
    {
        if (jugador == null || animator == null)
        {
            return;
        }

        ValidarParametros();
        if (!referenciasValidadas)
        {
            return;
        }

        Vector2 direccion = jugador.UltimaDireccion;
        Vector2 movimiento = jugador.MovimientoActual;

        if (Mathf.Abs(direccion.x) > 0.01f)
        {
            Vector3 escala = jugador.transform.localScale;
            escala.x = Mathf.Abs(escala.x) * (direccion.x < 0f ? -1f : 1f);
            jugador.transform.localScale = escala;
        }

        if (tieneMoveX)
        {
            animator.SetFloat(hashMoveX, direccion.x);
        }

        if (tieneMoveY)
        {
            animator.SetFloat(hashMoveY, direccion.y);
        }

        if (tieneSpeed)
        {
            animator.SetFloat(
                hashSpeed,
                jugador.ControlActivo && !jugador.DashEnCurso &&
                movimiento.sqrMagnitude > 0.01f
                    ? 1f
                    : 0f
            );
        }

        if (tieneDash)
        {
            animator.SetBool(hashDash, jugador.DashEnCurso);
        }
    }

    private void ValidarParametros()
    {
        if (referenciasValidadas)
        {
            return;
        }

        tieneMoveX = TieneParametro(parametroMoveX, AnimatorControllerParameterType.Float);
        tieneMoveY = TieneParametro(parametroMoveY, AnimatorControllerParameterType.Float);
        tieneSpeed = TieneParametro(parametroSpeed, AnimatorControllerParameterType.Float);
        tieneDash = TieneParametro(parametroDash, AnimatorControllerParameterType.Bool);
        tieneParry = TieneParametro(triggerParry, AnimatorControllerParameterType.Trigger);
        tieneGolpe = TieneParametro(triggerGolpe, AnimatorControllerParameterType.Trigger);

        if (!tieneMoveX || !tieneMoveY || !tieneSpeed || !tieneDash)
        {
            Debug.LogWarning(
                "El Animator del jugador de esquive debe tener MoveX, MoveY y Speed " +
                "como Float, y Dash como Bool. Revisa el Animator Controller.",
                this
            );
        }

        referenciasValidadas = true;
    }

    private bool TieneParametro(string nombre, AnimatorControllerParameterType tipo)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return false;
        }

        foreach (AnimatorControllerParameter parametro in animator.parameters)
        {
            if (parametro.name == nombre && parametro.type == tipo)
            {
                return true;
            }
        }

        return false;
    }

    private void ReproducirParry()
    {
        if (animator != null && tieneParry)
        {
            animator.SetTrigger(hashParry);
        }
    }

    private void ReproducirGolpe()
    {
        if (animator != null && tieneGolpe)
        {
            animator.SetTrigger(hashGolpe);
        }
    }
}
