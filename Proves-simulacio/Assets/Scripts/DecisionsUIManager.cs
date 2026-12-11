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
    public bool endGame;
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
    private StepData pasoActual;
    private string pasoSiguienteId;
    public string DecisionActualId { get; private set; }
    public string StepActualId { get; private set; }

    public static DecisionsUIManager Instance { get; private set; }

    [Header("End Game")]
    [SerializeField] private GameObject endGamePanel;

    void Awake()
    {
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
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
        PlayerController.Instance.lookAction.Enable();
        PlayerController.Instance.moveAction.Enable();
        PlayerController.Instance.CreateCheckpointAction.Enable();
        PlayerController.Instance.RespawnAction.Enable();
        panelDecisiones.SetActive(false);
        columnaObjetivo.SetActive(true);
    }

    public void AvanzarAlSiguientePaso()
    {
        StepActualId = pasoSiguienteId;
        DecisionActualId = "";

        if (textoObjetivoActual != null)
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

    public MissionCheckpointState CaptureCheckpointState()
    {
        if (misionActual == null || pasoActual == null)
            return null;

        MissionCheckpointState state = new MissionCheckpointState();

        state.missionData = misionActual;
        state.missionId = misionActual.missionId;
        state.stepId = pasoActual.stepId;
        state.nextStepId = pasoSiguienteId;
        state.decisionId = DecisionActualId;

        state.flags = new Dictionary<string, bool>(flagsEstado);

        state.objectiveTitle = tituloObjectivoActual.text;
        state.objectiveDescription = textoObjetivoActual.text;

        return state;
    }

    public void RestoreCheckpointState(MissionCheckpointState state)
    {
        if (state == null) return;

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
        DecisionActualId = state.decisionId;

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

        Debug.Log("Misi�n y paso del checkpoint restaurados: " + state.missionId + " / " + state.stepId);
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