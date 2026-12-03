using UnityEngine;

public class D3ContactoAutobomba : MonoBehaviour
{
    private ObjectiveMarker marcador;

    private void Update()
    {
        DecisionsUIManager manager = DecisionsUIManager.Instance;
        bool activo = manager != null && manager.StepActualId == "step_emplacament_autobomba" &&
                      string.IsNullOrEmpty(manager.DecisionActualId) && ObjectiveMarker.CanShow();
        if (activo && marcador == null) marcador = new ObjectiveMarker(transform);
        if (marcador != null) marcador.SetVisible(activo);
    }

    private void OnTriggerEnter(Collider other) { IntentarAbrir(other); }
    private void OnTriggerStay(Collider other) { IntentarAbrir(other); }

    private void IntentarAbrir(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        DecisionsUIManager manager = DecisionsUIManager.Instance;
        if (manager == null || manager.StepActualId != "step_emplacament_autobomba" ||
            !string.IsNullOrEmpty(manager.DecisionActualId) || manager.panelDecisiones.activeInHierarchy ||
            (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)) return;
        manager.AbrirDecisionPendiente();
    }

    private void OnDisable()
    {
        if (marcador != null) marcador.Destroy();
        marcador = null;
    }
}
