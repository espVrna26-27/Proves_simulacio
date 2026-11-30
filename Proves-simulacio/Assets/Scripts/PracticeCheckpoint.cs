using UnityEngine;
using UnityEngine.InputSystem;

public class PracticeCheckpoint : MonoBehaviour
{
    private CharacterController characterController;
    [SerializeField] private TimerController timer;

    private Vector3 checkpointPosition;
    private Quaternion checkpointRotation;
    private float checkpointTime;

    private bool hasCheckpoint = false;

    private void Start()
    {
        characterController = GetComponent<CharacterController>();

        // Guardamos la posición inicial del jugador
        checkpointPosition = transform.position;
        checkpointRotation = transform.rotation;
    }

    private void Update()
    {
        // G = Crear checkpoint
        if (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
        {
            CreateCheckpoint();
        }

        // R = Volver al checkpoint
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            Respawn();
        }
    }

    private void CreateCheckpoint()
    {
        checkpointPosition = transform.position;
        checkpointRotation = transform.rotation;

        checkpointTime = timer.GetCurrentTime();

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

        characterController.enabled = false;

        transform.SetPositionAndRotation(checkpointPosition, checkpointRotation);

        characterController.enabled = true;

        timer.SetCurrentTime(checkpointTime);

        Debug.Log("Volviendo al checkpoint");
    }
}