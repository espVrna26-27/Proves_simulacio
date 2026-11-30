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
    public string decisionDescrition; // Mantiene el nombre exacto de tu JSON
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
    [Tooltip("Arrastra aquí tu archivo .json directamente desde Project")]
    public TextAsset archivoJson;

    [Header("Textos Principales")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI descriptionText;

    [Header("Botones de Decisión (Arrastra los GameObjects Button)")]
    public Button[] decisionButtons;

    [Header("Opciones de Visualización")]
    [Tooltip("Si está marcado usa 'decisionDescrition' (corto); si no, usa 'decisionDisplayedText' (largo)")]
    public bool usarTextoCortoEnBotones = true;

    private MissionData misionActual;
    private Dictionary<string, StepData> mapaPasos = new Dictionary<string, StepData>();
    private Dictionary<string, bool> flagsEstado = new Dictionary<string, bool>();
    private int aciertos = 0;
    private int errores = 0;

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
        aciertos = 0;
        errores = 0;

        foreach (StepData step in misionActual.steps)
        {
            if (!mapaPasos.ContainsKey(step.stepId))
            {
                mapaPasos.Add(step.stepId, step);
            }
        }

        MostrarPaso(misionActual.entry);
    }

    public void MostrarPaso(string stepId)
    {
        if (string.IsNullOrEmpty(stepId) || !mapaPasos.ContainsKey(stepId))
        {
            FinalizarMision();
            return;
        }

        StepData paso = mapaPasos[stepId];

        titleText.text = paso.objectiveTitle;
        descriptionText.text = paso.objectiveDescription;

        for (int i = 0; i < decisionButtons.Length; i++)
        {
            if (i < paso.decisions.Count)
            {
                DecisionData decision = paso.decisions[i];
                Button btn = decisionButtons[i];

                btn.gameObject.SetActive(true);

                TextMeshProUGUI textoBoton = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (textoBoton != null)
                {
                    textoBoton.text = usarTextoCortoEnBotones
                        ? decision.decisionDescrition
                        : decision.decisionDisplayedText;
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
        if (decision.isCorrect) aciertos++;
        else errores++;

        if (decision.effects != null)
        {
            foreach (EffectData efecto in decision.effects)
            {
                flagsEstado[efecto.flag] = efecto.value;
            }
        }

        MostrarPaso(decision.next);
    }

    private void FinalizarMision()
    {
        titleText.text = "Simulació completada";
        descriptionText.text = $"Has completat la missió '{misionActual.title}'.\n" +
                               $"Decisions correctes: {aciertos} | Errors comesos: {errores}";

        foreach (Button btn in decisionButtons)
        {
            btn.gameObject.SetActive(false);
        }

        foreach (var flag in flagsEstado)
        {
            Debug.Log($"Flag registrado -> {flag.Key}: {flag.Value}");
        }
    }
}