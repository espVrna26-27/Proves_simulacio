using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class CheckpointManager : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private PlayerController player;
    [SerializeField] private TimerController timer;

    private CharacterController characterController;

    private GameManager gameManager => MissionManager.Instance != null ? MissionManager.Instance.gameManager : null;

    // Estado del jugador y del tiempo.
    private Vector3 checkpointPosition;
    private Quaternion checkpointRotation;
    private float checkpointTime;
    private bool hasCheckpoint;

    // Estado de la misi�n.
    private MissionCheckpointState missionCheckpoint;

    [Header("Vecinos con NavMesh")]
    [SerializeField] private ClickToMove[] vecinos;

    private class EstadoVecino
    {
        public ClickToMove vecino;
        public bool activo;
        public Vector3 posicion;
        public Quaternion rotacion;
        public bool estabaCaminando;
    }

    private readonly List<EstadoVecino> vecinosCheckpoint = new List<EstadoVecino>();

    // Estado de los objetivos.
    private readonly List<ObjectiveGroupCheckpoint> gruposCheckpoint = new List<ObjectiveGroupCheckpoint>();

    private readonly List<ObjectiveTriggerCheckpoint> individualPointsCheckpoint = new List<ObjectiveTriggerCheckpoint>();

    // Estado de los di�logos.
    private readonly Dictionary<DialogueTrigger, bool> dialogosCheckpoint = new Dictionary<DialogueTrigger, bool>();

    private void Awake()
    {
        if (player != null)
        {
            characterController = player.GetComponent<CharacterController>();
        }
    }
    /*
    private bool ReferenciasValidas()
    {
        if (player == null || characterController == null)
        {
            Debug.LogError("CheckpointManager: falta asignar el Player o su CharacterController.", this);
            return false;
        }

        if (timer == null)
        {
            Debug.LogError("CheckpointManager: falta asignar el TimerController.", this);
            return false;
        }

        if (MissionManager.Instance == null)
        {
            Debug.LogError("CheckpointManager: no se encuentra MissionManager.", this);
            return false;
        }

        return true;
    }
    */
    public void CreateCheckpoint()
    {
        //if (!ReferenciasValidas()) return;

        MissionCheckpointState newMissionState = CaptureCheckpointState();
        /*
        if (nuevoEstadoMision == null)
        {
            Debug.LogWarning("No se ha podido crear el checkpoint: no hay una misi�n activa.", this);
            return;
        }
        */
        checkpointPosition = player.transform.position;
        checkpointRotation = player.transform.rotation;
        checkpointTime = timer.GetCurrentTime();

        missionCheckpoint = newMissionState;

        SaveObjectivesState();
        SaveDialoguesState();
        GuardarVecinos();

        hasCheckpoint = true;
        Debug.Log("Checkpoint creado");
    }

    public void Respawn()
    {
        if (!hasCheckpoint)
        {
            Debug.Log("No hay ning�n checkpoint creado");
            return;
        }

        //if (!ReferenciasValidas()) return;

        // Desactivamos el CharacterController mientras movemos al jugador.
        bool controllerEstabaActivo = characterController.enabled;
        characterController.enabled = false;

        player.transform.SetPositionAndRotation(checkpointPosition, checkpointRotation);

        characterController.enabled = controllerEstabaActivo;

        timer.SetCurrentTime(checkpointTime);

        // El orden importa: los objetivos y di�logos consultan la misi�n.
        RestoreCheckpointState(missionCheckpoint);
        RestoreObjectivesState();
        RestoreDialoguesState();
        RestaurarVecinos();

        Debug.Log("Volviendo al checkpoint");
    }

    private MissionCheckpointState CaptureCheckpointState()
    {
        MissionManager manager = MissionManager.Instance;
        if (manager == null) return null;
        if (manager.misionActual == null || manager.pasoActual == null)
            return null;

        MissionCheckpointState state = new MissionCheckpointState();

        state.missionData = manager.misionActual;
        state.missionId = manager.misionActual.missionId;
        state.stepId = manager.pasoActual.stepId;
        state.currentStepId = manager.StepActualId;
        state.nextStepId = manager.pasoSiguienteId;
        state.decisionId = manager.DecisionActualId;
        state.activeStepId = manager.StepActualId;

        state.flags = new Dictionary<string, bool>(manager.flagsEstado);
        state.decisionsByStep = new Dictionary<string, string>(manager.decisionesPorPaso);

        state.objectiveTitle = manager.tituloObjectivoActual.text;
        state.objectiveDescription = manager.textoObjetivoActual.text;
        state.progresoDespliegueAutoescala = manager.vehicleManager.DespliegueAutoescala != null ? manager.vehicleManager.DespliegueAutoescala.Progreso : 0f;
        state.bomberoPrioridadesUsado = manager.bomberoPrioridades != null && manager.bomberoPrioridades.YaUsado;
        if (manager.equipoInterior != null) manager.equipoInterior.Guardar(state);
        OpenableElement ventanaD8 = manager.gameManager.ObtenerVentanaPasoOcho();
        state.ventanaD8Abierta = ventanaD8 != null && ventanaD8.IsOpen;
        state.vecinoConversacionUsado = manager.vecinoConversacion != null && manager.vecinoConversacion.YaUsado;
        DialogueTrigger bombero = manager.bomberoSeguridad != null ? manager.bomberoSeguridad.GetComponent<DialogueTrigger>() : null;
        state.bomberoConversacionUsado = bombero != null && bombero.YaUsado;
        manager.policiaManager.GuardarPolicias(state);

        return state;
    }

    private void RestoreCheckpointState(MissionCheckpointState state)
    {
        MissionManager manager = MissionManager.Instance;
        if (state == null || manager == null) return;
        manager.vehicleManager.CancelarViajeAutobomba();
        manager.saltarMovimientoAlRestaurar = true;
        manager.ubicacionAutobombaAplicada = null;
        manager.vehicleManager.CancelarLlegadaAutoescala();

        if (state.missionData == null)
        {
            Debug.LogError("No hay datos de misi�n guardados.");
            return;
        }

        // Recuperamos la misión original
        manager.misionActual = state.missionData;

        // Reconstruimos el diccionario de pasos
        manager.mapaPasos.Clear();

        foreach (StepData step in manager.misionActual.steps)
        {
            if (!manager.mapaPasos.ContainsKey(step.stepId))
            {
                manager.mapaPasos.Add(step.stepId, step);
            }
        }

        // Recuperamos el paso anterior
        if (!manager.mapaPasos.TryGetValue(state.stepId, out StepData pasoRestaurado))
        {
            Debug.LogError("No se encuentra el paso del checkpoint.");
            return;
        }

        manager.pasoActual = pasoRestaurado;
        manager.pasoSiguienteId = state.nextStepId;
        manager.StepActualId = state.activeStepId;
        manager.DecisionActualId = state.decisionId;
        manager.StepActualId = string.IsNullOrEmpty(state.currentStepId) ? state.stepId : state.currentStepId;
        manager.gameManager.ActualizarVentanaVecino(manager);
        manager.decisionesPorPaso = state.decisionsByStep != null
            ? new Dictionary<string, string>(state.decisionsByStep)
            : new Dictionary<string, string>();
        if (manager.objetivoCompartido != null && manager.pasoActual.decisions != null)
        {
            DecisionData restaurada = manager.pasoActual.decisions.Find(d => d.decisionId == manager.DecisionActualId);
            if (restaurada != null && restaurada.teObjectiu)
            {
                manager.objetivoCompartido.decisionIdObjetivo = restaurada.decisionId;
                manager.objetivoCompartido.transform.localPosition = manager.gameManager.PosicionTrigger(manager.pasoActual, restaurada, manager);
            }
        }

        // Recuperamos los flags
        manager.flagsEstado.Clear();

        if (state.flags != null)
        {
            foreach (var flag in state.flags)
            {
                manager.flagsEstado.Add(flag.Key, flag.Value);
            }
        }

        // Recuperamos el HUD
        manager.tituloObjectivoActual.text = state.objectiveTitle;
        manager.textoObjetivoActual.text = state.objectiveDescription;
        if (manager.bomberoPrioridades != null) manager.bomberoPrioridades.RestaurarUsado(state.bomberoPrioridadesUsado);
        OpenableElement ventanaD8 = manager.gameManager.ObtenerVentanaPasoOcho();
        if (ventanaD8 != null) ventanaD8.SetOpen(state.ventanaD8Abierta);
        if (manager.StepActualId == "step_seguretat_inicial" && !string.IsNullOrEmpty(manager.DecisionActualId))
            manager.policiaManager.PrepararObjetivosSeguridad(manager.DecisionActualId);
        else if (manager.grupoSeguridad != null) manager.grupoSeguridad.SetActivo(false);
        if (manager.vecinoConversacion != null) manager.vecinoConversacion.RestaurarUsado(state.vecinoConversacionUsado);
        DialogueTrigger bombero = manager.bomberoSeguridad != null ? manager.bomberoSeguridad.GetComponent<DialogueTrigger>() : null;
        if (bombero != null) bombero.RestaurarUsado(state.bomberoConversacionUsado);
        manager.policiaManager.RestaurarPolicias(state);
        if (manager.equipoInterior != null) manager.equipoInterior.Restaurar(state);
        manager.restaurandoDespliegue = true;
        manager.progresoDespliegueRestaurado = state.progresoDespliegueAutoescala;
        manager.ActualizarElementosEscena();
        manager.restaurandoDespliegue = false;
        manager.gameManager.PosicionarEquiposPasoOcho(manager);

        manager.panelDecisiones.SetActive(false);
        manager.columnaObjetivo.SetActive(true);

        gameManager.DesbloquearAcciones();

        Debug.Log("Misi�n y paso del checkpoint restaurados: " + state.missionId + " / " + state.stepId);
    }

    private void SaveObjectivesState()
    {
        gruposCheckpoint.Clear();
        individualPointsCheckpoint.Clear();

        ObjectiveGroup[] grupos = FindObjectsByType<ObjectiveGroup>(FindObjectsInactive.Include);

        foreach (ObjectiveGroup grupo in grupos)
        {
            ObjectiveGroupCheckpoint groupState = new ObjectiveGroupCheckpoint();

            groupState.grupo = grupo;
            groupState.grupoActivo = grupo.gameObject.activeSelf;
            groupState.puntosCompletados = grupo.GetPuntosCompletados();
            groupState.textoBaseObjetivo = grupo.GetTextoBaseObjetivo();

            ObjectiveTrigger[] puntos = grupo.GetComponentsInChildren<ObjectiveTrigger>(true);

            foreach (ObjectiveTrigger punto in puntos)
            {
                groupState.puntos.Add(new ObjectiveTriggerCheckpoint
                {
                    trigger = punto,
                    activo = punto.gameObject.activeSelf
                });
            }

            gruposCheckpoint.Add(groupState);
        }

        ObjectiveTrigger[] allPoints = FindObjectsByType<ObjectiveTrigger>(FindObjectsInactive.Include);

        foreach (ObjectiveTrigger point in allPoints)
        {
            if (point.GetComponentInParent<ObjectiveGroup>() == null)
            {
                individualPointsCheckpoint.Add(
                    new ObjectiveTriggerCheckpoint
                    {
                        trigger = point,
                        activo = point.gameObject.activeSelf
                    }
                );
            }
        }
    }

    private void RestoreObjectivesState()
    {
        foreach (ObjectiveGroupCheckpoint groupState in gruposCheckpoint)
        {
            if (groupState.grupo != null)
            {
                groupState.grupo.gameObject.SetActive(true);

                foreach (ObjectiveTriggerCheckpoint pointState in groupState.puntos)
                {
                    if (pointState.trigger != null)
                    {
                        pointState.trigger.gameObject.SetActive(pointState.activo);
                    }
                }

                groupState.grupo.RestoreProgress(groupState.puntosCompletados, groupState.textoBaseObjetivo);

                groupState.grupo.gameObject.SetActive(groupState.grupoActivo);
            }   
        }

        foreach (ObjectiveTriggerCheckpoint pointState in individualPointsCheckpoint)
        {
            if (pointState.trigger != null)
            {
                pointState.trigger.gameObject.SetActive(pointState.activo);
            }
        }
    }

    private void SaveDialoguesState()
    {
        dialogosCheckpoint.Clear();

        DialogueTrigger[] dialogos = FindObjectsByType<DialogueTrigger>(FindObjectsInactive.Include);

        foreach (DialogueTrigger dialogo in dialogos)
        {
            dialogosCheckpoint.Add(dialogo, dialogo.GetYaUsado());
        }
    }

    private void RestoreDialoguesState()
    {
        foreach (var estado in dialogosCheckpoint)
        {
            if (estado.Key != null)
            {
                estado.Key.RestoreYaUsado(estado.Value);
            }
        }
    }


    private void GuardarVecinos()
    {
        vecinosCheckpoint.Clear();

        if (vecinos == null) return;

        foreach (ClickToMove vecino in vecinos)
        {
            if (vecino == null) continue;

            NavMeshAgent agente = vecino.GetComponent<NavMeshAgent>();

            bool caminando = agente != null &&
                             agente.isActiveAndEnabled &&
                             agente.isOnNavMesh &&
                             (agente.pathPending || agente.hasPath);

            vecinosCheckpoint.Add(new EstadoVecino
            {
                vecino = vecino,
                activo = vecino.gameObject.activeSelf,
                posicion = vecino.transform.position,
                rotacion = vecino.transform.rotation,
                estabaCaminando = caminando
            });
        }
    }

    private void RestaurarVecinos()
    {
        foreach (EstadoVecino estado in vecinosCheckpoint)
        {
            if (estado.vecino == null) continue;

            GameObject objeto = estado.vecino.gameObject;
            NavMeshAgent agente = objeto.GetComponent<NavMeshAgent>();

            objeto.SetActive(false);

            objeto.transform.position = estado.posicion;
            objeto.transform.rotation = estado.rotacion;

            objeto.SetActive(estado.activo);

            if (!estado.activo || agente == null)
                continue;

            if (!agente.isOnNavMesh || !agente.Warp(estado.posicion))
            {
                Debug.LogWarning(
                    "No se ha podido restaurar al vecino sobre la NavMesh.",
                    objeto
                );

                continue;
            }

            objeto.transform.rotation = estado.rotacion;
            agente.ResetPath();

            if (estado.estabaCaminando && estado.vecino.Destino != null)
            {
                agente.SetDestination(estado.vecino.Destino.position);
            }
        }
    }
}