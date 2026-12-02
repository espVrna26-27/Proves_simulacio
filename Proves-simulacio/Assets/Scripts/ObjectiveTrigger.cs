using UnityEngine;

public class ObjectiveTrigger : MonoBehaviour
{
    [Tooltip("Déjalo vacío si este objeto pertenece a un ObjectiveGroup o a un ObjectiveOrderGroup")]
    public string decisionIdObjetivo;

    [Tooltip("Márcalo si este objeto se reutiliza en secuencias de orden (no se desactivará al tocarlo)")]
    public bool esParteDeOrden = false;

    private ObjectiveGroup grupoPadre;

    void Awake()
    {
        grupoPadre = GetComponentInParent<ObjectiveGroup>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (DecisionsUIManager.Instance == null) return;

        if (esParteDeOrden && ObjectiveOrderGroup.Instance != null)
        {
            ObjectiveOrderGroup.Instance.NotificarToque(this);
            return;
        }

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