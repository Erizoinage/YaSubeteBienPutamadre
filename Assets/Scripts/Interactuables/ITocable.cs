using UnityEngine;
using UnityEngine.Events;

public class ITocable : MonoBehaviour
{
    public enum CosasInteractuables
    {
        NPC,
        Cofre,
        Puerta,
        ObjRecogible,
        Tienda
    }

    [Header("Información")]
    [SerializeField] private CosasInteractuables tipo;
    [SerializeField] private string nombreObjeto;

    [Header("Eventos")]
    [SerializeField] private UnityEvent alInteractuar;
    [SerializeField] private UnityEvent alSalirDeLaZona;

    public CosasInteractuables Tipo => tipo;
    public string NombreObjeto => nombreObjeto;

    public void Configurar(CosasInteractuables nuevoTipo, string nuevoNombre)
    {
        tipo = nuevoTipo;
        nombreObjeto = nuevoNombre;
    }

    public void AgregarListenerAlInteractuar(UnityEngine.Events.UnityAction accion)
    {
        if (accion != null)
        {
            alInteractuar.RemoveListener(accion);
            alInteractuar.AddListener(accion);
        }
    }

    public void QuitarListenerAlInteractuar(UnityEngine.Events.UnityAction accion)
    {
        if (accion != null)
        {
            alInteractuar.RemoveListener(accion);
        }
    }

    public void Interactuar()
    {
        Debug.Log( "Interactuando con: " + nombreObjeto + " | Tipo: " + tipo );

        alInteractuar?.Invoke();
    }

    public void NotificarSalidaDeZona()
    {
        alSalirDeLaZona?.Invoke();
    }
}