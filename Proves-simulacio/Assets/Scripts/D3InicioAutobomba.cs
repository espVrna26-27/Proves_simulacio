using UnityEngine;

public class D3InicioAutobomba : MonoBehaviour
{
    public GameObject autobombaPrimeraDecision;
    [Tooltip("Posiciones locales respecto al contenedor de la autobomba.")]
    public Vector3[] posicionesLocales = new Vector3[4];
    public Vector3[] posicionesPasoTres = new Vector3[4];

    private string decisionAplicada;

    private void Awake()
    {
        if (autobombaPrimeraDecision == null || posicionesLocales == null || posicionesLocales.Length != 4 ||
            posicionesPasoTres == null || posicionesPasoTres.Length != 4)
        {
            Debug.LogError("Faltan la autobomba o las cuatro posiciones del paso 1.", this);
            enabled = false;
            return;
        }

        // Los triggers originales siguen detectando los objetivos, pero no dibujan otra autobomba.
        foreach (ObjectiveTrigger trigger in FindObjectsByType<ObjectiveTrigger>(FindObjectsInactive.Include))
        {
            switch (trigger.decisionIdObjetivo)
            {
                case "d1_parar_davant_portal":
                case "d1_enviar_binomi_escala":
                case "d1_esperar_autoescala":
                    foreach (Renderer renderer in trigger.GetComponentsInChildren<Renderer>(true))
                        renderer.enabled = false;
                    break;
            }
        }
    }

    private void Update()
    {
        DecisionsUIManager manager = DecisionsUIManager.Instance;
        if (manager == null || autobombaPrimeraDecision == null) return;

        string decisionUno = manager.ObtenerDecisionDePaso("step_arribada_vivenda");
        string decisionTres = manager.ObtenerDecisionDePaso("step_emplacament_autobomba");
        bool pasoUnoConDecision = manager.StepActualId == "step_arribada_vivenda" &&
                                  !string.IsNullOrEmpty(manager.DecisionActualId) &&
                                  !manager.panelDecisiones.activeInHierarchy;
        bool pasoDos = manager.StepActualId == "step_reconeixement_inicial";
        bool esperandoDecisionTres = manager.StepActualId == "step_emplacament_autobomba" &&
                                      string.IsNullOrEmpty(manager.DecisionActualId);
        bool mostrarInicial = pasoUnoConDecision || pasoDos || esperandoDecisionTres;
        int indice = mostrarInicial ? IndiceDecision(decisionUno) : IndiceDecisionTres(decisionTres);
        string decision = mostrarInicial ? decisionUno : decisionTres;
        ObjectiveTrigger objetivo = autobombaPrimeraDecision.GetComponent<ObjectiveTrigger>();

        if (indice < 0)
        {
            if (autobombaPrimeraDecision.activeSelf) autobombaPrimeraDecision.SetActive(false);
            decisionAplicada = null;
            if (objetivo != null) objetivo.decisionIdObjetivo = "";
            return;
        }

        if (decisionAplicada != decision)
        {
            autobombaPrimeraDecision.transform.localPosition = mostrarInicial
                ? posicionesLocales[indice] : posicionesPasoTres[indice];
            decisionAplicada = decision;
        }
        if (objetivo != null) objetivo.decisionIdObjetivo = mostrarInicial ? "" : decision;
        if (autobombaPrimeraDecision.GetComponent<D3ContactoAutobomba>() == null)
            autobombaPrimeraDecision.AddComponent<D3ContactoAutobomba>();
        if (!autobombaPrimeraDecision.activeSelf) autobombaPrimeraDecision.SetActive(true);
    }

    private static int IndiceDecisionTres(string decision)
    {
        switch (decision)
        {
            case "d3_autobomba_20m": return 0;
            case "d3_autobomba_8_10m": return 1;
            case "d3_autobomba_portal": return 2;
            case "d3_autobomba_darrere": return 3;
            default: return -1;
        }
    }

    private static int IndiceDecision(string decision)
    {
        switch (decision)
        {
            case "d1_parar_abans_volta": return 0;
            case "d1_parar_davant_portal": return 1;
            case "d1_enviar_binomi_escala": return 2;
            case "d1_esperar_autoescala": return 3;
            default: return -1;
        }
    }
}
