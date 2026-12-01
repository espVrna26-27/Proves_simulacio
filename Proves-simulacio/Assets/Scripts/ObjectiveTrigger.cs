using UnityEngine;

public class ObjectiveTrigger : MonoBehaviour
{
    [Tooltip("Déjalo vacío si este objeto está dentro de un ObjectiveGroup")]
    public string decisionIdObjetivo;

    private ObjectiveGroup grupoPadre;

    void Awake()
    {
        grupoPadre = GetComponentInParent<ObjectiveGroup>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (DecisionsUIManager.Instance == null) return;

        if (grupoPadre != null)
        {
            if (!grupoPadre.IsActiveDecision()) return;

            gameObject.SetActive(false);
            grupoPadre.RegistrarPuntoCompletado();
            return;
        }

        string decisionActiva = DecisionsUIManager.Instance.DecisionActualId;
        if (string.IsNullOrEmpty(decisionActiva) || decisionActiva.Trim() != decisionIdObjetivo.Trim())
        {
            return;
        }

        gameObject.SetActive(false);
        DecisionsUIManager.Instance.AvanzarAlSiguientePaso();
    }
}