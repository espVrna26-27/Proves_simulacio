using UnityEngine;

public class ObjectiveGroup : MonoBehaviour
{
    [Header("Configuración del Objetivo")]
    public string decisionIdObjetivo;
    public bool mostrarProgresoEnHUD = true;

    private int puntosTotales;
    private int puntosCompletados;
    private string textoBaseObjetivo;

    void Start()
    {
        ObjectiveTrigger[] puntosHijos = GetComponentsInChildren<ObjectiveTrigger>(true);
        puntosTotales = puntosHijos.Length;
        puntosCompletados = 0;
    }

    public bool IsActiveDecision()
    {
        if (DecisionsUIManager.Instance == null) return false;

        string decisionActiva = DecisionsUIManager.Instance.DecisionActualId;
        return !string.IsNullOrEmpty(decisionActiva) &&
               decisionActiva.Trim() == decisionIdObjetivo.Trim();
    }

    public void RegistrarPuntoCompletado()
    {
        if (puntosCompletados == 0 && DecisionsUIManager.Instance.textoObjetivoActual != null)
        {
            textoBaseObjetivo = DecisionsUIManager.Instance.textoObjetivoActual.text;
        }

        puntosCompletados++;

        if (mostrarProgresoEnHUD && DecisionsUIManager.Instance.textoObjetivoActual != null)
        {
            DecisionsUIManager.Instance.textoObjetivoActual.text =
                $"{textoBaseObjetivo} ({puntosCompletados}/{puntosTotales})";
        }

        if (puntosCompletados >= puntosTotales)
        {
            DecisionsUIManager.Instance.AvanzarAlSiguientePaso();
            gameObject.SetActive(false);
        }
    }
}