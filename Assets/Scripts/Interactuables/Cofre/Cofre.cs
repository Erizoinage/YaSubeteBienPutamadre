using UnityEngine;

[RequireComponent(typeof(ITocable))]
public class Cofre : MonoBehaviour
{
    [Header("Interacción")]
    [SerializeField] private string nombreCofre = "Cofre";

    [Header("Contenido")]
    [SerializeField] private DatosObjeto_Base objetoContenido;
    [SerializeField, Min(1)] private int cantidad = 1;

    [Header("Inventario")]
    [SerializeField] private InventoryManager inventoryManager;

    [Header("Visual opcional")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite spriteAbierto;
    [SerializeField] private Animator animatorCofre;
    [SerializeField] private string parametroAnimatorAbierto = "Abierto";

    private ITocable interactuable;
    private bool abierto;

    public bool Abierto => abierto;

    private void Awake()
    {
        interactuable = GetComponent<ITocable>();
        interactuable.Configurar(
            ITocable.CosasInteractuables.Cofre,
            nombreCofre
        );
        interactuable.AgregarListenerAlInteractuar(AbrirCofre);

        if (inventoryManager == null)
        {
            inventoryManager = FindAnyObjectByType<InventoryManager>();
        }

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
    }

    private void OnDestroy()
    {
        if (interactuable != null)
        {
            interactuable.QuitarListenerAlInteractuar(AbrirCofre);
        }
    }

    public void AbrirCofre()
    {
        if (abierto)
        {
            Debug.Log(nombreCofre + " ya está abierto.", this);
            return;
        }

        if (objetoContenido == null)
        {
            Debug.LogWarning(nombreCofre + " no tiene un objeto asignado.", this);
            return;
        }

        if (inventoryManager == null)
        {
            Debug.LogWarning(nombreCofre + " no encontró el InventoryManager.", this);
            return;
        }

        int cantidadAAgregar = objetoContenido.esStackeable
            ? cantidad
            : 1;

        if (!inventoryManager.AgregarObjeto(objetoContenido, cantidadAAgregar))
        {
            Debug.Log(
                "No hay espacio suficiente en el inventario para abrir " + nombreCofre + ".",
                this
            );
            return;
        }

        abierto = true;
        ActualizarVisualAbierto();
        Debug.Log(
            nombreCofre + " se abrió y guardó " +
            cantidadAAgregar + " x " + objetoContenido.nombreObjeto,
            this
        );
    }

    private void ActualizarVisualAbierto()
    {
        if (spriteRenderer != null && spriteAbierto != null)
        {
            spriteRenderer.sprite = spriteAbierto;
        }

        if (animatorCofre != null && !string.IsNullOrWhiteSpace(parametroAnimatorAbierto))
        {
            animatorCofre.SetBool(parametroAnimatorAbierto, true);
        }
    }

    private void OnValidate()
    {
        if (cantidad < 1)
        {
            cantidad = 1;
        }

        if (objetoContenido != null && !objetoContenido.esStackeable)
        {
            cantidad = 1;
        }
    }
}
