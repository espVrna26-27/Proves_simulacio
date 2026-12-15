using UnityEngine;

// Coordina el acompanyament del jugador i els dos recorreguts provisionals del pas 8.
public sealed class InteriorTeamController : MonoBehaviour
{
    public ObjectiveTrigger accesoSecundario;
    public ObjectiveTrigger entradaInterior;
    public Transform bomberoAccesoSeguro;
    public Transform jefeDosBinomios;
    [SerializeField] private float distanciaMaximaBinomio = 4.5f;
    [SerializeField] private float velocidadSeguimiento = 16f;
    [SerializeField] private float distanciaSeguimiento = 1.7f;

    private Transform acompanante;
    private string decisionEquipo;
    private bool objetivoPendiente;

    public void Reiniciar()
    {
        DejarDeIgnorarColisiones();
        acompanante = null;
        decisionEquipo = null;
        objetivoPendiente = false;
        if (accesoSecundario != null) accesoSecundario.gameObject.SetActive(false);
        if (entradaInterior != null) entradaInterior.gameObject.SetActive(false);
        RestaurarObjetivoNpc(bomberoAccesoSeguro);
        RestaurarObjetivoNpc(jefeDosBinomios);
    }

    private static void RestaurarObjetivoNpc(Transform npc)
    {
        if (npc != null && npc.TryGetComponent(out ObjectiveTrigger objetivo)) objetivo.enabled = true;
    }

    // La seleccion de la decision activa el NPC; los puntos se habilitan despues del dialogo.
    public void PrepararDecision()
    {
        if (accesoSecundario != null) accesoSecundario.gameObject.SetActive(false);
        if (entradaInterior != null) entradaInterior.gameObject.SetActive(false);
    }

    public bool IniciarRecorrido(string decisionId, ObjectiveTrigger npc)
    {
        if (decisionId != "d8_millorar_entrada_refredar" && decisionId != "d8_entrar_dos_binomis") return false;
        ObjectiveTrigger destino = decisionId == "d8_millorar_entrada_refredar" ? accesoSecundario : entradaInterior;
        if (npc == null || destino == null) return false;

        DejarDeIgnorarColisiones();
        acompanante = npc.transform;
        decisionEquipo = decisionId;
        objetivoPendiente = true;
        npc.enabled = false;
        IgnorarColisiones(true);
        destino.gameObject.SetActive(true);
        if (DecisionsUIManager.Instance != null && DecisionsUIManager.Instance.textoObjetivoActual != null)
            DecisionsUIManager.Instance.textoObjetivoActual.text = decisionId == "d8_millorar_entrada_refredar"
                ? "Ves amb el bomber al punt provisional d'acc\u00e9s secundari"
                : "Entra a l'edifici acompanyat dels binomis";
        return true;
    }

    public bool EsPuntoDelRecorrido(ObjectiveTrigger punto)
    {
        return punto != null && (punto == accesoSecundario || punto == entradaInterior);
    }

    public void CompletarPunto(ObjectiveTrigger punto, Collider jugador)
    {
        DecisionsUIManager manager = DecisionsUIManager.Instance;
        if (manager == null || manager.PartidaTerminada || !objetivoPendiente ||
            !EsPuntoDelRecorrido(punto) || manager.DecisionActualId != decisionEquipo) return;
        if (!TieneAcompanante(jugador))
        {
            manager.PerderPorEntrarSolo();
            return;
        }
        objetivoPendiente = false;
        punto.gameObject.SetActive(false);
        manager.AvanzarAlSiguientePaso();
    }

    public bool TieneAcompanante(Collider jugador)
    {
        if (jugador == null || acompanante == null || !acompanante.gameObject.activeInHierarchy) return false;
        Vector3 diferencia = jugador.transform.position - acompanante.position;
        float vertical = Mathf.Abs(diferencia.y);
        diferencia.y = 0f;
        return vertical <= 2.5f && diferencia.sqrMagnitude <= distanciaMaximaBinomio * distanciaMaximaBinomio;
    }

    private void LateUpdate()
    {
        PlayerController jugador = PlayerController.Instance;
        if (acompanante == null || jugador == null || !acompanante.gameObject.activeInHierarchy ||
            DecisionsUIManager.Instance == null || DecisionsUIManager.Instance.PartidaTerminada) return;
        Vector3 destino = jugador.transform.position - jugador.transform.forward * distanciaSeguimiento;
        Vector3 plano = destino - acompanante.position;
        plano.y = 0f;
        if (plano.sqrMagnitude > 0.04f)
        {
            acompanante.position = Vector3.MoveTowards(acompanante.position, destino, velocidadSeguimiento * Time.deltaTime);
            acompanante.rotation = Quaternion.LookRotation(plano.normalized, Vector3.up);
        }
    }

    private void IgnorarColisiones(bool ignorar)
    {
        if (acompanante == null || PlayerController.Instance == null) return;
        Collider jugador = PlayerController.Instance.GetComponent<Collider>();
        if (jugador == null) return;
        foreach (Collider col in acompanante.GetComponentsInChildren<Collider>(true))
            if (col != null && !col.isTrigger) Physics.IgnoreCollision(jugador, col, ignorar);
    }
    private void DejarDeIgnorarColisiones() { IgnorarColisiones(false); }

    public void Guardar(MissionCheckpointState estado)
    {
        estado.decisionEquipoInterior = decisionEquipo;
        estado.objetivoInteriorPendiente = objetivoPendiente;
        if (acompanante != null) estado.posicionEquipoInterior = acompanante.position;
    }

    public void Restaurar(MissionCheckpointState estado)
    {
        Reiniciar();
        if (estado == null || string.IsNullOrEmpty(estado.decisionEquipoInterior)) return;
        decisionEquipo = estado.decisionEquipoInterior;
        acompanante = decisionEquipo == "d8_millorar_entrada_refredar" ? bomberoAccesoSeguro :
                      decisionEquipo == "d8_entrar_dos_binomis" ? jefeDosBinomios : null;
        if (acompanante == null) { decisionEquipo = null; return; }
        acompanante.gameObject.SetActive(true);
        acompanante.position = estado.posicionEquipoInterior;
        if (acompanante.TryGetComponent(out ObjectiveTrigger objetivo)) objetivo.enabled = false;
        IgnorarColisiones(true);
        objetivoPendiente = estado.objetivoInteriorPendiente;
        ObjectiveTrigger destino = decisionEquipo == "d8_millorar_entrada_refredar" ? accesoSecundario : entradaInterior;
        if (destino != null) destino.gameObject.SetActive(objetivoPendiente);
    }
}
