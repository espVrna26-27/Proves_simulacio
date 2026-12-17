using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.AI;

[System.Serializable]
public class MissionData
{
    public string missionId;
    public string title;
    public string description;
    public string entry;
    public List<StepData> steps;
}

[System.Serializable]
public class StepData
{
    public string stepId;
    public string type;
    public string objectiveTitle;
    public string objectiveDescription;
    public List<string> activate;
    public List<DecisionData> decisions;
}

[System.Serializable]
public class DecisionData
{
    public string decisionId;
    public string decisionDescription;
    public string decisionDisplayedText;
    public string triggeredBy;
    public bool isCorrect;
    public bool endGame;
    public List<EffectData> effects;
    public string next;
    public bool teObjectiu;
    public Vector3 posicioObjectiu;
}

[System.Serializable]
public class EffectData
{
    public string flag;
    public bool value;
}

public class DecisionsUIManager : MonoBehaviour
{
    [Header("Archivo JSON")]
    public TextAsset archivoJson;

    [Header("Decisions Panel")]
    public GameObject panelDecisiones;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI descriptionText;
    public Button[] decisionButtons;

    [Header("Objective HUD")]
    public GameObject columnaObjetivo;
    public TextMeshProUGUI tituloObjectivoActual;
    public TextMeshProUGUI textoObjetivoActual;


    [Header("Objetivos reutilizables")]
    public GameObject autobomba;
    public Vector3[] posicionesInicio = new Vector3[4];
    public Vector3[] posicionesEmplazamiento = new Vector3[4];
    public ObjectiveTrigger objetivoCompartido;
    [Tooltip("Contenedor de la autoescala y su modelo.")]
    public GameObject autoescala;
    public GameObject modeloAutoescala;
    private Transform autoescalaPlegada;
    private Transform autoescalaExtendida;
    private Transform escaleraExtendida;
    private Renderer cestaExtendida;
    private Quaternion rotacionOriginalEscalera;
    private Vector3 escalaOriginalEscalera;
    private Quaternion rotacionOriginalCesta;
    private Vector3 escalaOriginalCesta;
    [Tooltip("Espai lliure entre la cistella i la facana, en metres.")]
    [SerializeField] private float margenCestaVentana = 0.6f;
    private bool modeloAutoescalaPreparado;

    [Header("Arribada de l'autoescala")]
    [Tooltip("Durada de l'arribada en segons.")]
    [SerializeField] private float duracionLlegadaAutoescala = 3f;
    [Tooltip("Distancia inicial al llarg del carrer.")]
    [SerializeField] private float distanciaLlegadaAutoescala = 15f;
    private Coroutine llegadaAutoescala;

    [Header("Trajecte de l'autobomba")]
    [SerializeField] private float duracionViajeAutobomba = 3f;
    [SerializeField] private float distanciaEntradaAutobomba = 15f;
    private Coroutine viajeAutobomba;
    private bool saltarMovimientoAlRestaurar;
    private PlayerController jugadorViaje;
    private Transform camaraViaje, padreCamaraOriginal;
    private Vector3 posicionCamaraOriginal, posicionJugadorRelativa;
    private Quaternion rotacionCamaraOriginal;
    private Collider[] collidersJugador;
    private bool[] estadoCollidersJugador;
    public bool AutobombaEnMovimiento => viajeAutobomba != null;
    public bool PartidaTerminada => endGamePanel != null && endGamePanel.activeSelf;
    private bool limitesAutoescalaPreparados;
    private bool limitesAutobombaPreparados;
    private Vector3 centroAutoescalaRelativo;
    private Vector3 extensionAutoescala;
    private Vector3 centroAutobombaRelativo;
    private Vector3 extensionAutobomba;
    [Tooltip("Personaje visible durante la decision de la victima.")]
    public GameObject vecinoDecisionSeis;
    [Tooltip("Finestra on apareix la persona del tercer pis.")]
    public OpenableElement ventanaVecino;
    [Tooltip("Bombero junto al que se comunican las ordenes de seguridad.")]
    public Transform bomberoSeguridad;
    [Tooltip("Bomber a qui es comunica l’ordre de prioritats del PAI.")]
    public DialogueTrigger bomberoPrioridades;

    [Header("Pas 8: equips provisionals")]
    public Transform bomberoAutoescalaD8;
    public Transform bomberoAutobombaD8;
    public InteriorTeamController equipoInterior;
    private OpenableElement ventanaVentilacionD8;

    [Header("Criteris de seguretat")]
    public ObjectiveGroup grupoSeguridad;
    public ObjectiveTrigger accesoSeguridadDelante;
    public ObjectiveTrigger accesoSeguridadDetras;
    public ObjectiveTrigger ordenSuministros;
    public GameObject bomberoSuministros;

    [Header("Policia provisional")]
    public GameObject cochePolicia;
    public Transform[] policiasCalle = new Transform[2];
    public GameObject[] barrerasCalle = new GameObject[2];
    [SerializeField] private float velocidadPolicia = 8f;
    private readonly Coroutine[] rutasPolicia = new Coroutine[2];
    private readonly int[] fasesPolicia = new int[2];
    private readonly Vector3[] escalaPoliciaOriginal = new Vector3[2];
    [Tooltip("Vecino con quien se habla tras completar el primer paso.")]
    public DialogueTrigger vecinoConversacion;
    private string ubicacionAutobombaAplicada;
    private Renderer cabinaAutobomba;
    private Renderer distintivoPuertaAutobomba;
    private HotZoneTrigger zonaCaliente;

    [Header("Rutas NavMesh de la policía")]
    [SerializeField] private Transform[] salidasPolicia = new Transform[2];

    [SerializeField] private Transform[] rutaPoliciaDelante;
    [SerializeField] private Transform[] rutaPoliciaDetras;

    [SerializeField] private Transform[] modelosPolicia = new Transform[2];

    [Range(0.1f, 1f)]
    [SerializeField] private float escalaInicialPolicia = 0.45f;

    // Estado interno
    private MissionData misionActual;
    private Dictionary<string, StepData> mapaPasos = new Dictionary<string, StepData>();
    private Dictionary<string, bool> flagsEstado = new Dictionary<string, bool>();
    private Dictionary<string, string> decisionesPorPaso = new Dictionary<string, string>();
    private StepData pasoActual;
    private string pasoSiguienteId;
    public string DecisionActualId { get; private set; }
    public string StepActualId { get; private set; }

    public static DecisionsUIManager Instance { get; private set; }

