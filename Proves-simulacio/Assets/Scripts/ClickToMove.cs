using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class ClickToMove : MonoBehaviour
{
    [SerializeField] private Transform destino;
    public Transform Destino => destino; // Permite acceder al destino desde otros scripts sin exponerlo públicamente para modificarlo.

    private void Start()
    {
        NavMeshAgent agent = GetComponent<NavMeshAgent>();

        if (destino == null)
        {
            Debug.LogWarning("Asigna un destino al vecino en el Inspector.", this);
            return;
        }

        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh)
        {
            Debug.LogWarning("El NavMeshAgent debe estar activo y situado sobre la NavMesh.", this);
            return;
        }

        if (!agent.SetDestination(destino.position))
            Debug.LogWarning("No se ha podido solicitar una ruta hacia el destino.", this);
    }
}