using System.Collections;
using UnityEngine;

public class BarrasCombateUI2 : MonoBehaviour
{
    [SerializeField] private BarraMultiplicadorUI barraMultiplicadora;

    public bool PuedeEjecutarse =>
        barraMultiplicadora != null && barraMultiplicadora.PuedeEjecutarse;

    public bool UltimaEjecucionConfirmada =>
        barraMultiplicadora != null && barraMultiplicadora.UltimaEjecucionConfirmada;

    public float UltimoMultiplicador => barraMultiplicadora.UltimoMultiplicador;

    public void OcultarMultiplicador()
    {
        if (barraMultiplicadora == null)
        {
            Debug.LogError("BarrasCombateUI2 necesita asignar la barra multiplicadora.", this);
            return;
        }

        barraMultiplicadora.Ocultar();
    }

    public void MostrarMultiplicador()
    {
        if (barraMultiplicadora == null)
        {
            Debug.LogError("BarrasCombateUI2 necesita asignar la barra multiplicadora.", this);
            return;
        }

        barraMultiplicadora.Mostrar();
    }

    public IEnumerator EjecutarMultiplicador()
    {
        if (barraMultiplicadora == null)
        {
            Debug.LogError("BarrasCombateUI2 necesita asignar la barra multiplicadora.", this);
            yield break;
        }

        yield return barraMultiplicadora.Ejecutar();
    }
}