    [Header("End Game")]
    [SerializeField] private GameObject endGamePanel;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        zonaCaliente = FindFirstObjectByType<HotZoneTrigger>(FindObjectsInactive.Include);
        for (int i = 0; i < escalaPoliciaOriginal.Length; i++)
        {
            if (modelosPolicia != null && i < modelosPolicia.Length && modelosPolicia[i] != null)
            {
                escalaPoliciaOriginal[i] = modelosPolicia[i].localScale;
            }
        }
    }

    void Start()
    {
        if (archivoJson != null)
        {
            IniciarMision(archivoJson.text);
        }
        else
        {
            Debug.LogError("Falta asignar el archivo JSON en el Inspector.");
        }
    }


    private void Update()
    {
        if (autobomba == null || posicionesInicio == null || posicionesInicio.Length != 4 ||
            posicionesEmplazamiento == null || posicionesEmplazamiento.Length != 4)
        {
            ActualizarElementosEscena();
            return;
        }

        bool inicio = (StepActualId == "step_arribada_vivenda" && !string.IsNullOrEmpty(DecisionActualId) &&
                       panelDecisiones != null && !panelDecisiones.activeInHierarchy) ||
                      StepActualId == "step_reconeixement_inicial" ||
                      (StepActualId == "step_emplacament_autobomba" && string.IsNullOrEmpty(DecisionActualId));
        string decision = ObtenerDecisionDePaso(inicio ? "step_arribada_vivenda" : "step_emplacament_autobomba");
        int indice = IndiceAutobomba(decision);
        ObjectiveTrigger trigger = autobomba.GetComponent<ObjectiveTrigger>();
        if (indice < 0)
        {
            if (autobomba.activeSelf) autobomba.SetActive(false);
            saltarMovimientoAlRestaurar = false;
            ubicacionAutobombaAplicada = null;
            if (trigger != null) trigger.decisionIdObjetivo = "";
            ActualizarElementosEscena();
            return;
        }
        if (ubicacionAutobombaAplicada != decision)
        {
            Vector3 destino = inicio ? posicionesInicio[indice] : posicionesEmplazamiento[indice];
            bool estabaVisible = autobomba.activeInHierarchy;
            if (!autobomba.activeSelf) autobomba.SetActive(true);
            bool decisionDeVehiculo = !string.IsNullOrEmpty(DecisionActualId) &&
                (StepActualId == "step_arribada_vivenda" || StepActualId == "step_emplacament_autobomba") &&
                (panelDecisiones == null || !panelDecisiones.activeInHierarchy);
            if (decisionDeVehiculo && !saltarMovimientoAlRestaurar)
                IniciarViajeAutobomba(destino, !estabaVisible);
            else
                autobomba.transform.localPosition = destino;
            saltarMovimientoAlRestaurar = false;
            ubicacionAutobombaAplicada = decision;
        }
        if (trigger != null)
        {
            bool objetivoInicio = StepActualId == "step_arribada_vivenda" && decision != "d1_parar_abans_volta";
            bool objetivoEmplazamiento = StepActualId == "step_emplacament_autobomba" && !string.IsNullOrEmpty(DecisionActualId);
            trigger.decisionIdObjetivo = objetivoInicio || objetivoEmplazamiento ? decision : "";
        }
        if (!autobomba.activeSelf) autobomba.SetActive(true);
        ActualizarElementosEscena();
        BoxCollider puerta = autobomba.GetComponent<BoxCollider>();
        if (puerta != null && TryObtenerPuertaAutobomba(out Vector3 puntoPuerta))
            puerta.center = autobomba.transform.InverseTransformPoint(SituarFueraZonaCaliente(puntoPuerta, 2f));
        if (objetivoCompartido != null && objetivoCompartido.gameObject.activeSelf && pasoActual != null &&
            pasoActual.decisions != null && !string.IsNullOrEmpty(DecisionActualId))
        {
            DecisionData decisionActiva = pasoActual.decisions.Find(d => d.decisionId == DecisionActualId);
            if (decisionActiva != null && decisionActiva.teObjectiu)
                objetivoCompartido.transform.localPosition = PosicionTrigger(pasoActual, decisionActiva);
        }
    }

    private void ActualizarElementosEscena()
    {
        bool pasoInicialCompletado = !string.IsNullOrEmpty(StepActualId) &&
            StepActualId != "step_arribada_vivenda" &&
            !string.IsNullOrEmpty(ObtenerDecisionDePaso("step_arribada_vivenda"));
        if (bomberoSeguridad != null && bomberoSeguridad.gameObject.activeSelf != pasoInicialCompletado)
            bomberoSeguridad.gameObject.SetActive(pasoInicialCompletado);
        if (vecinoConversacion != null && vecinoConversacion.gameObject.activeSelf != pasoInicialCompletado)
            vecinoConversacion.gameObject.SetActive(pasoInicialCompletado);

        if (bomberoSuministros != null)
        {
            bool mostrarBombero = StepActualId == "step_seguretat_inicial" &&
                                  !string.IsNullOrEmpty(DecisionActualId) && DecisionActualId != "d5_gas_companyia";
            if (bomberoSuministros.activeSelf != mostrarBombero) bomberoSuministros.SetActive(mostrarBombero);
        }

        if (vecinoDecisionSeis != null)
        {
            bool mostrarVecino = StepActualId == "step_seguretat_inicial" ||
                                 StepActualId == "step_victima_finestra";
            if (vecinoDecisionSeis.activeSelf != mostrarVecino) vecinoDecisionSeis.SetActive(mostrarVecino);
        }

        if (autoescala == null) return;
        string decision = ObtenerDecisionDePaso("step_emplacament_autoescala");
        DecisionData ubicacion = null;
        if (!string.IsNullOrEmpty(decision) && mapaPasos.TryGetValue("step_emplacament_autoescala", out StepData paso) && paso.decisions != null)
            ubicacion = paso.decisions.Find(d => d.decisionId == decision && d.teObjectiu);

        bool mostrarAutoescala = ubicacion != null;
        if (mostrarAutoescala && llegadaAutoescala == null)
        {
            autoescala.transform.localPosition = ubicacion.posicioObjectiu;
            if (decision == "d4_aea_costat_autobomba" && autobomba != null && autobomba.activeInHierarchy)
            {
                // Se coloca en la misma calzada, delante del vehiculo elegido en el paso 3.
                Vector3 posicion = autoescala.transform.position;
                posicion.x = autobomba.transform.position.x;
                posicion.z = autobomba.transform.position.z + 10f;
                autoescala.transform.position = posicion;
            }
        }
        if (autoescala.activeSelf != mostrarAutoescala) autoescala.SetActive(mostrarAutoescala);
        if (!mostrarAutoescala || modeloAutoescala == null) return;
        if (llegadaAutoescala != null) return;

        if (!modeloAutoescalaPreparado) PrepararModeloAutoescala();
        if (!modeloAutoescalaPreparado) return;
        SepararVehiculosSiEsNecesario(decision);

        bool rescate = ObtenerDecisionDePaso("step_victima_finestra") == "d6_rescat_immediat_aea";
        if (autoescalaPlegada.gameObject.activeSelf == rescate) autoescalaPlegada.gameObject.SetActive(!rescate);
        if (autoescalaExtendida.gameObject.activeSelf != rescate) autoescalaExtendida.gameObject.SetActive(rescate);
        if (rescate && vecinoDecisionSeis != null) AjustarEscaleraAlVecino();
    }

    // Se llama al cambiar de paso o restaurar un checkpoint; no se consulta cada frame.
    private void ActualizarVentanaVecino()
    {
        if (ventanaVecino == null || misionActual == null || misionActual.steps == null) return;
        int pasoActualIndice = misionActual.steps.FindIndex(p => p.stepId == StepActualId);
        int pasoSeguridadIndice = misionActual.steps.FindIndex(p => p.stepId == "step_seguretat_inicial");
        if (pasoActualIndice < 0 || pasoSeguridadIndice < 0) return;
        ventanaVecino.SetOpen(pasoActualIndice >= pasoSeguridadIndice);
    }

    private void IniciarViajeAutobomba(Vector3 destinoLocal, bool primeraLlegada)
    {
        CancelarViajeAutobomba();
        if (primeraLlegada)
            autobomba.transform.localPosition = destinoLocal - Vector3.forward * Mathf.Max(0f, distanciaEntradaAutobomba);
        Vector3 inicio = autobomba.transform.localPosition;
        if ((inicio - destinoLocal).sqrMagnitude < 0.0001f)
        {
            if (StepActualId == "step_emplacament_autobomba")
                viajeAutobomba = StartCoroutine(CompletarEstacionamientoSinMovimiento(DecisionActualId));
            return;
        }

        jugadorViaje = PlayerController.Instance;
        if (jugadorViaje != null)
        {
            jugadorViaje.EnViajeAutobomba = true;
            collidersJugador = jugadorViaje.GetComponentsInChildren<Collider>(true);
            estadoCollidersJugador = new bool[collidersJugador.Length];
            for (int i = 0; i < collidersJugador.Length; i++)
            {
                estadoCollidersJugador[i] = collidersJugador[i].enabled;
                collidersJugador[i].enabled = false;
            }
            // El jugador viaja junto al vehiculo y baja cerca de la puerta, sin tocar el objetivo.
            if (TryObtenerPuertaAutobomba(out Vector3 puerta))
                posicionJugadorRelativa = new Vector3(puerta.x - 0.5f - autobomba.transform.position.x, 0f,
                    puerta.z - 3f - autobomba.transform.position.z);
            else posicionJugadorRelativa = new Vector3(-3f, 0f, 0f);
            Vector3 juntoVehiculo = autobomba.transform.position + posicionJugadorRelativa;
            juntoVehiculo.y = jugadorViaje.transform.position.y;
            jugadorViaje.transform.position = juntoVehiculo;
            camaraViaje = jugadorViaje.cameraTx;
            if (camaraViaje != null)
            {
                padreCamaraOriginal = camaraViaje.parent;
                posicionCamaraOriginal = camaraViaje.localPosition;
                rotacionCamaraOriginal = camaraViaje.localRotation;
                camaraViaje.SetParent(autobomba.transform, true);
                Vector3 vista = autobomba.transform.position + new Vector3(-0.9f, 1.7f, 3.6f);
                if (cabinaAutobomba != null)
                {
                    Bounds cabina = cabinaAutobomba.bounds;
                    vista = new Vector3(cabina.min.x + 0.85f, cabina.center.y + 0.55f, cabina.max.z - 0.8f);
                }
                camaraViaje.position = vista;
                camaraViaje.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            }
        }
        viajeAutobomba = StartCoroutine(MoverAutobomba(inicio, destinoLocal));
    }

    private IEnumerator MoverAutobomba(Vector3 inicio, Vector3 destino)
    {
        string decisionViaje = DecisionActualId;
        float duracion = Mathf.Max(0.01f, duracionViajeAutobomba);
        float tiempo = 0f;
        while (tiempo < duracion)
        {
            yield return null;
            tiempo += Time.deltaTime;
            float progreso = Mathf.Clamp01(tiempo / duracion);
            autobomba.transform.localPosition = Vector3.Lerp(inicio, destino, progreso * (2f - progreso));
            if (jugadorViaje != null)
            {
                Vector3 posicion = autobomba.transform.position + posicionJugadorRelativa;
                posicion.y = jugadorViaje.transform.position.y;
                jugadorViaje.transform.position = posicion;
            }
        }
        autobomba.transform.localPosition = destino;
        if (jugadorViaje != null)
            jugadorViaje.transform.position = SituarFueraZonaCaliente(jugadorViaje.transform.position, 2f);
        FinalizarViajeAutobomba();
        CompletarEstacionamiento(decisionViaje);
    }

    private IEnumerator CompletarEstacionamientoSinMovimiento(string decision)
    {
        yield return null;
        viajeAutobomba = null;
        CompletarEstacionamiento(decision);
    }

    private void CompletarEstacionamiento(string decision)
    {
        if (StepActualId == "step_emplacament_autobomba" && !string.IsNullOrEmpty(decision) &&
            DecisionActualId == decision && pasoSiguienteId == "step_emplacament_autoescala")
            AvanzarAlSiguientePaso();
    }

    private void CancelarViajeAutobomba()
    {
        if (viajeAutobomba == null) return;
        StopCoroutine(viajeAutobomba);
        FinalizarViajeAutobomba();
    }

    private void FinalizarViajeAutobomba()
    {
        if (camaraViaje != null)
        {
            camaraViaje.SetParent(padreCamaraOriginal, false);
            camaraViaje.localPosition = posicionCamaraOriginal;
            camaraViaje.localRotation = rotacionCamaraOriginal;
        }
        camaraViaje = null;
        if (jugadorViaje != null) jugadorViaje.EnViajeAutobomba = false;
        if (collidersJugador != null)
            for (int i = 0; i < collidersJugador.Length; i++)
                if (collidersJugador[i] != null) collidersJugador[i].enabled = estadoCollidersJugador[i];
        collidersJugador = null;
        estadoCollidersJugador = null;
        jugadorViaje = null;
        viajeAutobomba = null;
    }

    private void IniciarLlegadaAutoescala()
    {
        if (autoescala == null || !autoescala.activeInHierarchy) return;
        CancelarLlegadaAutoescala();
        Vector3 destino = autoescala.transform.position;
        // Entra por el lado del destino que queda mas alejado de la autobomba.
        float sentido = autobomba != null && destino.z <= autobomba.transform.position.z ? -1f : 1f;
        Vector3 inicio = destino + Vector3.forward * (sentido * Mathf.Max(0f, distanciaLlegadaAutoescala));
        Collider objetivo = objetivoCompartido != null ? objetivoCompartido.GetComponent<Collider>() : null;
        if (objetivo != null) objetivo.enabled = false;
        if (objetivoCompartido != null) objetivoCompartido.enabled = false;
        autoescala.transform.position = inicio;
        llegadaAutoescala = StartCoroutine(MoverAutoescala(inicio, destino));
    }

    private IEnumerator MoverAutoescala(Vector3 inicio, Vector3 destino)
    {
        float duracion = Mathf.Max(0.01f, duracionLlegadaAutoescala);
        float tiempo = 0f;
        while (tiempo < duracion)
        {
            yield return null;
            tiempo += Time.deltaTime;
            float progreso = Mathf.Clamp01(tiempo / duracion);
            // Una pequena desaceleracion al llegar al punto elegido.
            float suave = progreso * (2f - progreso);
            autoescala.transform.position = Vector3.Lerp(inicio, destino, suave);
        }
        autoescala.transform.position = destino;
        llegadaAutoescala = null;
        RestaurarObjetivoLlegada();
    }

    private void CancelarLlegadaAutoescala()
    {
        if (llegadaAutoescala == null) return;
        StopCoroutine(llegadaAutoescala);
        llegadaAutoescala = null;
        RestaurarObjetivoLlegada();
    }

    private void RestaurarObjetivoLlegada()
    {
        if (objetivoCompartido == null) return;
        Collider objetivo = objetivoCompartido.GetComponent<Collider>();
        if (objetivo != null) objetivo.enabled = true;
        objetivoCompartido.enabled = true;
    }

    private void OnEnable()
    {
        if (StepActualId != "step_seguretat_inicial" || DecisionActualId != "d5_seguretat_completa" || !PoliciaDisponible()) return;
        for (int i = 0; i < 2; i++)
            if (policiasCalle[i].gameObject.activeSelf && !barrerasCalle[i].activeSelf && rutasPolicia[i] == null)
                rutasPolicia[i] = StartCoroutine(MoverPolicia(i));
    }

    private void OnDisable()
    {
        DetenerPolicias();
        CancelarViajeAutobomba();
        CancelarLlegadaAutoescala();
    }

    private void PrepararModeloAutoescala()
    {
        Transform modelo = modeloAutoescala.transform;
        autoescalaPlegada = modelo.Find("camion escalera");
        autoescalaExtendida = modelo.Find("cabina");
        Transform cabinaPlegada = modelo.Find("camion escalera/Armature/Bone/cabina.001");
        escaleraExtendida = modelo.Find("cabina/trailer/base rotatoria/escalera 1");
        Transform cesta = modelo.Find("cabina/trailer/base rotatoria/escalera 1/escaleta 3/soporte cesta/cesta");
        if (autoescalaPlegada == null || autoescalaExtendida == null || cabinaPlegada == null ||
            escaleraExtendida == null || cesta == null) return;
        Renderer cabinaNormal = cabinaPlegada.GetComponent<Renderer>();
        Renderer cabinaAbierta = autoescalaExtendida.GetComponent<Renderer>();
        cestaExtendida = cesta.GetComponent<Renderer>();
        if (cabinaNormal == null || cabinaAbierta == null || cestaExtendida == null) return;

        foreach (Transform hijo in modelo)
            hijo.gameObject.SetActive(hijo == autoescalaPlegada || hijo == autoescalaExtendida);
        foreach (Animator animator in modelo.GetComponentsInChildren<Animator>(true)) animator.enabled = false;

        // Las dos versiones del FBX estan desplazadas; alineamos las cabinas.
        Vector3 diferencia = cabinaNormal.bounds.center - cabinaAbierta.bounds.center;
        autoescalaExtendida.position += diferencia;
        Vector3 centro = cabinaNormal.bounds.center;
        modelo.position += new Vector3(autoescala.transform.position.x - centro.x, 0f,
                                       autoescala.transform.position.z - centro.z);
        // Desplaza las dos versiones del vehiculo para que el apoyo de la escalera
        // quede dentro de su anchura, manteniendo la plataforma en su sitio.
        Transform plataforma = escaleraExtendida.parent;
        Bounds cabina = cabinaNormal.bounds;
        float margenApoyo = Mathf.Min(0.75f, cabina.extents.x * 0.8f);
        float minimo = cabina.min.x + margenApoyo;
        float maximo = cabina.max.x - margenApoyo;
        float desplazamiento = escaleraExtendida.position.x - Mathf.Clamp(escaleraExtendida.position.x, minimo, maximo);
        if (Mathf.Abs(desplazamiento) > 0.001f)
        {
            Vector3 apoyo = plataforma.position;
            Vector3 ajuste = Vector3.right * desplazamiento;
            autoescalaPlegada.position += ajuste;
            autoescalaExtendida.position += ajuste;
            plataforma.position = apoyo;
        }
        Transform piston = modelo.Find("cabina/trailer/base rotatoria/sop piston");
        if (piston != null) piston.gameObject.SetActive(false);
        rotacionOriginalEscalera = escaleraExtendida.localRotation;
        escalaOriginalEscalera = escaleraExtendida.localScale;
        rotacionOriginalCesta = cesta.localRotation;
        escalaOriginalCesta = cesta.localScale;
        if (TryObtenerLimites(autoescalaPlegada, out Bounds limites))
        {
            centroAutoescalaRelativo = limites.center - autoescala.transform.position;
            extensionAutoescala = limites.extents;
            limitesAutoescalaPreparados = true;
        }
        modeloAutoescalaPreparado = true;
    }

    // Mide el modelo visual, no el collider pequeno de interaccion de la puerta.
    private static bool TryObtenerLimites(Transform raiz, out Bounds limites)
    {
        limites = new Bounds();
        bool encontrado = false;
        foreach (Renderer pieza in raiz.GetComponentsInChildren<Renderer>())
        {
            if (!pieza.enabled || pieza.bounds.size.sqrMagnitude < 0.0001f) continue;
            if (!encontrado) { limites = pieza.bounds; encontrado = true; }
            else limites.Encapsulate(pieza.bounds);
        }
        return encontrado;
    }

    private void SepararVehiculosSiEsNecesario(string decisionAutoescala)
    {
        if (!limitesAutoescalaPreparados || autobomba == null || !autobomba.activeInHierarchy) return;
        if (!limitesAutobombaPreparados && TryObtenerLimites(autobomba.transform, out Bounds limites))
        {
            centroAutobombaRelativo = limites.center - autobomba.transform.position;
            extensionAutobomba = limites.extents;
            limitesAutobombaPreparados = true;
        }
        if (!limitesAutobombaPreparados) return;

        Vector3 centroBomba = autobomba.transform.position + centroAutobombaRelativo;
        Vector3 centroEscala = autoescala.transform.position + centroAutoescalaRelativo;
        float distanciaX = Mathf.Abs(centroEscala.x - centroBomba.x) - extensionAutoescala.x - extensionAutobomba.x;
        float distanciaZ = Mathf.Abs(centroEscala.z - centroBomba.z) - extensionAutoescala.z - extensionAutobomba.z;
        // La opcion de aparcar al lado sigue siendo cercana, pero deja un paso libre.
        float margen = decisionAutoescala == "d4_aea_costat_autobomba" ? 1.2f : 3f;
        if (distanciaX >= margen || distanciaZ >= margen) return;

        float direccion = centroEscala.z <= centroBomba.z ? -1f : 1f;
        autoescala.transform.position += Vector3.forward * (direccion * (margen - distanciaZ));
    }

    private void AjustarEscaleraAlVecino()
    {
        Transform cesta = cestaExtendida.transform;
        escaleraExtendida.localRotation = rotacionOriginalEscalera;
        escaleraExtendida.localScale = escalaOriginalEscalera;
        cesta.localRotation = rotacionOriginalCesta;
        cesta.localScale = escalaOriginalCesta;

        float paredX = ventanaVecino != null ? ventanaVecino.transform.position.x : vecinoDecisionSeis.transform.position.x;
        float ventanaZ = ventanaVecino != null ? ventanaVecino.transform.position.z : vecinoDecisionSeis.transform.position.z;
        Vector3 origen = escaleraExtendida.position;
        Vector3 direccionActual = cesta.position - origen;
        if (direccionActual.sqrMagnitude < 0.0001f) return;

        // Orienta la cesta hacia la ventana manteniendo su suelo horizontal.
        Quaternion vertical = cesta.rotation;
        Vector3 direccionObjetivo = Vector3.zero;
        for (int i = 0; i < 4; i++)
        {
            Vector3 desplazamientoCentro = cestaExtendida.bounds.center - cesta.position;
            Vector3 centroObjetivo = new Vector3(paredX + cestaExtendida.bounds.extents.x + Mathf.Max(0f, margenCestaVentana),
                vecinoDecisionSeis.transform.position.y, ventanaZ);
            direccionObjetivo = centroObjetivo - desplazamientoCentro - origen;
            Vector3 horizontal = Vector3.ProjectOnPlane(direccionObjetivo, Vector3.up);
            if (horizontal.sqrMagnitude < 0.0001f) return;
            vertical = Quaternion.LookRotation(horizontal, Vector3.up);
            cesta.rotation = vertical;
        }
        // Recalcula con los limites de la cesta ya orientada.
        Vector3 centroFinal = new Vector3(paredX + cestaExtendida.bounds.extents.x + Mathf.Max(0f, margenCestaVentana),
            vecinoDecisionSeis.transform.position.y, ventanaZ);
        direccionObjetivo = centroFinal - (cestaExtendida.bounds.center - cesta.position) - origen;
        if (direccionObjetivo.sqrMagnitude < 0.0001f) return;

        // Dos referencias con el mismo eje vertical evitan el giro lateral de la escalera.
        Quaternion referenciaInicial = Quaternion.LookRotation(direccionActual, Vector3.up);
        Quaternion referenciaFinal = Quaternion.LookRotation(direccionObjetivo, Vector3.up);
        float extension = direccionObjetivo.magnitude / direccionActual.magnitude;
        escaleraExtendida.rotation = referenciaFinal * Quaternion.Inverse(referenciaInicial) * escaleraExtendida.rotation;
        escaleraExtendida.localScale = escalaOriginalEscalera * extension;
        cesta.rotation = vertical;
        cesta.localScale = escalaOriginalCesta / extension;
    }

    private static int IndiceAutobomba(string decision)
    {
        switch (decision)
        {
            case "d1_parar_abans_volta": case "d3_autobomba_20m": return 0;
            case "d1_parar_davant_portal": case "d3_autobomba_8_10m": return 1;
            case "d1_enviar_binomi_escala": case "d3_autobomba_portal": return 2;
            case "d1_esperar_autoescala": case "d3_autobomba_darrere": return 3;
            default: return -1;
        }
    }

    public void IniciarMision(string jsonText)
    {
        CancelarViajeAutobomba();
        ReiniciarPolicias();
        saltarMovimientoAlRestaurar = false;
        ubicacionAutobombaAplicada = null;
        DecisionActualId = "";
        CancelarLlegadaAutoescala();
        misionActual = JsonUtility.FromJson<MissionData>(jsonText);
        mapaPasos.Clear();
        flagsEstado.Clear();
        decisionesPorPaso.Clear();
        if (bomberoPrioridades != null) bomberoPrioridades.RestaurarUsado(false);
        if (equipoInterior != null) equipoInterior.Reiniciar();
        ReiniciarDialogosPasoOcho();
        OpenableElement ventanaD8 = ObtenerVentanaPasoOcho();
        if (ventanaD8 != null) ventanaD8.SetOpen(false);
        if (vecinoConversacion != null) vecinoConversacion.RestaurarUsado(false);
        DialogueTrigger bombero = bomberoSeguridad != null ? bomberoSeguridad.GetComponent<DialogueTrigger>() : null;
        if (bombero != null) bombero.RestaurarUsado(false);
        if (grupoSeguridad != null) grupoSeguridad.SetActivo(false);
        if (bomberoSuministros != null) bomberoSuministros.SetActive(false);
        if (ordenSuministros != null && ordenSuministros.TryGetComponent(out DialogueTrigger dialogoSuministros))
            dialogoSuministros.RestaurarUsado(false);
        if (objetivoCompartido != null) objetivoCompartido.gameObject.SetActive(false);

        foreach (StepData step in misionActual.steps)
        {
            if (!mapaPasos.ContainsKey(step.stepId))
            {
                mapaPasos.Add(step.stepId, step);
            }
        }

        if (tituloObjectivoActual != null)
            tituloObjectivoActual.text = "";

        if (textoObjetivoActual != null)
            textoObjetivoActual.text = "";

        MostrarPaso(misionActual.entry);
        ActualizarElementosEscena();
    }

    public void MostrarPaso(string stepId)
    {
        if (string.IsNullOrEmpty(stepId) || !mapaPasos.ContainsKey(stepId))
        {
            FinalizarMision();
            return;
        }

        StepActualId = stepId;

        columnaObjetivo.SetActive(false);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetCursorState(false, true);
        }

        pasoActual = mapaPasos[stepId];
        ActualizarVentanaVecino();
        ActualizarElementosEscena();

        panelDecisiones.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        PlayerController.Instance.moveAction.Disable();
        PlayerController.Instance.lookAction.Disable();
        PlayerController.Instance.CreateCheckpointAction.Disable();
        PlayerController.Instance.RespawnAction.Disable();
        titleText.text = pasoActual.objectiveTitle;
        descriptionText.text = pasoActual.objectiveDescription;

        for (int i = 0; i < decisionButtons.Length; i++)
        {
            if (i < pasoActual.decisions.Count)
            {
                DecisionData decision = pasoActual.decisions[i];
                Button btn = decisionButtons[i];

                btn.gameObject.SetActive(true);

                TextMeshProUGUI textoBoton = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (textoBoton != null)
                {
                    textoBoton.text = decision.decisionDescription;
                }

                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => SeleccionarDecision(decision));
            }
            else
            {
                decisionButtons[i].gameObject.SetActive(false);
            }
        }
    }

    private void SeleccionarDecision(DecisionData decision)
    {
        Debug.Log("Botón pulsado: " + decision.decisionId);
        if (decision.effects != null)
        {
            foreach (EffectData efecto in decision.effects)
            {
                flagsEstado[efecto.flag] = efecto.value;
            }
        }
        
        if (decision.endGame)
        {
            EndGame();
            return;
        }

        if (tituloObjectivoActual != null && pasoActual != null)
        {
            tituloObjectivoActual.text = pasoActual.objectiveTitle;
        }

        if (textoObjetivoActual != null)
        {
            textoObjetivoActual.text = decision.decisionDisplayedText;
        }

        pasoSiguienteId = decision.next;
        DecisionActualId = decision.decisionId;
        decisionesPorPaso[pasoActual.stepId] = decision.decisionId;
        // Prepara el vehiculo antes de colocar y activar el siguiente punto de contacto.
        ActualizarElementosEscena();
        ActualizarObjetivosDeDecision(pasoActual, DecisionActualId);
        PosicionarEquiposPasoOcho();
        if (pasoActual.stepId == "step_valoracio_treball_interior" && equipoInterior != null) equipoInterior.PrepararDecision();
        if (pasoActual.stepId == "step_seguretat_inicial") PrepararObjetivosSeguridad(DecisionActualId);
        if (pasoActual.stepId == "step_definir_pai" && textoObjetivoActual != null)
            textoObjetivoActual.text = "Parla amb el bomber per comunicar-li l’ordre de prioritats";
        if (objetivoCompartido != null)
        {
            objetivoCompartido.gameObject.SetActive(false);
            if (decision.teObjectiu && pasoActual.stepId != "step_seguretat_inicial")
            {
                objetivoCompartido.decisionIdObjetivo = decision.decisionId;
                objetivoCompartido.transform.localPosition = PosicionTrigger(pasoActual, decision);
                objetivoCompartido.gameObject.SetActive(true);
            }
        }
        if (pasoActual.stepId == "step_emplacament_autoescala" && decision.teObjectiu)
            IniciarLlegadaAutoescala();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
        PlayerController.Instance.lookAction.Enable();
        PlayerController.Instance.moveAction.Enable();
        PlayerController.Instance.CreateCheckpointAction.Enable();
        PlayerController.Instance.RespawnAction.Enable();
        panelDecisiones.SetActive(false);
        columnaObjetivo.SetActive(true);
    }

    public string ObtenerDecisionDePaso(string stepId)
    {
        if (string.IsNullOrEmpty(stepId)) return null;
        return decisionesPorPaso.TryGetValue(stepId, out string decision) ? decision : null;
    }

    private bool PoliciaDisponible()
    {
        return cochePolicia != null && policiasCalle != null && policiasCalle.Length >= 2 &&
               barrerasCalle != null && barrerasCalle.Length >= 2 &&
               policiasCalle[0] != null && policiasCalle[1] != null && barrerasCalle[0] != null && barrerasCalle[1] != null;
    }

    private void ConfigurarPuntosPolicia(bool automaticos)
    {
        foreach (ObjectiveTrigger punto in new[] { accesoSeguridadDelante, accesoSeguridadDetras })
        {
            if (punto == null) continue;
            punto.gestionadoPorPolicia = automaticos;
            Renderer visual = punto.GetComponent<Renderer>();
            if (visual != null) visual.enabled = !automaticos;
        }
    }

    private void DetenerPolicias()
    {
        for (int i = 0; i < rutasPolicia.Length; i++)
        {
            if (rutasPolicia[i] != null)
                StopCoroutine(rutasPolicia[i]);
            
            rutasPolicia[i] = null;

            if (policiasCalle != null && i < policiasCalle.Length && policiasCalle[i] != null)
            {
                NavMeshAgent agente = policiasCalle[i].GetComponent<NavMeshAgent>();

                if (agente != null && agente.isActiveAndEnabled && agente.isOnNavMesh)
                    agente.ResetPath();
            }
        }
    }

    private void OcultarPolicias()
    {
        DetenerPolicias();
        if (cochePolicia != null) cochePolicia.SetActive(false);
        for (int i = 0; i < 2; i++)
        {
            if (policiasCalle != null && i < policiasCalle.Length && policiasCalle[i] != null)
                policiasCalle[i].gameObject.SetActive(false);
            if (barrerasCalle != null && i < barrerasCalle.Length && barrerasCalle[i] != null)
                barrerasCalle[i].SetActive(false);
            fasesPolicia[i] = 0;
        }
    }

    private void ReiniciarPolicias()
    {
        OcultarPolicias();
        ConfigurarPuntosPolicia(false);
    }

    private void IniciarPolicias()
    {
        if (!PoliciaDisponible()) return;

        OcultarPolicias();
        cochePolicia.SetActive(true);

        for (int i = 0; i < 2; i++)
        {
            /*
            if (salidasPolicia == null || salidasPolicia.Length <= i || salidasPolicia[i] == null ||
                modelosPolicia == null || modelosPolicia.Length <= i || modelosPolicia[i] == null)
            {
                Debug.LogWarning("Falta asignar la salida o el modelo del policía " + i, this);
                continue;
            }*/

            Transform policia = policiasCalle[i];
            NavMeshAgent agente = policia.GetComponent<NavMeshAgent>();

            /*
            if (agente == null)
            {
                Debug.LogWarning("El policía " + policia.name + " necesita un NavMeshAgent.", policia);
                continue;
            }*/

            // Posicionamos al policía antes de activarlo.
            policia.position = salidasPolicia[i].position;

            Vector3 escalaNormal = escalaPoliciaOriginal[i];

            modelosPolicia[i].localScale = new Vector3(escalaNormal.x, escalaNormal.y * escalaInicialPolicia, escalaNormal.z);

            policia.gameObject.SetActive(true);

            /*
            if (!agente.isOnNavMesh)
            {
                Debug.LogWarning("El policía " + policia.name + " no está sobre la NavMesh. Revisa su punto de salida.", policia);
                continue;
            }*/

            fasesPolicia[i] = 0;
            rutasPolicia[i] = StartCoroutine(MoverPolicia(i));
        }
    }

    private Vector3 DestinoPolicia(int indice, int fase)
    {
        Vector3 coche = cochePolicia.transform.position;
        float lado = indice == 0 ? -1f : 1f;
        float altura = coche.y + 1f;
        Transform barrera = barrerasCalle[indice].transform;
        float aceraX = barrera.position.x + Mathf.Abs(barrera.lossyScale.x) * 0.5f + 1.6f;
        switch (fase)
        {
            case 0: return coche + new Vector3(lado * 1.8f, 1f, 0.2f);
            case 1: return new Vector3(coche.x + lado * 1.8f, altura, coche.z - 3.3f);
            case 2: return new Vector3(aceraX, altura, coche.z - 3.3f);
            default: return new Vector3(aceraX, altura, barrera.position.z);
        }
    }

    private IEnumerator MoverPolicia(int indice)
    {
        // Permite que los objetivos terminen de restaurarse
        // antes de que un policía complete ninguno.
        yield return null;

        Transform policia = policiasCalle[indice];
        NavMeshAgent agente = policia.GetComponent<NavMeshAgent>();

        Transform[] ruta = indice == 0 ? rutaPoliciaDelante : rutaPoliciaDetras;

        if (agente == null || !agente.isActiveAndEnabled || !agente.isOnNavMesh)
        {
            //Debug.LogWarning("El policía no tiene un agente activo sobre la NavMesh.", policia);

            rutasPolicia[indice] = null;
            yield break;
        }

        if (ruta == null || ruta.Length != 2)
        {
            Debug.LogWarning("La ruta del policía debe tener dos puntos.", policia);

            rutasPolicia[indice] = null;
            yield break;
        }

        agente.isStopped = false;

        while (fasesPolicia[indice] < ruta.Length)
        {
            int fase = fasesPolicia[indice];
            Transform punto = ruta[fase];

            if (punto == null)
            {
                //Debug.LogWarning("Falta asignar el punto " + fase + " de la ruta del policía " + policia.name, policia);

                rutasPolicia[indice] = null;
                yield break;
            }

            if (!NavMesh.SamplePosition(punto.position, out NavMeshHit destino, 1f, agente.areaMask))
            {
                //Debug.LogWarning("El punto " + punto.name + " no está cerca de la NavMesh.", punto);

                rutasPolicia[indice] = null;
                yield break;
            }

            NavMeshPath camino = new NavMeshPath();

            if (!agente.CalculatePath(destino.position, camino) || camino.status != NavMeshPathStatus.PathComplete)
            {
                //Debug.LogWarning("El policía " + policia.name + " no puede llegar a " + punto.name, policia);

                rutasPolicia[indice] = null;
                yield break;
            }

            if (!agente.SetDestination(destino.position))
            {
                //Debug.LogWarning("No se ha podido iniciar la ruta del policía.", policia);

                rutasPolicia[indice] = null;
                yield break;
            }

            // Esperar a que Unity calcule la ruta.
            yield return null;

            while (agente.pathPending)
                yield return null;

            while (agente.isActiveAndEnabled && agente.isOnNavMesh && agente.pathStatus == NavMeshPathStatus.PathComplete &&
                   agente.remainingDistance > agente.stoppingDistance + 0.05f)
            {
                if (fase == 0 && modelosPolicia[indice] != null)
                {
                    float distanciaTotal = Vector3.Distance(salidasPolicia[indice].position, destino.position);

                    float distanciaRestante = Vector3.Distance(policia.position, destino.position);

                    float progreso = distanciaTotal > 0.01f ? 1f - Mathf.Clamp01(distanciaRestante / distanciaTotal) : 1f;

                    Vector3 escalaNormal = escalaPoliciaOriginal[indice];

                    modelosPolicia[indice].localScale = new Vector3(escalaNormal.x, escalaNormal.y * Mathf.Lerp(escalaInicialPolicia, 
                        1f, progreso), escalaNormal.z);
                }

                yield return null;
            }

            if (!agente.isActiveAndEnabled ||
                !agente.isOnNavMesh ||
                agente.pathStatus != NavMeshPathStatus.PathComplete)
            {
                Debug.LogWarning("El policía no ha podido completar su ruta.", policia);

                rutasPolicia[indice] = null;
                yield break;
            }

            modelosPolicia[indice].localScale = escalaPoliciaOriginal[indice];
            fasesPolicia[indice]++;
        }

        agente.ResetPath();

        barrerasCalle[indice].SetActive(true);
        rutasPolicia[indice] = null;

        ObjectiveTrigger objetivo = indice == 0 ? accesoSeguridadDelante : accesoSeguridadDetras;

        if (objetivo != null)
            objetivo.CompletarPorPolicia();
    }

    private void GuardarPolicias(MissionCheckpointState estado)
    {
        if (!PoliciaDisponible()) return;
        estado.cochePoliciaActivo = cochePolicia.activeSelf;
        estado.policiasActivos = new bool[2];
        estado.posicionesPolicias = new Vector3[2];
        estado.rotacionesPolicias = new Quaternion[2];
        estado.escalasPolicias = new Vector3[2];
        estado.barrerasActivas = new bool[2];
        estado.fasesPolicias = new int[2];
        for (int i = 0; i < 2; i++)
        {
            estado.policiasActivos[i] = policiasCalle[i].gameObject.activeSelf;
            estado.posicionesPolicias[i] = policiasCalle[i].position;
            estado.rotacionesPolicias[i] = policiasCalle[i].rotation;
            estado.escalasPolicias[i] = modelosPolicia[i].localScale;
            estado.barrerasActivas[i] = barrerasCalle[i].activeSelf;
            estado.fasesPolicias[i] = fasesPolicia[i];
        }
    }

    private void RestaurarPolicias(MissionCheckpointState estado)
    {
        if (!PoliciaDisponible() || estado.policiasActivos == null || estado.policiasActivos.Length < 2 ||
            estado.posicionesPolicias == null || estado.posicionesPolicias.Length < 2 ||
            estado.rotacionesPolicias == null || estado.rotacionesPolicias.Length < 2 ||
            estado.escalasPolicias == null || estado.escalasPolicias.Length < 2 ||
            estado.barrerasActivas == null || estado.barrerasActivas.Length < 2 ||
            estado.fasesPolicias == null || estado.fasesPolicias.Length < 2) 
            return;

        DetenerPolicias();
        cochePolicia.SetActive(estado.cochePoliciaActivo);
        for (int i = 0; i < 2; i++)
        {
            Transform policia = policiasCalle[i];
            NavMeshAgent agente = policia.GetComponent<NavMeshAgent>();

            policia.gameObject.SetActive(false);
            policia.position = estado.posicionesPolicias[i];
            policia.rotation = estado.rotacionesPolicias[i];

            modelosPolicia[i].localScale = estado.escalasPolicias[i];

            policia.gameObject.SetActive(estado.policiasActivos[i]);

            if (estado.policiasActivos[i] && agente != null)
            {
                if (!agente.isOnNavMesh || !agente.Warp(estado.posicionesPolicias[i]))
                {
                    Debug.LogWarning("No se ha podido restaurar al policía sobre la NavMesh.", policia);
                }

                policia.rotation = estado.rotacionesPolicias[i];
            }

            barrerasCalle[i].SetActive(estado.barrerasActivas[i]);
            fasesPolicia[i] = Mathf.Clamp(estado.fasesPolicias[i], 0, 2);
            if (StepActualId == "step_seguretat_inicial" && DecisionActualId == "d5_seguretat_completa" &&
                estado.policiasActivos[i] && !estado.barrerasActivas[i])
                rutasPolicia[i] = StartCoroutine(MoverPolicia(i));
        }
    }

    private void PrepararObjetivosSeguridad(string decision)
    {
        if (grupoSeguridad == null || accesoSeguridadDelante == null || accesoSeguridadDetras == null || ordenSuministros == null) return;
        bool cerrarDetras = decision != "d5_balisat_davant";
        bool cortarSuministros = decision != "d5_gas_companyia";
        bool policia = decision == "d5_seguretat_completa" && PoliciaDisponible();
        ConfigurarPuntosPolicia(policia);
        var objetivos = new List<ObjectiveTrigger> { accesoSeguridadDelante };
        if (cerrarDetras) objetivos.Add(accesoSeguridadDetras);
        if (cortarSuministros) objetivos.Add(ordenSuministros);
        grupoSeguridad.PrepararDecision(decision, objetivos.ToArray());
        if (policia) IniciarPolicias();
        else OcultarPolicias();
        if (bomberoSuministros != null) bomberoSuministros.SetActive(cortarSuministros);
        if (ordenSuministros.TryGetComponent(out DialogueTrigger dialogo)) dialogo.RestaurarUsado(false);
    }

    // La puerta se mueve junto con el prefab, sin usar el volumen completo del camion.
    private bool TryObtenerPuertaAutobomba(out Vector3 posicion)
    {
        posicion = Vector3.zero;
        if (autobomba == null || !autobomba.activeInHierarchy) return false;
        if (cabinaAutobomba == null)
        {
            foreach (Renderer pieza in autobomba.GetComponentsInChildren<Renderer>())
            {
                string nombre = pieza.name.ToLowerInvariant();
                if (nombre == "cabina") cabinaAutobomba = pieza;
                if (distintivoPuertaAutobomba == null && nombre.Contains("pegatina bombers") && !nombre.Contains("frontal"))
                    distintivoPuertaAutobomba = pieza;
            }
        }
        if (cabinaAutobomba == null) return false;
        Bounds cabina = cabinaAutobomba.bounds;
        // El lateral izquierdo del modelo corresponde a la puerta del conductor.
        posicion = new Vector3(cabina.min.x - 0.7f, autobomba.transform.position.y,
            distintivoPuertaAutobomba != null ? distintivoPuertaAutobomba.bounds.center.z : cabina.center.z);
        return true;
    }

    // El objetivo compartido se situa donde se realiza la accion elegida.
    private Vector3 PosicionTrigger(StepData paso, DecisionData decision)
    {
        Vector3 posicion = decision.posicioObjectiu;
        if (paso == null || objetivoCompartido == null) return posicion;
        Transform padre = objetivoCompartido.transform.parent;
        Vector3 mundo = padre != null ? padre.TransformPoint(posicion) : posicion;

        if ((paso.stepId == "step_emplacament_autoescala" ||
             decision.decisionId == "d6_rescat_immediat_aea") && autoescala != null)
        {
            Vector3 puntoAutoescala = PosicionJuntoAutoescala();
            mundo.x = puntoAutoescala.x;
            mundo.z = puntoAutoescala.z;
        }
        else if ((paso.stepId == "step_seguretat_inicial" ||
                 decision.decisionId == "d6_acabar_pai_primer") && bomberoSeguridad != null)
        {
            mundo.x = bomberoSeguridad.position.x + 3f;
            mundo.z = bomberoSeguridad.position.z;
        }
        else if (vecinoDecisionSeis != null &&
                 (decision.decisionId == "d6_rescat_escala_interior" ||
                  decision.decisionId == "d6_fer_esperar_victima"))
        {
            // Punto provisional en la calle frente al edificio, a nivel del jugador.
            mundo.x = vecinoDecisionSeis.transform.position.x +
                      (decision.decisionId == "d6_rescat_escala_interior" ? 5f : 0f);
            mundo.z = vecinoDecisionSeis.transform.position.z - 4f;
        }
        if (paso.stepId == "step_emplacament_autoescala" || paso.stepId == "step_seguretat_inicial" ||
            paso.stepId == "step_victima_finestra")
            mundo = SituarFueraZonaCaliente(mundo, 1.5f);
        return padre != null ? padre.InverseTransformPoint(mundo) : mundo;
    }

    // Los objetivos previos se mantienen fuera del radi i del interior.
    private Vector3 SituarFueraZonaCaliente(Vector3 punto, float margen)
    {
        return zonaCaliente != null ? zonaCaliente.PuntoExterior(punto, margen) : punto;
    }

    // Selecciona un lateral de la cabina de la autoescala alejado de la autobomba.
    private Vector3 PosicionJuntoAutoescala()
    {
        Vector3 punto = autoescala.transform.position + Vector3.right * 3.5f;
        Renderer cabina = null;
        if (autoescalaExtendida != null && autoescalaExtendida.gameObject.activeInHierarchy)
            cabina = autoescalaExtendida.GetComponent<Renderer>();
        else if (autoescalaPlegada != null)
        {
            Transform pieza = autoescalaPlegada.Find("Armature/Bone/cabina.001");
            if (pieza != null) cabina = pieza.GetComponent<Renderer>();
        }
        if (cabina == null || !cabina.gameObject.activeInHierarchy) return punto;

        Bounds limites = cabina.bounds;
        float derecha = limites.max.x + 1.5f;
        float izquierda = limites.min.x - 1.5f;
        float xAutobomba = autobomba != null ? autobomba.transform.position.x : limites.center.x;
        punto.x = Mathf.Abs(derecha - xAutobomba) >= Mathf.Abs(izquierda - xAutobomba) ? derecha : izquierda;
        punto.z = limites.center.z;
        return punto;
    }

    // Se llama al elegir la decision o restaurar el checkpoint.
    private void PosicionarEquiposPasoOcho()
    {
        if (StepActualId != "step_valoracio_treball_interior") return;
        if (DecisionActualId == "d8_obrir_finestres_aea" && bomberoAutoescalaD8 != null &&
            autoescala != null && autoescala.activeInHierarchy)
        {
            Vector3 posicion = PosicionJuntoAutoescala();
            if (bomberoSeguridad != null) posicion.y = bomberoSeguridad.position.y;
            bomberoAutoescalaD8.position = SituarFueraZonaCaliente(posicion, 3f);
        }
        if (DecisionActualId == "d8_atac_defensiu_esperar" && bomberoAutobombaD8 != null &&
            TryObtenerPuertaAutobomba(out Vector3 puerta))
        {
            puerta.x -= 2f;
            if (bomberoSeguridad != null) puerta.y = bomberoSeguridad.position.y;
            bomberoAutobombaD8.position = SituarFueraZonaCaliente(puerta, 3f);
        }
    }

    private void ActualizarObjetivosDeDecision(StepData paso, string decisionSeleccionada)
    {
        if (paso == null || paso.decisions == null) return;

        HashSet<string> decisionesDelPaso = new HashSet<string>();
        foreach (DecisionData decision in paso.decisions)
        {
            if (!string.IsNullOrWhiteSpace(decision.decisionId))
                decisionesDelPaso.Add(decision.decisionId.Trim());
        }

        ObjectiveTrigger[] puntos = FindObjectsByType<ObjectiveTrigger>(FindObjectsInactive.Include);
        ObjectiveGroup[] grupos = FindObjectsByType<ObjectiveGroup>(FindObjectsInactive.Include);

        foreach (ObjectiveGroup grupo in grupos)
        {
            string id = grupo.decisionIdObjetivo?.Trim();
            if (!string.IsNullOrEmpty(id) && decisionesDelPaso.Contains(id))
                grupo.SetActivo(id == decisionSeleccionada.Trim());
        }

        foreach (ObjectiveTrigger punto in puntos)
        {
            if (punto.grupoPadre != null || punto.GetComponentInParent<ObjectiveGroup>(true) != null) continue;
            string id = punto.decisionIdObjetivo?.Trim();
            if (!string.IsNullOrEmpty(id) && decisionesDelPaso.Contains(id))
                punto.gameObject.SetActive(id == decisionSeleccionada.Trim());
        }
    }
    public void AvanzarAlSiguientePaso()
    {
        StepActualId = pasoSiguienteId;
        DecisionActualId = "";
        ActualizarVentanaVecino();
        ActualizarElementosEscena();

        if (StepActualId == "step_reconeixement_inicial")
        {
            if (textoObjetivoActual != null)
                textoObjetivoActual.text = "Parla amb el ve\u00ed per continuar";
        }
        else if (StepActualId == "step_emplacament_autobomba")
        {
            if (tituloObjectivoActual != null && mapaPasos.TryGetValue(StepActualId, out StepData siguientePaso))
                tituloObjectivoActual.text = siguientePaso.objectiveTitle;
            if (textoObjetivoActual != null)
                textoObjetivoActual.text = "Col\u00b7loca l'autobomba per poder usar l'hidrant";
        }
        else if (StepActualId == "step_valoracio_treball_interior")
        {
            if (equipoInterior != null) equipoInterior.Reiniciar();
            ReiniciarDialogosPasoOcho();
            if (tituloObjectivoActual != null && mapaPasos.TryGetValue(StepActualId, out StepData pasoInterior))
                tituloObjectivoActual.text = pasoInterior.objectiveTitle;
            if (textoObjetivoActual != null)
                textoObjetivoActual.text = "Ves al punt de valoraci\u00f3 fora del radi de seguretat";
        }
        else if (StepActualId == "step_emplacament_autoescala" ||
                 StepActualId == "step_seguretat_inicial" || StepActualId == "step_victima_finestra" ||
                 StepActualId == "step_definir_pai" || StepActualId == "step_entrada_zona_calenta")
        {
            AbrirDecisionPendiente();
        }
        else if (textoObjetivoActual != null)
        {
            textoObjetivoActual.text = "Parla amb el responsable per continuar";
        }
    }

    private OpenableElement ObtenerVentanaPasoOcho()
    {
        if (ventanaVentilacionD8 != null) return ventanaVentilacionD8;
        GameObject edificio = GameObject.Find("Edifici");
        Transform ventana = edificio != null
            ? edificio.transform.Find("Apartaments/Planta 3/Apartament 1/Finestra petita lateral") : null;
        if (ventana != null) ventanaVentilacionD8 = ventana.GetComponent<OpenableElement>();
        return ventanaVentilacionD8;
    }

    public void RegistrarAccionDialogada(string decisionId)
    {
        if (StepActualId != "step_valoracio_treball_interior" || decisionId != "d8_obrir_finestres_aea") return;
        OpenableElement ventana = ObtenerVentanaPasoOcho();
        if (ventana != null) ventana.SetOpen(true);
        else Debug.LogWarning("No se ha encontrado la ventana provisional del paso 8.", this);
    }

    private void ReiniciarDialogosPasoOcho()
    {
        foreach (DialogueTrigger dialogo in FindObjectsByType<DialogueTrigger>(FindObjectsInactive.Include))
        {
            if (dialogo.stepIdRequerido != "step_valoracio_treball_interior") continue;
            dialogo.RestaurarUsado(false);
            dialogo.gameObject.SetActive(false);
        }
    }

    public void AbrirDecisionPendiente()
    {
        MostrarPaso(pasoSiguienteId);
    }

    private void FinalizarMision()
    {
        panelDecisiones.SetActive(false);

        if (tituloObjectivoActual != null)
        {
            tituloObjectivoActual.text = misionActual.title;
        }


        if (textoObjetivoActual != null)
        {
            textoObjetivoActual.text = "Missi� completada";
        }
    }

    public MissionCheckpointState CaptureCheckpointState()
    {
        if (misionActual == null || pasoActual == null)
            return null;

        MissionCheckpointState state = new MissionCheckpointState();

        state.missionData = misionActual;
        state.missionId = misionActual.missionId;
        state.stepId = pasoActual.stepId;
        state.currentStepId = StepActualId;
        state.nextStepId = pasoSiguienteId;
        state.decisionId = DecisionActualId;
        state.activeStepId = StepActualId;

        state.flags = new Dictionary<string, bool>(flagsEstado);
        state.decisionsByStep = new Dictionary<string, string>(decisionesPorPaso);

        state.objectiveTitle = tituloObjectivoActual.text;
        state.objectiveDescription = textoObjetivoActual.text;
        state.bomberoPrioridadesUsado = bomberoPrioridades != null && bomberoPrioridades.YaUsado;
        if (equipoInterior != null) equipoInterior.Guardar(state);
        OpenableElement ventanaD8 = ObtenerVentanaPasoOcho();
        state.ventanaD8Abierta = ventanaD8 != null && ventanaD8.IsOpen;
        state.vecinoConversacionUsado = vecinoConversacion != null && vecinoConversacion.YaUsado;
        DialogueTrigger bombero = bomberoSeguridad != null ? bomberoSeguridad.GetComponent<DialogueTrigger>() : null;
        state.bomberoConversacionUsado = bombero != null && bombero.YaUsado;
        GuardarPolicias(state);

        return state;
    }

    public void RestoreCheckpointState(MissionCheckpointState state)
    {
        if (state == null) return;
        CancelarViajeAutobomba();
        saltarMovimientoAlRestaurar = true;
        ubicacionAutobombaAplicada = null;
        CancelarLlegadaAutoescala();

        if (state.missionData == null)
        {
            Debug.LogError("No hay datos de misi�n guardados.");
            return;
        }

        // Recuperamos la misi�n original
        misionActual = state.missionData;

        // Reconstruimos el diccionario de pasos
        mapaPasos.Clear();

        foreach (StepData step in misionActual.steps)
        {
            if (!mapaPasos.ContainsKey(step.stepId))
            {
                mapaPasos.Add(step.stepId, step);
            }
        }

        // Recuperamos el paso anterior
        if (!mapaPasos.TryGetValue(state.stepId, out pasoActual))
        {
            Debug.LogError("No se encuentra el paso del checkpoint.");
            return;
        }

        pasoSiguienteId = state.nextStepId;
        StepActualId = state.activeStepId;
        DecisionActualId = state.decisionId;
        StepActualId = string.IsNullOrEmpty(state.currentStepId) ? state.stepId : state.currentStepId;
        ActualizarVentanaVecino();
        decisionesPorPaso = state.decisionsByStep != null
            ? new Dictionary<string, string>(state.decisionsByStep)
            : new Dictionary<string, string>();
        if (objetivoCompartido != null && pasoActual.decisions != null)
        {
            DecisionData restaurada = pasoActual.decisions.Find(d => d.decisionId == DecisionActualId);
            if (restaurada != null && restaurada.teObjectiu)
            {
                objetivoCompartido.decisionIdObjetivo = restaurada.decisionId;
                objetivoCompartido.transform.localPosition = PosicionTrigger(pasoActual, restaurada);
            }
        }

        // Recuperamos los flags
        flagsEstado.Clear();

        if (state.flags != null)
        {
            foreach (var flag in state.flags)
            {
                flagsEstado.Add(flag.Key, flag.Value);
            }
        }

        // Recuperamos el HUD
        tituloObjectivoActual.text = state.objectiveTitle;
        textoObjetivoActual.text = state.objectiveDescription;
        if (bomberoPrioridades != null) bomberoPrioridades.RestaurarUsado(state.bomberoPrioridadesUsado);
        OpenableElement ventanaD8 = ObtenerVentanaPasoOcho();
        if (ventanaD8 != null) ventanaD8.SetOpen(state.ventanaD8Abierta);
        if (StepActualId == "step_seguretat_inicial" && !string.IsNullOrEmpty(DecisionActualId))
            PrepararObjetivosSeguridad(DecisionActualId);
        else if (grupoSeguridad != null) grupoSeguridad.SetActivo(false);
        if (vecinoConversacion != null) vecinoConversacion.RestaurarUsado(state.vecinoConversacionUsado);
        DialogueTrigger bombero = bomberoSeguridad != null ? bomberoSeguridad.GetComponent<DialogueTrigger>() : null;
        if (bombero != null) bombero.RestaurarUsado(state.bomberoConversacionUsado);
        RestaurarPolicias(state);
        if (equipoInterior != null) equipoInterior.Restaurar(state);
        ActualizarElementosEscena();
        PosicionarEquiposPasoOcho();

        panelDecisiones.SetActive(false);
        columnaObjetivo.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;

        PlayerController.Instance.lookAction.Enable();
        PlayerController.Instance.moveAction.Enable();
        PlayerController.Instance.CreateCheckpointAction.Enable();
        PlayerController.Instance.RespawnAction.Enable();

        Debug.Log("Misi�n y paso del checkpoint restaurados: " + state.missionId + " / " + state.stepId);
    }

    public void PerderPorEntrarSolo()
    {
        if (!PartidaTerminada) EndGame();
    }

    private void EndGame()
    {
        panelDecisiones.SetActive(false);
        columnaObjetivo.SetActive(false);
        
        if (endGamePanel != null)
        {
            endGamePanel.SetActive(true);
        }
        
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        PlayerController.Instance.lookAction.Disable();
        PlayerController.Instance.moveAction.Disable();
        PlayerController.Instance.CreateCheckpointAction.Disable();
        PlayerController.Instance.RespawnAction.Disable();
    }
}