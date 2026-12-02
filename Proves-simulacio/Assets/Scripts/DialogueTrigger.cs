using UnityEngine;
using UnityEngine.InputSystem;

public class DialogueTrigger : MonoBehaviour
{
    [Header("Configuración del Diálogo")]
    public DialogueData conversacion;
    public bool abrirDecisionAlTerminar = true;

    [Header("Modo de Activación")]
    public bool activarAlEntrarEnTrigger = false;
    public GameObject indicadorVisual;

    [Header("Restricción de Misión")]
    [Tooltip("Escribe el stepId exacto del JSON (ej. 'step_2'). Déjalo vacío si se puede hablar siempre.")]
    public string stepIdRequerido;

    // Guarda qué trigger tiene cerca el jugador en este momento
    public static DialogueTrigger TriggerActualCercano { get; private set; }

    private bool yaUsado = false;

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

        yaUsado = true;
        TriggerActualCercano = null;
        if (indicadorVisual != null) indicadorVisual.SetActive(false);

        if (abrirDecisionAlTerminar)
        {
            DialogueManager.Instance.StartDialogue(conversacion, () =>
            {
                DecisionsUIManager.Instance.AbrirDecisionPendiente();
            });
        }
        else
        {
            DialogueManager.Instance.StartDialogue(conversacion);
        }
    }

    private bool IsActivable()
    {
        if (yaUsado) return false;

        // Si no tiene restricción de paso, siempre se puede activar
        if (string.IsNullOrEmpty(stepIdRequerido)) return true;

        if (DecisionsUIManager.Instance == null) return false;

        string pasoActivo = DecisionsUIManager.Instance.StepActualId;
        return !string.IsNullOrEmpty(pasoActivo) &&
               pasoActivo.Trim() == stepIdRequerido.Trim();
    }
}