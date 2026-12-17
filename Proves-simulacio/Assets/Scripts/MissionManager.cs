using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MissionManager : MonoBehaviour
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

    internal bool restaurandoDespliegue;
    internal float progresoDespliegueRestaurado;

    [Tooltip("Espai lliure entre la cistella i la facana, en metres.")]
    [SerializeField] private float margenCestaVentana = 0.6f;

    [Header("Arribada de l'autoescala")]
    [Tooltip("Durada de l'arribada en segons.")]
    [SerializeField] internal float duracionLlegadaAutoescala = 3f;

    [Tooltip("Distancia inicial al llarg del carrer.")]
    [SerializeField] internal float distanciaLlegadaAutoescala = 15f;

    [Header("Trajecte de l'autobomba")]
    [SerializeField] internal float duracionViajeAutobomba = 3f;
    [SerializeField] internal float distanciaEntradaAutobomba = 30f;

    internal bool saltarMovimientoAlRestaurar;
    private Coroutine presentacionInicial;
    private bool mostrandoVistaInicial;

    public bool AutobombaEnMovimiento => vehicleManager != null && vehicleManager.AutobombaEnMovimiento;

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

    [Tooltip("Vecino con quien se habla tras completar el primer paso.")]
    public DialogueTrigger vecinoConversacion;

    internal PoliceManager policiaManager;
    internal string ubicacionAutobombaAplicada;

    internal HotZoneTrigger zonaCaliente;

    // Estado interno
    private MissionUIManager missionUIManager;
    internal GameManager gameManager;
    internal VehicleManager vehicleManager;
    internal MissionData misionActual;
    internal Dictionary<string, StepData> mapaPasos = new Dictionary<string, StepData>();
    internal Dictionary<string, bool> flagsEstado = new Dictionary<string, bool>();
    internal Dictionary<string, string> decisionesPorPaso = new Dictionary<string, string>();
    internal StepData pasoActual;
    internal string pasoSiguienteId;
    public string DecisionActualId { get; internal set; }
    public string StepActualId { get; internal set; }
    public static MissionManager Instance { get; private set; }

    [Header("Rutas NavMesh de la policia")]
    public Transform[] salidasPolicia = new Transform[2];
    public Transform[] rutaPoliciaDelante;
    public Transform[] rutaPoliciaDetras;
    public Transform[] modelosPolicia = new Transform[2];
    [Range(0.1f, 1f)] public float escalaInicialPolicia = 0.45f;
    [Header("End Game")]
    [SerializeField] private GameObject endGamePanel;
    public bool PartidaTerminada => endGamePanel != null && endGamePanel.activeSelf;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;


        missionUIManager = GetComponent<MissionUIManager>();
        if (missionUIManager == null) missionUIManager = gameObject.AddComponent<MissionUIManager>();
        vehicleManager = GetComponent<VehicleManager>();
        if (vehicleManager == null) vehicleManager = gameObject.AddComponent<VehicleManager>();
        vehicleManager.Configurar(this);
        gameManager = GetComponent<GameManager>();
        if (gameManager == null) gameManager = gameObject.AddComponent<GameManager>();
        zonaCaliente = FindFirstObjectByType<HotZoneTrigger>(FindObjectsInactive.Include);
        policiaManager = GetComponent<PoliceManager>();
        if (policiaManager == null) policiaManager = gameObject.AddComponent<PoliceManager>();
        policiaManager.Configurar(this, cochePolicia, policiasCalle, barrerasCalle,
            accesoSeguridadDelante, accesoSeguridadDetras, velocidadPolicia);
    }

    IEnumerator Start()
    {
        // El jugador inicializa primero la altura y la camara originales.
        yield return null;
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
        if (misionActual == null || mostrandoVistaInicial) return;
        if (autobomba == null || posicionesInicio == null || posicionesInicio.Length != 4 || posicionesEmplazamiento == null || posicionesEmplazamiento.Length != 4)
        {
            ActualizarElementosEscena();
            return;
        }

        bool inicio = (StepActualId == "step_arribada_vivenda" && !string.IsNullOrEmpty(DecisionActualId) && panelDecisiones != null && !panelDecisiones.activeInHierarchy) || StepActualId == "step_reconeixement_inicial" || (StepActualId == "step_emplacament_autobomba" && string.IsNullOrEmpty(DecisionActualId));

        string decision = ObtenerDecisionDePaso(inicio ? "step_arribada_vivenda" : "step_emplacament_autobomba");

        int indice = vehicleManager.IndiceAutobomba(decision);

        ObjectiveTrigger trigger = autobomba.GetComponent<ObjectiveTrigger>();

        if (indice < 0)
        {
            // Conserva la cabina visible mientras se presenta la primera decision.
            if (StepActualId == "step_arribada_vivenda" && panelDecisiones != null &&
                panelDecisiones.activeInHierarchy && autobomba.activeSelf)
            {
                ActualizarElementosEscena();
                return;
            }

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

            bool decisionDeVehiculo = !string.IsNullOrEmpty(DecisionActualId) && (StepActualId == "step_arribada_vivenda" || StepActualId == "step_emplacament_autobomba") && (panelDecisiones == null || !panelDecisiones.activeInHierarchy);

            if (decisionDeVehiculo && !saltarMovimientoAlRestaurar)
                vehicleManager.IniciarViajeAutobomba(destino, !estabaVisible);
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

        if (puerta != null && vehicleManager.TryObtenerPuertaAutobomba(out Vector3 puntoPuerta)) puerta.center = autobomba.transform.InverseTransformPoint(HotZoneTrigger.SituarFueraZonaCaliente(zonaCaliente, puntoPuerta, 2f));

        if (objetivoCompartido != null && objetivoCompartido.gameObject.activeSelf && pasoActual != null && pasoActual.decisions != null && !string.IsNullOrEmpty(DecisionActualId))
        {
            DecisionData decisionActiva = pasoActual.decisions.Find(d => d.decisionId == DecisionActualId);

            if (decisionActiva != null && decisionActiva.teObjectiu)
                objetivoCompartido.transform.localPosition = gameManager.PosicionTrigger(pasoActual, decisionActiva, this);
        }
    }

    internal void ActualizarElementosEscena()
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
            bool mostrarBombero = StepActualId == "step_seguretat_inicial" && !string.IsNullOrEmpty(DecisionActualId) && DecisionActualId != "d5_gas_companyia";
            if (bomberoSuministros.activeSelf != mostrarBombero) bomberoSuministros.SetActive(mostrarBombero);
        }

        if (vecinoDecisionSeis != null)
        {
            bool mostrarVecino = StepActualId == "step_seguretat_inicial" || StepActualId == "step_victima_finestra";
            if (vecinoDecisionSeis.activeSelf != mostrarVecino) vecinoDecisionSeis.SetActive(mostrarVecino);
        }

        if (autoescala == null) return;

        string decision = ObtenerDecisionDePaso("step_emplacament_autoescala");

        DecisionData ubicacion = null;
        if (!string.IsNullOrEmpty(decision) && mapaPasos.TryGetValue("step_emplacament_autoescala", out StepData paso) && paso.decisions != null) ubicacion = paso.decisions.Find(d => d.decisionId == decision && d.teObjectiu);

        bool mostrarAutoescala = ubicacion != null;

        if (mostrarAutoescala && !vehicleManager.AutoescalaEnMovimiento)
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

        if (vehicleManager.AutoescalaEnMovimiento) return;

        if (!vehicleManager.ModeloAutoescalaPreparado) vehicleManager.PrepararModeloAutoescala();

        if (!vehicleManager.ModeloAutoescalaPreparado) return;

        vehicleManager.SepararVehiculosSiEsNecesario(decision);

        bool rescate = ObtenerDecisionDePaso("step_victima_finestra") == "d6_rescat_immediat_aea";
        vehicleManager.DespliegueAutoescala.ConfigurarRescate(rescate,
            ventanaVecino != null ? ventanaVecino.transform : null,
            vecinoDecisionSeis != null ? vecinoDecisionSeis.transform : null,
            margenCestaVentana, restaurandoDespliegue, progresoDespliegueRestaurado);
    }

    public void IniciarMision(string jsonText)
    {
        if (presentacionInicial != null) StopCoroutine(presentacionInicial);
        presentacionInicial = null;
        mostrandoVistaInicial = false;
        vehicleManager.CancelarViajeAutobomba();
        policiaManager.ReiniciarPolicias();
        saltarMovimientoAlRestaurar = false;
        ubicacionAutobombaAplicada = null;
        DecisionActualId = "";
        vehicleManager.CancelarLlegadaAutoescala();
        if (vehicleManager.DespliegueAutoescala != null) vehicleManager.DespliegueAutoescala.Reiniciar();
        misionActual = JsonUtility.FromJson<MissionData>(jsonText);
        mapaPasos.Clear();
        flagsEstado.Clear();
        decisionesPorPaso.Clear();
        if (bomberoPrioridades != null) bomberoPrioridades.RestaurarUsado(false);
        if (equipoInterior != null) equipoInterior.Reiniciar();
        gameManager.ReiniciarDialogosPasoOcho();
        OpenableElement ventanaD8 = gameManager.ObtenerVentanaPasoOcho();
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

        if (misionActual.entry == "step_arribada_vivenda" && autobomba != null &&
            posicionesInicio != null && posicionesInicio.Length > 0 && PlayerController.Instance != null)
        {
            vehicleManager.PrepararVistaInicial(posicionesInicio[0]);
            presentacionInicial = StartCoroutine(MostrarDecisionTrasVistaInicial());
        }
        else
        {
            MostrarPaso(misionActual.entry);
            ActualizarElementosEscena();
        }
    }

    private IEnumerator MostrarDecisionTrasVistaInicial()
    {
        mostrandoVistaInicial = true;
        panelDecisiones.SetActive(false);
        columnaObjetivo.SetActive(false);
        gameManager.BloquearAcciones();
        Cursor.visible = false;
        yield return new WaitForSecondsRealtime(1f);
        mostrandoVistaInicial = false;
        presentacionInicial = null;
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
        gameManager.ActualizarVentanaVecino(this);
        ActualizarElementosEscena();

        missionUIManager.MostrarOpciones(pasoActual, panelDecisiones, titleText, descriptionText, decisionButtons, SeleccionarDecision);
    }

    private void SeleccionarDecision(DecisionData decision)
    {
        Debug.Log("Bot�n pulsado: " + decision.decisionId);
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
        gameManager.PosicionarEquiposPasoOcho(this);

        if (pasoActual.stepId == "step_valoracio_treball_interior" && equipoInterior != null) equipoInterior.PrepararDecision();

        if (pasoActual.stepId == "step_seguretat_inicial") policiaManager.PrepararObjetivosSeguridad(DecisionActualId);

        if (pasoActual.stepId == "step_definir_pai" && textoObjetivoActual != null)
            textoObjetivoActual.text = "Parla amb el bomber per comunicar-li l’ordre de prioritats";

        if (objetivoCompartido != null)
        {
            objetivoCompartido.gameObject.SetActive(false);
            if (decision.teObjectiu && pasoActual.stepId != "step_seguretat_inicial")
            {
                objetivoCompartido.decisionIdObjetivo = decision.decisionId;
                objetivoCompartido.transform.localPosition = gameManager.PosicionTrigger(pasoActual, decision, this);
                objetivoCompartido.gameObject.SetActive(true);
            }
        }
        if (pasoActual.stepId == "step_emplacament_autoescala" && decision.teObjectiu)
            vehicleManager.IniciarLlegadaAutoescala();

        gameManager.DesbloquearAcciones();
        panelDecisiones.SetActive(false);
        columnaObjetivo.SetActive(true);
    }

    public string ObtenerDecisionDePaso(string stepId)
    {
        if (string.IsNullOrEmpty(stepId)) return null;
        return decisionesPorPaso.TryGetValue(stepId, out string decision) ? decision : null;
    }

    public void AvanzarAlSiguientePaso()
    {
        StepActualId = pasoSiguienteId;
        DecisionActualId = "";
        gameManager.ActualizarVentanaVecino(this);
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
            gameManager.ReiniciarDialogosPasoOcho();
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

    public void PerderPorEntrarSolo()
    {
        if (!PartidaTerminada) EndGame();
    }

    private void EndGame() => gameManager.TerminarPartida(panelDecisiones, columnaObjetivo, endGamePanel);
    internal void ActualizarObjetivosDeDecision(StepData paso, string decisionSeleccionada)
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

}