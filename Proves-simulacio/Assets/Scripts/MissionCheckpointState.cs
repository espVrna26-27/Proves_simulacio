using System.Collections.Generic;
using UnityEngine;

public class MissionCheckpointState // Guarda una copia del estado de la misión 
{
    public MissionData missionData;

    public string missionId;
    public string stepId;
    public string currentStepId;
    public string nextStepId;
    public string decisionId;
    public string activeStepId;

    public Dictionary<string, bool> flags;
    public Dictionary<string, string> decisionsByStep;

    public string objectiveTitle;
    public string objectiveDescription;
    public bool bomberoPrioridadesUsado;
    public bool ventanaD8Abierta;
    public float progresoDespliegueAutoescala;
    public string decisionEquipoInterior;
    public bool objetivoInteriorPendiente;
    public Vector3 posicionEquipoInterior;
    public bool vecinoConversacionUsado;
    public bool bomberoConversacionUsado;
    public bool[] policiasActivos;
    public Vector3[] posicionesPolicias;
    public Quaternion[] rotacionesPolicias;
    public bool[] barrerasActivas;
    public int[] fasesPolicias;
    public Vector3[] escalasPolicias;
    public bool cochePoliciaActivo;
}