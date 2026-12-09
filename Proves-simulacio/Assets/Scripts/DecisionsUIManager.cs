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


    public void IniciarMision(string jsonText)
    {
        misionActual = JsonUtility.FromJson<MissionData>(jsonText);
        mapaPasos.Clear();
        flagsEstado.Clear();
        decisionesPorPaso.Clear();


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
                grupo.gameObject.SetActive(id == decisionSeleccionada.Trim());
        }

        foreach (ObjectiveTrigger punto in puntos)
        {
            if (punto.esParteDeOrden || punto.GetComponentInParent<ObjectiveGroup>(true) != null) continue;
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