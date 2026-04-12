using UnityEngine;
using UnityEngine.Timeline;

[CreateAssetMenu(menuName = "Game/Level Data")]
public class LevelData : ScriptableObject
{
    public TimelineAsset coachTimeline;   // Timeline for this level
    public float playerTurnDuration = 5f; // How long player turn lasts
}
