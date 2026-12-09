using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;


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
    private bool modeloAutoescalaPreparado;
    [Tooltip("Personaje visible durante la decision de la victima.")]
    public GameObject vecinoDecisionSeis;
    [Tooltip("Bombero junto al que se comunican las ordenes de seguridad.")]
    public Transform bomberoSeguridad;
    private string ubicacionAutobombaAplicada;
    private Renderer cabinaAutobomba;
    private Renderer distintivoPuertaAutobomba;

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
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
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
        ActualizarElementosEscena();
        if (autobomba == null || posicionesInicio == null || posicionesInicio.Length != 4 ||
            posicionesEmplazamiento == null || posicionesEmplazamiento.Length != 4) return;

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
            ubicacionAutobombaAplicada = null;
            if (trigger != null) trigger.decisionIdObjetivo = "";
            return;
        }
        if (ubicacionAutobombaAplicada != decision)
        {
            autobomba.transform.localPosition = inicio ? posicionesInicio[indice] : posicionesEmplazamiento[indice];
            ubicacionAutobombaAplicada = decision;
        }
        if (trigger != null)
            trigger.decisionIdObjetivo = inicio && decision == "d1_parar_abans_volta" ? "" : decision;
        if (!autobomba.activeSelf) autobomba.SetActive(true);
        BoxCollider puerta = autobomba.GetComponent<BoxCollider>();
        if (puerta != null && TryObtenerPuertaAutobomba(out Vector3 puntoPuerta))
            puerta.center = autobomba.transform.InverseTransformPoint(puntoPuerta);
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
        if (vecinoDecisionSeis != null)
        {
            bool mostrarVecino = StepActualId == "step_victima_finestra";
            if (vecinoDecisionSeis.activeSelf != mostrarVecino) vecinoDecisionSeis.SetActive(mostrarVecino);
        }

        if (autoescala == null) return;
        string decision = ObtenerDecisionDePaso("step_emplacament_autoescala");
        DecisionData ubicacion = null;
        if (!string.IsNullOrEmpty(decision) && mapaPasos.TryGetValue("step_emplacament_autoescala", out StepData paso) && paso.decisions != null)
            ubicacion = paso.decisions.Find(d => d.decisionId == decision && d.teObjectiu);

        bool mostrarAutoescala = ubicacion != null;
        if (mostrarAutoescala) autoescala.transform.localPosition = ubicacion.posicioObjectiu;
        if (autoescala.activeSelf != mostrarAutoescala) autoescala.SetActive(mostrarAutoescala);
        if (!mostrarAutoescala || modeloAutoescala == null) return;

        if (!modeloAutoescalaPreparado) PrepararModeloAutoescala();
        if (!modeloAutoescalaPreparado) return;

        bool rescate = ObtenerDecisionDePaso("step_victima_finestra") == "d6_rescat_immediat_aea";
        if (autoescalaPlegada.gameObject.activeSelf == rescate) autoescalaPlegada.gameObject.SetActive(!rescate);
        if (autoescalaExtendida.gameObject.activeSelf != rescate) autoescalaExtendida.gameObject.SetActive(rescate);
        if (rescate && vecinoDecisionSeis != null) AjustarEscaleraAlVecino();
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
        Transform piston = modelo.Find("cabina/trailer/base rotatoria/sop piston");
        if (piston != null) piston.gameObject.SetActive(false);
        rotacionOriginalEscalera = escaleraExtendida.localRotation;
        escalaOriginalEscalera = escaleraExtendida.localScale;
        modeloAutoescalaPreparado = true;
    }

    private void AjustarEscaleraAlVecino()
    {
        escaleraExtendida.localRotation = rotacionOriginalEscalera;
        escaleraExtendida.localScale = escalaOriginalEscalera;
        Vector3 origen = escaleraExtendida.position;
        Vector3 direccionActual = cestaExtendida.bounds.center - origen;
        Vector3 direccionObjetivo = vecinoDecisionSeis.transform.position - origen;
        if (direccionActual.sqrMagnitude < 0.0001f || direccionObjetivo.sqrMagnitude < 0.0001f) return;
        escaleraExtendida.rotation = Quaternion.FromToRotation(direccionActual, direccionObjetivo) * escaleraExtendida.rotation;
        escaleraExtendida.localScale = escalaOriginalEscalera * (direccionObjetivo.magnitude / direccionActual.magnitude);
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
        misionActual = JsonUtility.FromJson<MissionData>(jsonText);
        mapaPasos.Clear();
        flagsEstado.Clear();
        decisionesPorPaso.Clear();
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
        ActualizarObjetivosDeDecision(pasoActual, DecisionActualId);
        if (objetivoCompartido != null)
        {
            objetivoCompartido.gameObject.SetActive(false);
            if (decision.teObjectiu)
            {
                objetivoCompartido.decisionIdObjetivo = decision.decisionId;
                objetivoCompartido.transform.localPosition = PosicionTrigger(pasoActual, decision);
                objetivoCompartido.gameObject.SetActive(true);
            }
        }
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
        posicion = new Vector3(cabina.max.x + 1.25f, autobomba.transform.position.y,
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

        if (paso.stepId == "step_emplacament_autoescala" && TryObtenerPuertaAutobomba(out Vector3 puerta))
        {
            mundo.x = puerta.x;
            mundo.z = puerta.z;
        }
        else if ((paso.stepId == "step_seguretat_inicial" ||
                 decision.decisionId == "d6_acabar_pai_primer") && bomberoSeguridad != null)
        {
            mundo.x = bomberoSeguridad.position.x + 3f;
            mundo.z = bomberoSeguridad.position.z;
        }
        else if (decision.decisionId == "d6_rescat_immediat_aea" && autoescala != null)
        {
            Renderer cabina = null;
            if (autoescalaExtendida != null && autoescalaExtendida.gameObject.activeInHierarchy)
                cabina = autoescalaExtendida.GetComponent<Renderer>();
            else if (autoescalaPlegada != null)
            {
                Transform pieza = autoescalaPlegada.Find("Armature/Bone/cabina.001");
                if (pieza != null) cabina = pieza.GetComponent<Renderer>();
            }
            if (cabina != null && cabina.gameObject.activeInHierarchy)
            {
                Bounds limites = cabina.bounds;
                float ladoDerecho = limites.max.x + 1.5f;
                float ladoIzquierdo = limites.min.x - 1.5f;
                float xAutobomba = autobomba != null ? autobomba.transform.position.x : limites.center.x;
                mundo.x = Mathf.Abs(ladoDerecho - xAutobomba) >= Mathf.Abs(ladoIzquierdo - xAutobomba)
                    ? ladoDerecho : ladoIzquierdo;
                mundo.z = limites.center.z;
            }
            else
            {
                mundo.x = autoescala.transform.position.x + 3.5f;
                mundo.z = autoescala.transform.position.z;
            }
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
        return padre != null ? padre.InverseTransformPoint(mundo) : mundo;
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
            if (punto.esParteDeOrden || punto.grupoPadre != null || punto.GetComponentInParent<ObjectiveGroup>(true) != null) continue;
            string id = punto.decisionIdObjetivo?.Trim();
            if (!string.IsNullOrEmpty(id) && decisionesDelPaso.Contains(id))
                punto.gameObject.SetActive(id == decisionSeleccionada.Trim());
        }
    }
    public void AvanzarAlSiguientePaso()
    {
        StepActualId = pasoSiguienteId;
        DecisionActualId = "";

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
        else if (StepActualId == "step_emplacament_autoescala" ||
                 StepActualId == "step_seguretat_inicial" || StepActualId == "step_victima_finestra")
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
            textoObjetivoActual.text = "Missió completada";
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

        state.flags = new Dictionary<string, bool>(flagsEstado);
        state.decisionsByStep = new Dictionary<string, string>(decisionesPorPaso);

        state.objectiveTitle = tituloObjectivoActual.text;
        state.objectiveDescription = textoObjetivoActual.text;

        return state;
    }

    public void RestoreCheckpointState(MissionCheckpointState state)
    {
        if (state == null) return;

        if (state.missionData == null)
        {
            Debug.LogError("No hay datos de misión guardados.");
            return;
        }

        // Recuperamos la misión original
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
        DecisionActualId = state.decisionId;
        StepActualId = string.IsNullOrEmpty(state.currentStepId) ? state.stepId : state.currentStepId;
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

        panelDecisiones.SetActive(false);
        columnaObjetivo.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;

        PlayerController.Instance.lookAction.Enable();
        PlayerController.Instance.moveAction.Enable();
        PlayerController.Instance.CreateCheckpointAction.Enable();
        PlayerController.Instance.RespawnAction.Enable();

        Debug.Log("Misión y paso del checkpoint restaurados: " + state.missionId + " / " + state.stepId);
    }
}