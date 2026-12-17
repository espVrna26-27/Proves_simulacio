using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class MissionData
{
    public string missionId;
    public string title;
    public string description;
    public string entry;
    public List<StepData> steps;
}

[System.Serializable]
public class StepData
{
    public string stepId;
    public string type;
    public string objectiveTitle;
    public string objectiveDescription;
    public List<string> activate;
    public List<DecisionData> decisions;
}

[System.Serializable]
public class DecisionData
{
    public string decisionId;
    public string decisionDescription;
    public string decisionDisplayedText;
    public string triggeredBy;
    public bool isCorrect;
    public bool endGame;
    public List<EffectData> effects;
    public string next;
    public bool teObjectiu;
    public Vector3 posicioObjectiu;
}

[System.Serializable]
public class EffectData
{
    public string flag;
    public bool value;
}

