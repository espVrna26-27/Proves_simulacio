using System.Collections;
using UnityEngine;

public sealed class OpenableElement : MonoBehaviour, IInteractable
{
    public Transform[] hinges;
    public float[] angles;
    public bool sliding;
    public Vector3[] slideOffsets;
    public float speed = 5f;
    private Quaternion[] closedRotations;
    private Vector3[] closedPositions;
    private bool open;
    private Coroutine movement;

    private void Awake()
    {
        closedRotations = new Quaternion[hinges.Length];
        closedPositions = new Vector3[hinges.Length];
        for (int i = 0; i < hinges.Length; i++)
            if (hinges[i] != null) { closedRotations[i] = hinges[i].localRotation; closedPositions[i] = hinges[i].localPosition; }
    }

    private void OnDisable()
    {
        if (movement == null) return;
        StopCoroutine(movement);
        movement = null;
    }

    public bool IsOpen => open;

    public void Interact() { Toggle(); }

    public void Toggle() { SetOpen(!open); }

    // Permite que un evento de la mision abra o cierre el elemento sin invertir su estado.
    public void SetOpen(bool abierto)
    {
        if (open == abierto) return;
        open = abierto;
        if (movement != null) StopCoroutine(movement);
        movement = StartCoroutine(MoveToTarget());
    }

    private IEnumerator MoveToTarget()
    {
        yield return null;
        bool moving;
        do
        {
            float blend = 1f - Mathf.Exp(-speed * Time.deltaTime);
            moving = false;
            for (int i = 0; i < hinges.Length; i++)
            {
                if (hinges[i] == null) continue;
                if (sliding)
                {
                    Vector3 offset = open && i < slideOffsets.Length ? slideOffsets[i] : Vector3.zero;
                    Vector3 target = closedPositions[i] + offset;
                    hinges[i].localPosition = Vector3.Lerp(hinges[i].localPosition, target, blend);
                    if ((hinges[i].localPosition - target).sqrMagnitude <= 0.000001f || speed <= 0f)
                        hinges[i].localPosition = target;
                    else
                        moving = true;
                }
                else
                {
                    float angle = open && i < angles.Length ? angles[i] : 0f;
                    Quaternion target = closedRotations[i] * Quaternion.Euler(0f, angle, 0f);
                    hinges[i].localRotation = Quaternion.Slerp(hinges[i].localRotation, target, blend);
                    if (Quaternion.Angle(hinges[i].localRotation, target) <= 0.05f || speed <= 0f)
                        hinges[i].localRotation = target;
                    else
                        moving = true;
                }
            }
            if (moving) yield return null;
        } while (moving);
        movement = null;
    }
}
