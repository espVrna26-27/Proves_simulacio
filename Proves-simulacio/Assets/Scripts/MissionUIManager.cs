using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MissionUIManager : MonoBehaviour
{
    private GameManager gameManager => MissionManager.Instance != null ? MissionManager.Instance.gameManager : null;

    public void MostrarOpciones(StepData paso, GameObject panel, TextMeshProUGUI titulo,
        TextMeshProUGUI descripcion, Button[] botones, Action<DecisionData> seleccionar)
    {
        panel.SetActive(true);
        gameManager.BloquearAcciones();
        titulo.text = paso.objectiveTitle;
        descripcion.text = paso.objectiveDescription;

        for (int i = 0; i < botones.Length; i++)
        {
            if (i < paso.decisions.Count)
            {
                DecisionData decision = paso.decisions[i];
                Button boton = botones[i];
                boton.gameObject.SetActive(true);
                TextMeshProUGUI texto = boton.GetComponentInChildren<TextMeshProUGUI>();
                if (texto != null) texto.text = decision.decisionDescription;
                boton.onClick.RemoveAllListeners();
                boton.onClick.AddListener(() => seleccionar(decision));
            }
            else botones[i].gameObject.SetActive(false);
        }
    }
}
