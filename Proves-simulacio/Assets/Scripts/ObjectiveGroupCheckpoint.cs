using System.Collections.Generic;
using UnityEngine;

public class ObjectiveGroupCheckpoint  // Almacena el estado de un grupo de objetivos y sus puntos de control
{
    public ObjectiveGroup grupo;
    public bool grupoActivo;

    public int puntosCompletados;
    public string textoBaseObjetivo;

    public List<ObjectiveTriggerCheckpoint> puntos = new List<ObjectiveTriggerCheckpoint>();
}

public class ObjectiveTriggerCheckpoint
{
    public ObjectiveTrigger trigger;
    public bool activo;
}