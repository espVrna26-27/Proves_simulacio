using UnityEngine;

public class ObjectiveTrigger : MonoBehaviour
{
    [Tooltip("Déjalo vacío si este objeto pertenece a un ObjectiveGroup")]
    public string decisionIdObjetivo;

    [Tooltip("Mantiene el objeto visible al completar el objetivo.")]
    public bool conservarAlCompletar = false;
    public string pasoParaAbrirDecision;

    [Tooltip("Grupo al que pertenece este trigger, si necesita varios puntos.")]
    public ObjectiveGroup grupoPadre;
    [Tooltip("Este objetivo se completa al terminar una conversacion.")]
    public bool requiereDialogo;
    [System.NonSerialized] public bool gestionadoPorPolicia;
    private ObjectiveMarker marcador;

    void Update()
    {
        if (gestionadoPorPolicia)
        {
            if (marcador != null) marcador.SetVisible(false);
            return;
        }
        bool activo = false;
        if (ObjectiveMarker.CanShow() && DecisionsUIManager.Instance != null)
        {
            string decision = DecisionsUIManager.Instance.DecisionActualId;
            if (grupoPadre != null)
                activo = grupoPadre.IsActiveDecision();
            else
                activo = !string.IsNullOrEmpty(decision) && !string.IsNullOrEmpty(decisionIdObjetivo) &&
                         decision.Trim() == decisionIdObjetivo.Trim();
        }
        if (!activo && !string.IsNullOrEmpty(pasoParaAbrirDecision) &&
            DecisionsUIManager.Instance != null && DecisionsUIManager.Instance.StepActualId == pasoParaAbrirDecision &&
            string.IsNullOrEmpty(DecisionsUIManager.Instance.DecisionActualId) && ObjectiveMarker.CanShow()) activo = true;
        if (activo && marcador == null) marcador = new ObjectiveMarker(transform);
        if (marcador != null) marcador.SetVisible(activo);
    }

    void OnDisable()
    {
        if (marcador != null) marcador.Destroy();
        marcador = null;
    }

    void Awake()
    {
        if (grupoPadre == null) grupoPadre = GetComponentInParent<ObjectiveGroup>();
    }

    private void OnTriggerStay(Collider other)
    {
        if (DecisionsUIManager.Instance != null && DecisionsUIManager.Instance.AutobombaEnMovimiento) return;
        if (requiereDialogo || gestionadoPorPolicia) return;
        if (AbrirDecisionAlTocar(other)) return;
        if (other.CompareTag("Player") && DecisionsUIManager.Instance != null &&
            DecisionsUIManager.Instance.equipoInterior != null &&
            DecisionsUIManager.Instance.equipoInterior.EsPuntoDelRecorrido(this))
        {
            DecisionsUIManager.Instance.equipoInterior.CompletarPunto(this, other);
            return;
        }

        // El vehiculo puede cambiar de objetivo mientras el jugador ya esta dentro.
        // Los demas objetivos conservan su comportamiento de entrada unica.
        if (!string.IsNullOrEmpty(pasoParaAbrirDecision) &&
            DecisionsUIManager.Instance != null &&
            !DecisionsUIManager.Instance.panelDecisiones.activeInHierarchy &&
            (DialogueManager.Instance == null || !DialogueManager.Instance.IsDialogueActive))
            OnTriggerEnter(other);
    }

