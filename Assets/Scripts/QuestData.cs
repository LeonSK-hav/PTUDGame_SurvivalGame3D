using System;
using System.Collections.Generic;
using UnityEngine;

public enum QuestObjectiveType
{
    KillZombies,
    ReachLevel,
    VisitMap,
    CollectKey,
    EquipArmor
}

[Serializable]
public class QuestObjective
{
    public string objectiveId;
    public string description;
    public QuestObjectiveType type;
    public string targetId;
    [Min(1)] public int targetCount = 1;
}

[CreateAssetMenu(fileName = "NewQuestData", menuName = "Quests/QuestData")]
public class QuestData : ScriptableObject
{
    public int episodeNumber = 1;
    public string title;
    [TextArea] public string storyText;
    public List<QuestObjective> objectives = new List<QuestObjective>();
    public float expReward = 200f;
    public int coinReward = 100;
}
