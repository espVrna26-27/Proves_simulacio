using UnityEngine;

public class ObjectiveGroup : MonoBehaviour // Representa un grupo de objetivos que deben completarse para avanzar en la misión
{
    [Header("Configuración del Objetivo")]
    public string decisionIdObjetivo;
    public bool mostrarProgresoEnHUD = true;

    [Tooltip("Triggers que forman este grupo, aunque no sean hijos del objeto.")]
    public ObjectiveTrigger[] puntos;

    private int puntosTotales;
    private int puntosCompletados;
    private string textoBaseObjetivo;

    void Awake()
    {
        puntosTotales = ObtenerPuntos().Length;
        puntosCompletados = 0;
    }

    public ObjectiveTrigger[] ObtenerPuntos()
    {
        return puntos != null && puntos.Length > 0 ? puntos : GetComponentsInChildren<ObjectiveTrigger>(true);
    }

    public void PrepararDecision(string decisionId, ObjectiveTrigger[] objetivos)
    {
        foreach (ObjectiveTrigger punto in ObtenerPuntos())
            punto.gameObject.SetActive(false);
        decisionIdObjetivo = decisionId;
        puntos = objetivos;
        puntosTotales = objetivos.Length;
        puntosCompletados = 0;
        textoBaseObjetivo = "";
        gameObject.SetActive(true);
        foreach (ObjectiveTrigger punto in puntos)
            if (punto != null) punto.gameObject.SetActive(true);
    }

    public void SetActivo(bool activo)
    {
        gameObject.SetActive(activo);
        foreach (ObjectiveTrigger punto in ObtenerPuntos())
            if (punto != null) punto.gameObject.SetActive(activo);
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
            SetActivo(false);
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