    private bool AbrirDecisionAlTocar(Collider other)
    {
        DecisionsUIManager manager = DecisionsUIManager.Instance;
        if (!other.CompareTag("Player") || manager == null || string.IsNullOrEmpty(pasoParaAbrirDecision) ||
            manager.StepActualId != pasoParaAbrirDecision || !string.IsNullOrEmpty(manager.DecisionActualId) ||
            manager.panelDecisiones.activeInHierarchy ||
            (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)) return false;
        manager.AbrirDecisionPendiente();
        return true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (DecisionsUIManager.Instance != null && DecisionsUIManager.Instance.AutobombaEnMovimiento) return;
        if (requiereDialogo || gestionadoPorPolicia) return;
        if (!other.CompareTag("Player")) return;
        if (DecisionsUIManager.Instance == null || AbrirDecisionAlTocar(other)) return;
        if (DecisionsUIManager.Instance.equipoInterior != null &&
            DecisionsUIManager.Instance.equipoInterior.EsPuntoDelRecorrido(this))
        {
            DecisionsUIManager.Instance.equipoInterior.CompletarPunto(this, other);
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

        if (!conservarAlCompletar) gameObject.SetActive(false);
        DecisionsUIManager.Instance.AvanzarAlSiguientePaso();
    }
    public void CompletarPorPolicia()
    {
        if (!gestionadoPorPolicia || !gameObject.activeInHierarchy || grupoPadre == null || !grupoPadre.IsActiveDecision()) return;
        gameObject.SetActive(false);
        grupoPadre.RegistrarPuntoCompletado();
    }

    public void CompletarDialogo()
    {
        if (!requiereDialogo || !gameObject.activeInHierarchy) return;
        if (grupoPadre != null)
        {
            if (!grupoPadre.IsActiveDecision()) return;
            gameObject.SetActive(false);
            grupoPadre.RegistrarPuntoCompletado();
            return;
        }

        DecisionsUIManager manager = DecisionsUIManager.Instance;
        if (manager == null || string.IsNullOrEmpty(decisionIdObjetivo) ||
            manager.DecisionActualId != decisionIdObjetivo) return;
        if (manager.equipoInterior != null && manager.equipoInterior.IniciarRecorrido(decisionIdObjetivo, this)) return;
        manager.RegistrarAccionDialogada(decisionIdObjetivo);
        if (!conservarAlCompletar) gameObject.SetActive(false);
        manager.AvanzarAlSiguientePaso();
    }
}

// Indicador flotante: no modifica los materiales de los objetos de la escena.
public sealed class ObjectiveMarker
{
    private readonly Transform objetivo;
    private GameObject indicador;
    private static Material material;
    public ObjectiveMarker(Transform objetivo) { this.objetivo = objetivo; }
    public static bool CanShow()
    {
        DecisionsUIManager decisiones = DecisionsUIManager.Instance;
        if (decisiones != null && decisiones.AutobombaEnMovimiento) return false;
        if (decisiones != null && decisiones.panelDecisiones != null &&
            decisiones.panelDecisiones.activeInHierarchy) return false;
        return DialogueManager.Instance == null || !DialogueManager.Instance.IsDialogueActive;
    }

    public void SetVisible(bool visible)
    {
        if (!visible)
        {
            if (indicador != null) indicador.SetActive(false);
            return;
        }
        if (indicador == null)
        {
            indicador = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            indicador.name = "Indicador objectiu";
            Collider collider = indicador.GetComponent<Collider>();
            collider.enabled = false;
            UnityEngine.Object.Destroy(collider);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) shader = Shader.Find("Unlit/Color");
                if (shader != null)
                {
                    material = new Material(shader);
                    if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", new Color(1f, 0.75f, 0.05f));
                    if (material.HasProperty("_Color")) material.SetColor("_Color", new Color(1f, 0.75f, 0.05f));
                }
            }
            if (material != null) indicador.GetComponent<Renderer>().sharedMaterial = material;
            indicador.transform.localScale = Vector3.one * 0.65f;
        }
        Collider targetCollider = objetivo.GetComponent<Collider>();
        Vector3 position = objetivo.position;
        if (targetCollider != null && targetCollider.enabled)
            position = targetCollider.bounds.center + Vector3.up * targetCollider.bounds.extents.y;
        indicador.transform.position = position + Vector3.up * 0.45f;
        indicador.SetActive(true);
    }
    public void Destroy()
    {
        if (indicador != null) UnityEngine.Object.Destroy(indicador);
    }
}