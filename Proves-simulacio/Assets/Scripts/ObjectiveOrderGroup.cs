using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SecuenciaDecision
{
    [Tooltip("Debe coincidir exactamente con el decisionId del JSON")]
    public string decisionId;

    [Tooltip("Arrastra los ObjectiveTrigger de la escena en el orden exacto")]
    public List<ObjectiveTrigger> ordenDeObjetos;
}

public class ObjectiveOrderGroup : MonoBehaviour
{
    public static ObjectiveOrderGroup Instance { get; private set; }

    [Header("Configuración de las 4 opciones")]
    public List<SecuenciaDecision> secuenciasPorDecision;
    public bool mostrarProgresoEnHUD = true;

    private string decisionRastreada = "";
    private SecuenciaDecision secuenciaActiva;
    private int indiceActual = 0;
    private string textoBaseObjetivo = "";

    void Awake()
    {
        Instance = this;
    }

    public void NotificarToque(ObjectiveTrigger triggerTocado)
    {
        if (DecisionsUIManager.Instance == null) return;

        string decisionActual = DecisionsUIManager.Instance.DecisionActualId;
        if (string.IsNullOrEmpty(decisionActual)) return;

        if (decisionActual.Trim() != decisionRastreada)
        {
            decisionRastreada = decisionActual.Trim();
            indiceActual = 0;
            secuenciaActiva = BuscarSecuencia(decisionRastreada);

            if (DecisionsUIManager.Instance.textoObjetivoActual != null)
            {
                textoBaseObjetivo = DecisionsUIManager.Instance.textoObjetivoActual.text;
            }
        }

        if (secuenciaActiva == null || secuenciaActiva.ordenDeObjetos.Count == 0) return;

        ObjectiveTrigger objetivoEsperado = secuenciaActiva.ordenDeObjetos[indiceActual];

        if (triggerTocado == objetivoEsperado)
        {
            indiceActual++;

            if (mostrarProgresoEnHUD && DecisionsUIManager.Instance.textoObjetivoActual != null)
            {
                DecisionsUIManager.Instance.textoObjetivoActual.text =
                    $"{textoBaseObjetivo} ({indiceActual}/{secuenciaActiva.ordenDeObjetos.Count})";
            }

            if (indiceActual >= secuenciaActiva.ordenDeObjetos.Count)
            {
                secuenciaActiva = null;
                decisionRastreada = "";
                DecisionsUIManager.Instance.AvanzarAlSiguientePaso();
            }
        }
    }

    public bool EsObjetivoActual(ObjectiveTrigger objetivo)
    {
        if (DecisionsUIManager.Instance == null) return false;
        string decision = DecisionsUIManager.Instance.DecisionActualId;
        if (string.IsNullOrEmpty(decision)) return false;
        decision = decision.Trim();
        SecuenciaDecision secuencia = BuscarSecuencia(decision);
        int indice = decision == decisionRastreada ? indiceActual : 0;
        return secuencia != null && secuencia.ordenDeObjetos != null &&
               indice >= 0 && indice < secuencia.ordenDeObjetos.Count &&
               secuencia.ordenDeObjetos[indice] == objetivo;
    }

    private SecuenciaDecision BuscarSecuencia(string id)
    {
        foreach (SecuenciaDecision sec in secuenciasPorDecision)
        {
            if (!string.IsNullOrEmpty(sec.decisionId) && sec.decisionId.Trim() == id)
            {
                return sec;
            }
        }
        return null;
    }
}