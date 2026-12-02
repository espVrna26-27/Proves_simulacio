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
    private StepData pasoActual;
    private string pasoSiguienteId;
    public string DecisionActualId { get; private set; }
    public string StepActualId { get; private set; }

    public static DecisionsUIManager Instance { get; private set; }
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
            textoObjetivoActual.text = "Missió completada";
        }
    }
}