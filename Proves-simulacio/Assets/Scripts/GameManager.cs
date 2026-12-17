using UnityEngine;

public class GameManager : MonoBehaviour
{
    private OpenableElement ventanaVentilacionD8;

    public void TerminarPartida(GameObject panelDecisiones, GameObject objetivo, GameObject gameOver)
    {
        panelDecisiones.SetActive(false);
        objetivo.SetActive(false);
        if (gameOver != null) gameOver.SetActive(true);
        BloquearAcciones();
    }

    internal Vector3 PosicionTrigger(StepData paso, DecisionData decision, MissionManager manager)
    {
        Vector3 posicion = decision.posicioObjectiu;
        if (paso == null || manager.objetivoCompartido == null) return posicion;
        Transform padre = manager.objetivoCompartido.transform.parent;
        Vector3 mundo = padre != null ? padre.TransformPoint(posicion) : posicion;

        if ((paso.stepId == "step_emplacament_autoescala" ||
             decision.decisionId == "d6_rescat_immediat_aea") && manager.autoescala != null)
        {
            Vector3 puntoAutoescala = manager.vehicleManager.PosicionJuntoAutoescala();
            mundo.x = puntoAutoescala.x;
            mundo.z = puntoAutoescala.z;
        }
        else if ((paso.stepId == "step_seguretat_inicial" ||
                 decision.decisionId == "d6_acabar_pai_primer") && manager.bomberoSeguridad != null)
        {
            mundo.x = manager.bomberoSeguridad.position.x + 3f;
            mundo.z = manager.bomberoSeguridad.position.z;
        }
        else if (manager.vecinoDecisionSeis != null &&
                 (decision.decisionId == "d6_rescat_escala_interior" ||
                  decision.decisionId == "d6_fer_esperar_victima"))
        {
            // Punto provisional en la calle frente al edificio, a nivel del jugador.
            mundo.x = manager.vecinoDecisionSeis.transform.position.x +
                      (decision.decisionId == "d6_rescat_escala_interior" ? 5f : 0f);
            mundo.z = manager.vecinoDecisionSeis.transform.position.z - 4f;
        }
        if (paso.stepId == "step_emplacament_autoescala" || paso.stepId == "step_seguretat_inicial" ||
            paso.stepId == "step_victima_finestra")
            mundo = HotZoneTrigger.SituarFueraZonaCaliente(manager.zonaCaliente, mundo, 1.5f);
        return padre != null ? padre.InverseTransformPoint(mundo) : mundo;
    }

    internal void ActualizarVentanaVecino(MissionManager manager)
    {
        if (manager.ventanaVecino == null || manager.misionActual == null || manager.misionActual.steps == null) return;
        int pasoActualIndice = manager.misionActual.steps.FindIndex(p => p.stepId == manager.StepActualId);
        int pasoSeguridadIndice = manager.misionActual.steps.FindIndex(p => p.stepId == "step_seguretat_inicial");
        if (pasoActualIndice < 0 || pasoSeguridadIndice < 0) return;
        manager.ventanaVecino.SetOpen(pasoActualIndice >= pasoSeguridadIndice);
    }

    internal void PosicionarEquiposPasoOcho(MissionManager manager)
    {
        if (manager.StepActualId != "step_valoracio_treball_interior") return;
        if (manager.DecisionActualId == "d8_obrir_finestres_aea" && manager.bomberoAutoescalaD8 != null &&
            manager.autoescala != null && manager.autoescala.activeInHierarchy)
        {
            Vector3 posicion = manager.vehicleManager.PosicionJuntoAutoescala();
            if (manager.bomberoSeguridad != null) posicion.y = manager.bomberoSeguridad.position.y;
            manager.bomberoAutoescalaD8.position = HotZoneTrigger.SituarFueraZonaCaliente(manager.zonaCaliente, posicion, 3f);
        }
        if (manager.DecisionActualId == "d8_atac_defensiu_esperar" && manager.bomberoAutobombaD8 != null &&
            manager.vehicleManager.TryObtenerPuertaAutobomba(out Vector3 puerta))
        {
            puerta.x -= 2f;
            if (manager.bomberoSeguridad != null) puerta.y = manager.bomberoSeguridad.position.y;
            manager.bomberoAutobombaD8.position = HotZoneTrigger.SituarFueraZonaCaliente(manager.zonaCaliente, puerta, 3f);
        }
    }

    internal OpenableElement ObtenerVentanaPasoOcho()
    {
        if (ventanaVentilacionD8 != null) return ventanaVentilacionD8;
        GameObject edificio = GameObject.Find("Edifici");
        Transform ventana = edificio != null
            ? edificio.transform.Find("Apartaments/Planta 3/Apartament 1/Finestra petita lateral") : null;
        if (ventana != null) ventanaVentilacionD8 = ventana.GetComponent<OpenableElement>();
        return ventanaVentilacionD8;
    }

    public void RegistrarAccionDialogada(MissionManager manager, string decisionId)
    {
        if (manager.StepActualId != "step_valoracio_treball_interior" || decisionId != "d8_obrir_finestres_aea") return;
        OpenableElement ventana = ObtenerVentanaPasoOcho();
        if (ventana != null) ventana.SetOpen(true);
        else Debug.LogWarning("No se ha encontrado la ventana provisional del paso 8.", this);
    }

    internal void ReiniciarDialogosPasoOcho()
    {
        foreach (DialogueTrigger dialogo in FindObjectsByType<DialogueTrigger>(FindObjectsInactive.Include))
        {
            if (dialogo.stepIdRequerido != "step_valoracio_treball_interior") continue;
            dialogo.RestaurarUsado(false);
            dialogo.gameObject.SetActive(false);
        }
    }

    public void DesbloquearAcciones() 
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
        PlayerController.Instance.lookAction.Enable();
        PlayerController.Instance.moveAction.Enable();
        PlayerController.Instance.CreateCheckpointAction.Enable();
        PlayerController.Instance.RespawnAction.Enable();
    }
    public void BloquearAcciones()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        PlayerController.Instance.lookAction.Disable();
        PlayerController.Instance.moveAction.Disable();
        PlayerController.Instance.CreateCheckpointAction.Disable();
        PlayerController.Instance.RespawnAction.Disable();
    }
}
