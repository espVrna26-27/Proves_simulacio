using UnityEngine;

public class ObjectiveGroup : MonoBehaviour // Representa un grupo de objetivos que deben completarse para avanzar en la misión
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
        return !string.IsNullOrEmpty(decisionActiva) && decisionActiva.Trim() == decisionIdObjetivo.Trim();
    }

    public void RegistrarPuntoCompletado()
    {
        if (puntosCompletados == 0 && DecisionsUIManager.Instance.textoObjetivoActual != null) // Guardamos el texto original del objetivo la primera vez que se completa un punto
        {
            textoBaseObjetivo = DecisionsUIManager.Instance.textoObjetivoActual.text;
        }

        puntosCompletados++;

        if (mostrarProgresoEnHUD && DecisionsUIManager.Instance.textoObjetivoActual != null) // Actualizamos el texto del objetivo en el HUD para reflejar el progreso
        {
            DecisionsUIManager.Instance.textoObjetivoActual.text = $"{textoBaseObjetivo} ({puntosCompletados}/{puntosTotales})";
        }

        if (puntosCompletados >= puntosTotales) // Si se han completado todos los puntos, avanzamos al siguiente paso de la misión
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
        if (!string.IsNullOrEmpty(textoBaseObjetivo)) // Si ya tenemos guardado el texto original, lo devolvemos.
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

        return ""; // Si no hay texto en el HUD, devolvemos una cadena vacía.
    }

    public void RestoreProgress(int completed, string baseText)
    {
        puntosCompletados = completed;
        textoBaseObjetivo = baseText;

        if (mostrarProgresoEnHUD && IsActiveDecision() && DecisionsUIManager.Instance != null &&
            DecisionsUIManager.Instance.textoObjetivoActual != null) // Actualizamos el texto del objetivo en el HUD para reflejar el progreso restaurado
        {
            if (puntosCompletados == 0) // Si no hay puntos completados, mostramos solo el texto base
            {
                DecisionsUIManager.Instance.textoObjetivoActual.text = textoBaseObjetivo;
            }
            else // Si hay puntos completados, mostramos el texto base junto con el progreso
            {
                DecisionsUIManager.Instance.textoObjetivoActual.text = $"{textoBaseObjetivo} ({puntosCompletados}/{puntosTotales})";
            }
        }
    }
}