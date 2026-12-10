using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SecuenciaDecision
{
    [Tooltip("Identificador de la decision a la que corresponde el orden.")]
    public string decisionId;
    [Tooltip("Puntos de la secuencia, en el orden en que deben completarse.")]
    public List<ObjectiveTrigger> ordenDeObjetos;
}

public class ObjectiveOrderGroup : MonoBehaviour
{
    public static ObjectiveOrderGroup Instance { get; private set; }
    public List<SecuenciaDecision> secuenciasPorDecision;
    public bool mostrarProgresoEnHUD = true;

    private string decisionRastreada = "";
    private SecuenciaDecision secuenciaActiva;
    private int indiceActual;
    private string textoBaseObjetivo = "";

    public string DecisionRastreada => decisionRastreada;
    public int PuntosCompletados => indiceActual;
    public string TextoBaseObjetivo => textoBaseObjetivo;

    private void Awake()
    {
        Instance = this;
        ResetearSecuencia();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void PrepararSecuencia(string decisionId, int completados = 0, string textoBase = null)
    {
        ResetearSecuencia();
        if (string.IsNullOrEmpty(decisionId)) return;
        SecuenciaDecision secuencia = BuscarSecuencia(decisionId.Trim());
        if (secuencia == null || secuencia.ordenDeObjetos == null || secuencia.ordenDeObjetos.Count == 0) return;
        decisionRastreada = decisionId.Trim();
        secuenciaActiva = secuencia;
        indiceActual = Mathf.Clamp(completados, 0, secuencia.ordenDeObjetos.Count - 1);
        textoBaseObjetivo = textoBase ?? (DecisionsUIManager.Instance != null &&
            DecisionsUIManager.Instance.textoObjetivoActual != null
                ? DecisionsUIManager.Instance.textoObjetivoActual.text : "");
        for (int i = indiceActual; i < secuencia.ordenDeObjetos.Count; i++)
        {
            ObjectiveTrigger punto = secuencia.ordenDeObjetos[i];
            if (punto != null) punto.gameObject.SetActive(true);
        }
        ActualizarHUD();
    }

    public void ResetearSecuencia()
    {
        if (secuenciasPorDecision != null)
            foreach (SecuenciaDecision secuencia in secuenciasPorDecision)
                if (secuencia != null && secuencia.ordenDeObjetos != null)
                    foreach (ObjectiveTrigger punto in secuencia.ordenDeObjetos)
                        if (punto != null) punto.gameObject.SetActive(false);
        decisionRastreada = "";
        secuenciaActiva = null;
        indiceActual = 0;
        textoBaseObjetivo = "";
    }

    public void NotificarToque(ObjectiveTrigger triggerTocado)
    {
        DecisionsUIManager manager = DecisionsUIManager.Instance;
        if (manager == null || secuenciaActiva == null ||
            manager.DecisionActualId != decisionRastreada ||
            (manager.panelDecisiones != null && manager.panelDecisiones.activeInHierarchy) ||
            (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)) return;
        if (indiceActual >= secuenciaActiva.ordenDeObjetos.Count ||
            triggerTocado != secuenciaActiva.ordenDeObjetos[indiceActual]) return;

        triggerTocado.gameObject.SetActive(false);
        indiceActual++;
        if (indiceActual >= secuenciaActiva.ordenDeObjetos.Count)
        {
            ResetearSecuencia();
            manager.AvanzarAlSiguientePaso();
            return;
        }
        ActualizarHUD();
    }

    public bool EsObjetivoActual(ObjectiveTrigger objetivo)
    {
        return secuenciaActiva != null && DecisionsUIManager.Instance != null &&
               DecisionsUIManager.Instance.DecisionActualId == decisionRastreada &&
               indiceActual >= 0 && indiceActual < secuenciaActiva.ordenDeObjetos.Count &&
               secuenciaActiva.ordenDeObjetos[indiceActual] == objetivo;
    }

    private void ActualizarHUD()
    {
        if (!mostrarProgresoEnHUD || DecisionsUIManager.Instance == null ||
            DecisionsUIManager.Instance.textoObjetivoActual == null || secuenciaActiva == null) return;
        ObjectiveTrigger siguiente = secuenciaActiva.ordenDeObjetos[indiceActual];
        string nombre = siguiente != null ? siguiente.gameObject.name : "";
        DecisionsUIManager.Instance.textoObjetivoActual.text =
            $"{textoBaseObjetivo}\n({indiceActual + 1}/{secuenciaActiva.ordenDeObjetos.Count}) {nombre}";
    }

    private SecuenciaDecision BuscarSecuencia(string id)
    {
        if (secuenciasPorDecision == null) return null;
        foreach (SecuenciaDecision secuencia in secuenciasPorDecision)
            if (secuencia != null && !string.IsNullOrEmpty(secuencia.decisionId) &&
                secuencia.decisionId.Trim() == id) return secuencia;
        return null;
    }
}
