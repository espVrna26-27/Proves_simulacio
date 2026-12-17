using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class CheckpointManager : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private PlayerController player;
    [SerializeField] private TimerController timer;

    private CharacterController characterController;

    // Estado del jugador y del tiempo.
    private Vector3 checkpointPosition;
    private Quaternion checkpointRotation;
    private float checkpointTime;
    private bool hasCheckpoint;

    // Estado de la misión.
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

    // Estado de los diálogos.
    private readonly Dictionary<DialogueTrigger, bool> dialogosCheckpoint = new Dictionary<DialogueTrigger, bool>();

    private void Awake()
    {
        if (player != null)
        {
            characterController = player.GetComponent<CharacterController>();
        }
    }
    
    public void CreateCheckpoint()
    {
        //if (!ReferenciasValidas()) return;

        MissionCheckpointState newMissionState = DecisionsUIManager.Instance.CaptureCheckpointState();
       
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
            Debug.Log("No hay ningún checkpoint creado");
            return;
        }

        //if (!ReferenciasValidas()) return;

        // Desactivamos el CharacterController mientras movemos al jugador.
        bool controllerEstabaActivo = characterController.enabled;
        characterController.enabled = false;

        player.transform.SetPositionAndRotation(checkpointPosition, checkpointRotation);

        characterController.enabled = controllerEstabaActivo;

        timer.SetCurrentTime(checkpointTime);

        // El orden importa: los objetivos y diálogos consultan la misión.
        DecisionsUIManager.Instance.RestoreCheckpointState(missionCheckpoint);
        RestoreObjectivesState();
        RestoreDialoguesState();
        RestaurarVecinos();

        Debug.Log("Volviendo al checkpoint");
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