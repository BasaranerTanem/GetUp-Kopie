using UnityEngine;

public class StageFollowFeet : MonoBehaviour
{
    [Header("Feet")]
    public Transform leftFoot;
    public Transform rightFoot;

    [Header("Stage")]
    public float stageTopOffset = 0f;   // if pivot is not exactly on top surface
    public float smoothSpeed = 8f;
    public bool onlyMoveY = true;

    void LateUpdate()
    {
        if (leftFoot == null || rightFoot == null) return;

        float lowestFootY = Mathf.Min(leftFoot.position.y, rightFoot.position.y);

        // where the top of the stage currently is
        float currentStageTopY = transform.position.y + stageTopOffset;

        // how much to move stage so its top meets the lowest foot
        float delta = lowestFootY - currentStageTopY;

        Vector3 targetPos = transform.position;

        if (onlyMoveY)
        {
            targetPos.y += delta;
        }

        transform.position = Vector3.Lerp(
            transform.position,
            targetPos,
            Time.deltaTime * smoothSpeed
        );
    }
}
