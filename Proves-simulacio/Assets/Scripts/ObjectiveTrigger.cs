using UnityEngine;

public class ObjectiveTrigger : MonoBehaviour
{
    public string decisionIdObjetivo;
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        string decisionActiva = DecisionsUIManager.Instance.DecisionActualId;

        if (string.IsNullOrEmpty(decisionActiva) || decisionActiva.Trim() != decisionIdObjetivo.Trim())
        {
            return;
        }

        DecisionsUIManager.Instance.AvanzarAlSiguientePaso();
        gameObject.SetActive(false);
    }
}
