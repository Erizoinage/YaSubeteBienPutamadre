using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GestorCombate : MonoBehaviour
{
    private const string NombreEscenaCombate = "Combate";

    public static bool EnCombate { get; private set; }

    [Header("Jugador")]
    [SerializeField] private MovimientoJugador movimientoJugador;
    [SerializeField] private EstadisticasJugador estadisticasJugador;
    [SerializeField] private Combatiente jugador;
    [SerializeField] private EquipamientoCombateManager equipamiento;
    [SerializeField] private EfectosTemporalesCombate efectos;

    [Header("Enemigo")]
    [SerializeField] private Combatiente enemigo;

    [Header("Piezas del combate")]
    [SerializeField] private PanelCombateUI panel;
    [SerializeField] private BarrasCombateUI barras;
    [SerializeField] private MenuAccionesUI menu;
    [SerializeField] private BarrasCombateUI2 barraMultiplicadora;
    [SerializeField] private ArenaEsquive arena;
    [SerializeField] private RawImage imagenJugadorCombate;

    [Header("Reglas")]
    [SerializeField, Min(0)] private int energiaPorTurno = 5;
    [SerializeField] private TextosSistema textos = new TextosSistema();

    public FaseCombate FaseActual { get; private set; } = FaseCombate.Inactivo;
    public ResultadoCombate? ResultadoActual => resultado;

    // Úsalos para enganchar animaciones, música, game over, recompensas, etc.
    public event Action<FaseCombate> FaseCambiada;
    public event Action<TipoAccion> AccionJugadorIniciada;
    public event Action<ResultadoCombate> CombateTerminado;

    private DatosEnemigo datos;
    private ResultadoCombate? resultado;
    private bool turnoConsumido;
    private int numeroDeTurno;
    private GameObject raizInterfazCombate;
    private GameObject[] raicesCombate;
    private Scene escenaOrigen;
    private Scene escenaCombate;
    private readonly List<Renderer> renderersOrigenActivos = new List<Renderer>();
    private readonly List<Camera> camarasOrigenActivas = new List<Camera>();
    private readonly List<Canvas> canvasesOrigenActivos = new List<Canvas>();

    private void Awake()
    {
        if (panel != null)
        {
            raizInterfazCombate = panel.transform.root.gameObject;
        }

        if (estadisticasJugador == null && movimientoJugador != null)
        {
            estadisticasJugador = movimientoJugador.GetComponent<EstadisticasJugador>();
        }

        if (barras != null)
        {
            barras.gameObject.SetActive(false);
            if (estadisticasJugador != null)
            {
                barras.VincularJugador(estadisticasJugador);
            }
        }

        if (barraMultiplicadora != null)
        {
            barraMultiplicadora.OcultarMultiplicador();
        }
    }

    public void IniciarCombate(DatosEnemigo datosEnemigo)
    {
        if (EnCombate || datosEnemigo == null || !ReferenciasValidas())
        {
            return;
        }

        datos = datosEnemigo;
        resultado = null;
        numeroDeTurno = 0;
        EnCombate = true;

        barraMultiplicadora.OcultarMultiplicador();
        movimientoJugador.DesactivarMovimiento();
        StartCoroutine(PrepararEscenaCombate());
    }

    private IEnumerator PrepararEscenaCombate()
    {
        escenaOrigen = gameObject.scene;
        raicesCombate = ObtenerRaicesCombate();

        escenaCombate = SceneManager.GetSceneByName(NombreEscenaCombate);
        if (!escenaCombate.isLoaded)
        {
            AsyncOperation carga = SceneManager.LoadSceneAsync(
                NombreEscenaCombate,
                LoadSceneMode.Additive
            );

            if (carga == null)
            {
                Debug.LogError("No se pudo cargar la escena de combate.", this);
                CancelarInicioCombate();
                yield break;
            }

            yield return carga;
            escenaCombate = SceneManager.GetSceneByName(NombreEscenaCombate);
        }

        if (!escenaCombate.IsValid() || !escenaCombate.isLoaded)
        {
            Debug.LogError("La escena de combate no está cargada.", this);
            CancelarInicioCombate();
            yield break;
        }

        if (!SceneManager.SetActiveScene(escenaCombate))
        {
            Debug.LogError("No se pudo activar la escena de combate.", this);
            CancelarInicioCombate();
            yield break;
        }

        OcultarEscenaOrigen();
        foreach (GameObject raiz in raicesCombate)
        {
            if (raiz != null && raiz.scene == escenaOrigen)
            {
                SceneManager.MoveGameObjectToScene(raiz, escenaCombate);
            }
        }

        raizInterfazCombate.SetActive(true);
        barras.gameObject.SetActive(true);
        arena.CerrarInmediato();
        EstablecerVisibilidadImagenJugador(true);
        enemigo.Configurar(datos.vidaMaxima, 0);
        jugador.RestaurarEnergia();
        efectos.Limpiar();

        StartCoroutine(BucleCombate());
    }

    private GameObject[] ObtenerRaicesCombate()
    {
        List<GameObject> raices = new List<GameObject>();
        AgregarRaiz(raices, raizInterfazCombate);
        AgregarRaiz(raices, barras.gameObject);
        AgregarRaiz(raices, gameObject);
        return raices.ToArray();
    }

    private static void AgregarRaiz(List<GameObject> raices, GameObject objeto)
    {
        if (objeto == null)
        {
            return;
        }

        GameObject raiz = objeto.transform.root.gameObject;
        if (!raices.Contains(raiz))
        {
            raices.Add(raiz);
        }
    }

    private void OcultarEscenaOrigen()
    {
        renderersOrigenActivos.Clear();
        camarasOrigenActivas.Clear();
        canvasesOrigenActivos.Clear();

        foreach (GameObject raiz in escenaOrigen.GetRootGameObjects())
        {
            if (Array.IndexOf(raicesCombate, raiz) >= 0)
            {
                continue;
            }

            foreach (Renderer renderer in raiz.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.enabled)
                {
                    renderer.enabled = false;
                    renderersOrigenActivos.Add(renderer);
                }
            }

            foreach (Camera camara in raiz.GetComponentsInChildren<Camera>(true))
            {
                if (camara.enabled)
                {
                    camara.enabled = false;
                    camarasOrigenActivas.Add(camara);
                }
            }

            foreach (Canvas canvas in raiz.GetComponentsInChildren<Canvas>(true))
            {
                if (canvas.enabled)
                {
                    canvas.enabled = false;
                    canvasesOrigenActivos.Add(canvas);
                }
            }
        }
    }

    private void RestaurarEscenaOrigen()
    {
        foreach (Renderer renderer in renderersOrigenActivos)
        {
            if (renderer != null)
            {
                renderer.enabled = true;
            }
        }
        renderersOrigenActivos.Clear();

        foreach (Camera camara in camarasOrigenActivas)
        {
            if (camara != null)
            {
                camara.enabled = true;
            }
        }
        camarasOrigenActivas.Clear();

        foreach (Canvas canvas in canvasesOrigenActivos)
        {
            if (canvas != null)
            {
                canvas.enabled = true;
            }
        }
        canvasesOrigenActivos.Clear();
    }

    private void CancelarInicioCombate()
    {
        EnCombate = false;
        movimientoJugador.ActivarMovimiento();
    }

    private IEnumerator RegresarEscenaOrigen()
    {
        if (!escenaOrigen.IsValid() || !escenaOrigen.isLoaded)
        {
            Debug.LogError("No se puede regresar: la escena de origen no está cargada.", this);
            yield break;
        }

        if (!SceneManager.SetActiveScene(escenaOrigen))
        {
            Debug.LogError("No se pudo reactivar la escena de origen.", this);
        }

        foreach (GameObject raiz in raicesCombate)
        {
            if (raiz != null && raiz.scene != escenaOrigen)
            {
                SceneManager.MoveGameObjectToScene(raiz, escenaOrigen);
            }
        }

        AsyncOperation descarga = SceneManager.UnloadSceneAsync(escenaCombate);
        if (descarga != null)
        {
            yield return descarga;
        }

        RestaurarEscenaOrigen();
    }

    private void OnDestroy()
    {
        EnCombate = false;
    }
    private IEnumerator BucleCombate()
    {
        yield return Fase(FaseCombate.Intro, RutinaIntro());

        while (true)
        {
            yield return Fase(FaseCombate.TurnoJugador, RutinaTurnoJugador());

            if (resultado.HasValue)
            {
                break;
            }

            yield return Fase(FaseCombate.PreparaTurnoRival, RutinaPreparaTurnoRival());
            yield return Fase(FaseCombate.TurnoRival, RutinaTurnoRival());

            if (jugador.EstaDerrotado)
            {
                resultado = ResultadoCombate.Derrota;
                break;
            }

            yield return Fase(FaseCombate.PreparaTurnoJugador, RutinaPreparaTurnoJugador());
        }

        yield return Fase(FaseCombate.Final, RutinaFinal());
    }

    private Coroutine Fase(FaseCombate fase, IEnumerator rutina)
    {
        FaseActual = fase;
        FaseCambiada?.Invoke(fase);
        return StartCoroutine(rutina);
    }

    private IEnumerator RutinaIntro()
    {
        panel.Mostrar(datos);
        menu.Ocultar();
        barraMultiplicadora.OcultarMultiplicador();
        barras.Conectar(jugador, enemigo);

        yield return Decir(FrasesEnemigo.Elegir(datos.frases.intro), true);
    }

    private IEnumerator RutinaTurnoJugador()
    {
        barraMultiplicadora.OcultarMultiplicador();
        EstablecerVisibilidadImagenJugador(true);
        efectos.ProcesarInicioDeTurno(jugador);
        jugador.RecuperarEnergia(energiaPorTurno);

        yield return Decir(FrasesEnemigo.Elegir(datos.frases.turnoJugador));

        turnoConsumido = false;

        while (!turnoConsumido && !resultado.HasValue)
        {
            yield return StartCoroutine(menu.EsperarAccion(equipamiento, jugador));
            AccionJugador accion = menu.AccionElegida;

            switch (accion.tipo)
            {
                case TipoAccion.Atacar:
                    yield return StartCoroutine(EjecutarAtaque(accion.slot));
                    break;

                case TipoAccion.UsarConsumible:
                    yield return StartCoroutine(EjecutarConsumible(accion.slot));
                    break;

                case TipoAccion.Huir:
                    AccionJugadorIniciada?.Invoke(TipoAccion.Huir);
                    resultado = ResultadoCombate.Huida;
                    break;
            }
        }

        if (!resultado.HasValue && enemigo.EstaDerrotado)
        {
            resultado = ResultadoCombate.Victoria;
        }
    }

    private IEnumerator RutinaPreparaTurnoRival()
    {
        barras.PrepararVisibleEnCanvas();
        yield return Decir(FrasesEnemigo.Elegir(datos.frases.prepararTurnoRival));
        yield return StartCoroutine(arena.Entrar(
            () => EstablecerVisibilidadImagenJugador(false)
        ));
        barras.PrepararVisibleEnCanvas();
    }

    private IEnumerator RutinaTurnoRival()
    {
        PatronAtaqueDatos patron = datos.ElegirPatron(numeroDeTurno);

        if (patron != null)
        {
            yield return StartCoroutine(arena.EjecutarPatron(patron, jugador));
        }
    }

    private IEnumerator RutinaPreparaTurnoJugador()
    {
        yield return StartCoroutine(arena.Salir(
            () => EstablecerVisibilidadImagenJugador(true)
        ));

        numeroDeTurno++;
        yield return Decir(FrasesEnemigo.Elegir(datos.frases.prepararTurnoJugador));
    }

    private IEnumerator RutinaFinal()
    {
        barraMultiplicadora.OcultarMultiplicador();
        arena.CerrarInmediato();
        EstablecerVisibilidadImagenJugador(true);
        menu.Ocultar();

        string[] frases;

        switch (resultado.Value)
        {
            case ResultadoCombate.Victoria:
                frases = datos.frases.victoria;
                break;
            case ResultadoCombate.Derrota:
                frases = datos.frases.derrota;
                break;
            default:
                frases = datos.frases.huida;
                break;
        }

        yield return Decir(FrasesEnemigo.Elegir(frases));

        panel.Ocultar();
        if (estadisticasJugador != null)
        {
            barras.VincularJugador(estadisticasJugador);
        }
        barras.gameObject.SetActive(false);
        efectos.Limpiar();
        movimientoJugador.ActivarMovimiento();

        raizInterfazCombate.SetActive(false);
        yield return StartCoroutine(RegresarEscenaOrigen());
        EnCombate = false;
        FaseActual = FaseCombate.Inactivo;
        CombateTerminado?.Invoke(resultado.Value);
    }

    private void EstablecerVisibilidadImagenJugador(bool visible)
    {
        if (imagenJugadorCombate != null)
        {
            imagenJugadorCombate.enabled = visible;
        }
    }

    private IEnumerator EjecutarAtaque(SlotEspecial slot)
    {
        if (slot == null || slot.EstaVacio() || !barraMultiplicadora.PuedeEjecutarse)
        {
            Debug.LogError("No se puede atacar sin una barra multiplicadora configurada.", this);
            yield break;
        }

        DatosObjeto_Base objeto = slot.Objeto;
        IAtaqueCombate ataque = objeto as IAtaqueCombate;

        if (ataque == null)
        {
            yield break;
        }

        int cantidadHechizos = objeto is DatosHechizo hechizo
            ? hechizo.cantidadConsumidaPorUso
            : 0;

        if (cantidadHechizos > 0 && slot.Cantidad < cantidadHechizos)
        {
            yield break;
        }

        barraMultiplicadora.MostrarMultiplicador();

        if (!jugador.GastarEnergia(ataque.CostoEnergia))
        {
            yield break;
        }

        yield return StartCoroutine(barraMultiplicadora.EjecutarMultiplicador());

        if (!barraMultiplicadora.UltimaEjecucionConfirmada)
        {
            jugador.RecuperarEnergia(ataque.CostoEnergia);
            yield break;
        }

        if (cantidadHechizos > 0 &&
            !equipamiento.ConsumirDesdeSlot(slot, cantidadHechizos))
        {
            jugador.RecuperarEnergia(ataque.CostoEnergia);
            yield break;
        }

        int danio = Mathf.RoundToInt(
            ataque.DanioBase * barraMultiplicadora.UltimoMultiplicador * efectos.MultiplicadorDanio
        );
        AccionJugadorIniciada?.Invoke(TipoAccion.Atacar);
        enemigo.RecibirDanio(danio);

        string texto = textos.usarAtaque
            .Replace("{objeto}", objeto.nombreObjeto)
            .Replace("{danio}", danio.ToString());

        yield return Decir(texto);
        turnoConsumido = true;
    }

    private IEnumerator EjecutarConsumible(SlotEspecial slot)
    {
        DatosObjeto_Base objeto = slot.Objeto;
        IConsumibleCombate consumible = objeto as IConsumibleCombate;

        if (consumible == null || !equipamiento.ConsumirDesdeSlot(slot, 1))
        {
            yield break;
        }

        AccionJugadorIniciada?.Invoke(TipoAccion.UsarConsumible);
        jugador.Curar(consumible.CuracionInstantanea);
        jugador.RecuperarEnergia(consumible.EnergiaInstantanea);
        efectos.Agregar(consumible);

        yield return Decir(textos.usarConsumible.Replace("{objeto}", objeto.nombreObjeto));
        turnoConsumido = true;
    }

    private Coroutine Decir(string frase, bool esperarConfirmacion = false)
    {
        frase = (frase ?? string.Empty).Replace("{enemigo}", datos.nombre);
        return StartCoroutine(panel.MostrarTexto(frase, esperarConfirmacion));
    }

    private bool ReferenciasValidas()
    {
        if (movimientoJugador && jugador && equipamiento && efectos && enemigo &&
            panel && barras && menu && barraMultiplicadora &&
            barraMultiplicadora.PuedeEjecutarse && arena &&
            imagenJugadorCombate)
        {
            return true;
        }

        Debug.LogError("Faltan referencias en el GestorCombate.", this);
        return false;
    }
}