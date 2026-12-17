using UnityEngine;
using UnityEngine.InputSystem;

[System.Serializable]
public class DecisionDialogue
{
    public string decisionId;
    public DialogueData conversacion;
}

public class DialogueTrigger : MonoBehaviour
{
    [Header("Configuraci�n del Di�logo")]
    public DialogueData conversacion;
    public bool abrirDecisionAlTerminar = true;
    public bool avanzarPasoAlTerminar = false;
    [Tooltip("Si hay opciones, se usa el dialogo de la decision activa.")]
    public DecisionDialogue[] dialogosPorDecision;
    public ObjectiveTrigger objetivoAlTerminar;

    [Header("Modo de Activaci�n")]
    public bool activarAlEntrarEnTrigger = false;
    public GameObject indicadorVisual;

    [Header("Restricci�n de Misi�n")]
    [Tooltip("Escribe el stepId exacto del JSON (ej. 'step_2'). D�jalo vac�o si se puede hablar siempre.")]
    public string stepIdRequerido;

    // Guarda qu� trigger tiene cerca el jugador en este momento
    public static DialogueTrigger TriggerActualCercano { get; private set; }

    private bool yaUsado = false;
    public bool YaUsado => yaUsado;

    public void RestaurarUsado(bool usado)
    {
        yaUsado = usado;
        if (usado && TriggerActualCercano == this) TriggerActualCercano = null;
        if (indicadorVisual != null) indicadorVisual.SetActive(false);
    }
    private ObjectiveMarker marcador;

    void Update()
    {
        bool activo = objetivoAlTerminar == null && !string.IsNullOrEmpty(stepIdRequerido) && ObjectiveMarker.CanShow() &&
                      IsActivable() && ObtenerConversacion() != null;
        if (activo && marcador == null) marcador = new ObjectiveMarker(transform);
        if (marcador != null) marcador.SetVisible(activo);
    }

    void Start()
    {
        if (indicadorVisual != null) indicadorVisual.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || yaUsado) return;

        if (!other.CompareTag("Player") || !IsActivable()) return;

        TriggerActualCercano = this;

        if (activarAlEntrarEnTrigger)
        {
            IniciarConversacion();
        }
        else if (indicadorVisual != null)
        {
            indicadorVisual.SetActive(true);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (TriggerActualCercano == null && other.CompareTag("Player") && IsActivable())
        {
            OnTriggerEnter(other);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        if (TriggerActualCercano == this)
        {
            TriggerActualCercano = null;
        }

        if (indicadorVisual != null) indicadorVisual.SetActive(false);
    }

    public void IniciarConversacion()
    {
        if (yaUsado) return;

        if (!IsActivable()) return;

        DialogueData dialogo = ObtenerConversacion();
        if (dialogo == null || dialogo.lines == null || dialogo.lines.Count == 0 || DialogueManager.Instance == null) return;

        yaUsado = true;
        TriggerActualCercano = null;
        if (indicadorVisual != null) indicadorVisual.SetActive(false);

        DialogueManager.Instance.StartDialogue(dialogo, () =>
        {
            if (MissionManager.Instance == null) return;
            if (objetivoAlTerminar != null) objetivoAlTerminar.CompletarDialogo();
            if (avanzarPasoAlTerminar) MissionManager.Instance.AvanzarAlSiguientePaso();
            if (abrirDecisionAlTerminar) MissionManager.Instance.AbrirDecisionPendiente();
        });
    }

    public bool CanTalk()
    {
        if (!isActiveAndEnabled || activarAlEntrarEnTrigger || !IsActivable()) return false;
        DialogueData dialogue = ObtenerConversacion();
        return dialogue != null && dialogue.lines != null && dialogue.lines.Count > 0;
    }

    private void OnDisable()
    {
        if (TriggerActualCercano == this) TriggerActualCercano = null;
        if (marcador != null) marcador.Destroy();
        marcador = null;
    }

    private bool IsActivable()
    {
        if (yaUsado) return false;

        if (dialogosPorDecision != null && dialogosPorDecision.Length > 0 && ObtenerConversacion() == null) return false;

        // Si no tiene restricci�n de paso, siempre se puede activar
        if (string.IsNullOrEmpty(stepIdRequerido)) return true;

        if (MissionManager.Instance == null) return false;

        string pasoActivo = MissionManager.Instance.StepActualId;
        return !string.IsNullOrEmpty(pasoActivo) &&
               pasoActivo.Trim() == stepIdRequerido.Trim();
    }

    private DialogueData ObtenerConversacion()
    {
        if (dialogosPorDecision == null || dialogosPorDecision.Length == 0) return conversacion;
        if (MissionManager.Instance == null) return null;

        string decision = MissionManager.Instance.DecisionActualId;
        foreach (DecisionDialogue opcion in dialogosPorDecision)
        {
            if (opcion != null && !string.IsNullOrEmpty(decision) &&
                string.Equals(opcion.decisionId?.Trim(), decision.Trim(), System.StringComparison.Ordinal))
                return opcion.conversacion;
        }
        return null;
    }

    public bool GetYaUsado()
    {
        return yaUsado;
    }

    public void RestoreYaUsado(bool valor)
    {
        yaUsado = valor;

        // Limpiamos la referencia de proximidad anterior.
        // Si el jugador est� cerca, OnTriggerStay la recuperar�.
        if (TriggerActualCercano == this)
        {
            TriggerActualCercano = null;
        }

        if (indicadorVisual != null)
        {
            indicadorVisual.SetActive(false);
        }
    }
}