using System.Collections.Generic;
using UnityEngine;

public class MissionCheckpointState // Guarda una copia del estado de la misión 
{
    public MissionData missionData;

    public string missionId;
    public string stepId;
    public string nextStepId;
    public string decisionId;
    public string activeStepId;

    public Dictionary<string, bool> flags;

    public string objectiveTitle;
    public string objectiveDescription;
}