using UnityEngine;

public class ObjectiveGroup : MonoBehaviour
{
    [Header("Configuración del Objetivo")]
    public string decisionIdObjetivo;
    public bool mostrarProgresoEnHUD = true;

    private int puntosTotales;
    private int puntosCompletados;
    private string textoBaseObjetivo;

    void Awake()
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

    public int GetPuntosCompletados()
    {
        return puntosCompletados;
    }

    public string GetTextoBaseObjetivo()
    {
        // Si ya tenemos guardado el texto original, lo devolvemos.
        if (!string.IsNullOrEmpty(textoBaseObjetivo))
        {
            return textoBaseObjetivo;
        }

        // Si todavía no hemos tocado ningún punto,
        // guardamos el texto que aparece actualmente en el HUD.
        if (DecisionsUIManager.Instance != null &&
            DecisionsUIManager.Instance.textoObjetivoActual != null)
        {
            return DecisionsUIManager.Instance.textoObjetivoActual.text;
        }

        return "";
    }

    public void RestoreProgress(int completed, string baseText)
    {
        puntosCompletados = completed;
        textoBaseObjetivo = baseText;

        if (mostrarProgresoEnHUD && IsActiveDecision() && DecisionsUIManager.Instance != null &&
            DecisionsUIManager.Instance.textoObjetivoActual != null)
        {
            if (puntosCompletados == 0)
            {
                DecisionsUIManager.Instance.textoObjetivoActual.text = textoBaseObjetivo;
            }
            else
            {
                DecisionsUIManager.Instance.textoObjetivoActual.text = $"{textoBaseObjetivo} ({puntosCompletados}/{puntosTotales})";
            }
        }
    }
}