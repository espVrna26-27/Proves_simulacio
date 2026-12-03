using UnityEngine;

public class D3InicioAutobomba : MonoBehaviour
{
    public GameObject autobombaPrimeraDecision;
    public GameObject autobombaPortal;
    public GameObject autobombaBinomi;
    public GameObject autobombaAutoescala;

    private GameObject autobombaActiva;

    private void Update()
    {
        DecisionsUIManager manager = DecisionsUIManager.Instance;
        bool pasoDos = manager != null && manager.StepActualId == "step_reconeixement_inicial";
        bool esperandoDecisionTres = manager != null && manager.StepActualId == "step_emplacament_autobomba" &&
                                      string.IsNullOrEmpty(manager.DecisionActualId);
        GameObject seleccion = pasoDos || esperandoDecisionTres
            ? ObtenerAutobomba(manager.ObtenerDecisionDePaso("step_arribada_vivenda"))
            : null;

        if (seleccion == autobombaActiva) return;
        if (autobombaActiva != null) autobombaActiva.SetActive(false);
        autobombaActiva = seleccion;
        if (autobombaActiva == null) return;
        if (autobombaActiva.GetComponent<D3ContactoAutobomba>() == null)
            autobombaActiva.AddComponent<D3ContactoAutobomba>();
        autobombaActiva.SetActive(true);
    }

    private GameObject ObtenerAutobomba(string decision)
    {
        switch (decision)
        {
            case "d1_parar_abans_volta": return autobombaPrimeraDecision;
            case "d1_parar_davant_portal": return autobombaPortal;
            case "d1_enviar_binomi_escala": return autobombaBinomi;
            case "d1_esperar_autoescala": return autobombaAutoescala;
            default: return null;
        }
    }
}
