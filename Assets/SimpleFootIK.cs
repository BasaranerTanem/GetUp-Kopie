using UnityEngine;

public class SimpleFootIK : MonoBehaviour
{
    public Animator animator;
    public LayerMask groundLayer;

    public float raycastStartHeight = 1.5f;
    public float raycastDistance = 4f;
    public float groundCheckRadius = 0.08f;
    public float footOffset = 0.05f;
    public float ikWeight = 1f;
    public float rotationWeight = 0.35f;
    public float maxAnimatedFootHeightAboveGround = 0.25f;
    public float positionLerpSpeed = 12f;
    public float rotationLerpSpeed = 12f;
    public float maxFootCorrection = 0.35f;
    public bool verboseLogging = true;
    public bool logNearbyCollidersOnMiss = true;

    private Vector3 leftFootPosition;
    private Vector3 rightFootPosition;
    private Quaternion leftFootRotation = Quaternion.identity;
    private Quaternion rightFootRotation = Quaternion.identity;
    private bool leftFootInitialized;
    private bool rightFootInitialized;

    private void Reset()
    {
        animator = GetComponent<Animator>();
    }

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
    }

    private void OnAnimatorIK(int layerIndex)
    {
        if (animator == null)
        {
            Debug.LogWarning("No Animator assigned.");
            return;
        }

        if (!animator.isHuman)
        {
            Debug.LogWarning("Foot IK needs a Humanoid Animator.");
            return;
        }

        AdjustFoot(
            AvatarIKGoal.LeftFoot,
            HumanBodyBones.LeftFoot,
            ref leftFootPosition,
            ref leftFootRotation,
            ref leftFootInitialized
        );

        AdjustFoot(
            AvatarIKGoal.RightFoot,
            HumanBodyBones.RightFoot,
            ref rightFootPosition,
            ref rightFootRotation,
            ref rightFootInitialized
        );
    }

    private void AdjustFoot(
        AvatarIKGoal ikGoal,
        HumanBodyBones footBone,
        ref Vector3 smoothedPosition,
        ref Quaternion smoothedRotation,
        ref bool initialized
    )
    {
        Transform footTransform = animator.GetBoneTransform(footBone);
        if (footTransform == null)
        {
            Debug.LogWarning(footBone + " bone was not found on this avatar.");
            return;
        }

        Vector3 footPos = footTransform.position;
        float startHeight = Mathf.Max(0.01f, raycastStartHeight);
        Vector3 rayStart = footPos + Vector3.up * startHeight;

        Debug.DrawRay(rayStart, Vector3.down * raycastDistance, Color.red);

        Physics.SyncTransforms();

        if (TryGetGroundHit(rayStart, out RaycastHit hit))
        {
            if (verboseLogging)
            {
                string hitName = hit.collider != null ? hit.collider.name : "Ground Overlap";
                Debug.Log(ikGoal + " hit ground: " + hitName + " at " + hit.point);
            }

            float footHeightAboveGround = footPos.y - hit.point.y;
            if (footHeightAboveGround > maxAnimatedFootHeightAboveGround)
            {
                animator.SetIKPositionWeight(ikGoal, 0f);
                animator.SetIKRotationWeight(ikGoal, 0f);
                initialized = false;
                return;
            }

            Vector3 targetPosition = hit.point + Vector3.up * footOffset;
            Vector3 animatedPosition = animator.GetIKPosition(ikGoal);
            Vector3 correction = targetPosition - animatedPosition;
            if (correction.magnitude > maxFootCorrection)
                targetPosition = animatedPosition + correction.normalized * maxFootCorrection;

            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, hit.normal);
            if (forward.sqrMagnitude < 0.001f)
                forward = Vector3.ProjectOnPlane(footTransform.forward, hit.normal);

            Quaternion targetRotation = Quaternion.LookRotation(forward, hit.normal);

            float positionT = 1f - Mathf.Exp(-positionLerpSpeed * Time.deltaTime);
            float rotationT = 1f - Mathf.Exp(-rotationLerpSpeed * Time.deltaTime);

            if (!initialized)
            {
                smoothedPosition = targetPosition;
                smoothedRotation = targetRotation;
                initialized = true;
            }
            else
            {
                smoothedPosition = Vector3.Lerp(smoothedPosition, targetPosition, positionT);
                smoothedRotation = Quaternion.Slerp(smoothedRotation, targetRotation, rotationT);
            }

            animator.SetIKPositionWeight(ikGoal, ikWeight);
            animator.SetIKRotationWeight(ikGoal, rotationWeight);
            animator.SetIKPosition(ikGoal, smoothedPosition);
            animator.SetIKRotation(ikGoal, smoothedRotation);
        }
        else
        {
            if (verboseLogging)
            {
                LogRaycastDiagnostics(ikGoal, rayStart);
                if (logNearbyCollidersOnMiss)
                    LogNearbyColliders(ikGoal, rayStart);

                Debug.LogWarning(
                    ikGoal + " did not hit ground. Ray start: " + rayStart +
                    ", ray end: " + (rayStart + Vector3.down * raycastDistance) +
                    ", foot position: " + footPos +
                    ", ground mask bits: " + groundLayer.value
                );
            }

            animator.SetIKPositionWeight(ikGoal, 0f);
            animator.SetIKRotationWeight(ikGoal, 0f);
            initialized = false;
        }
    }

    private bool TryGetGroundHit(Vector3 rayStart, out RaycastHit hit)
    {
        if (Physics.SphereCast(
                rayStart,
                groundCheckRadius,
                Vector3.down,
                out hit,
                raycastDistance,
                groundLayer,
                QueryTriggerInteraction.Ignore
            ))
        {
            return true;
        }

        if (Physics.Raycast(rayStart, Vector3.down, out hit, raycastDistance, groundLayer, QueryTriggerInteraction.Ignore))
            return true;

        Vector3 rayEnd = rayStart + Vector3.down * raycastDistance;
        Vector3 overlapCenter = (rayStart + rayEnd) * 0.5f;
        Vector3 overlapHalfExtents = new Vector3(
            Mathf.Max(groundCheckRadius, 0.05f),
            raycastDistance * 0.5f,
            Mathf.Max(groundCheckRadius, 0.05f)
        );

        Collider[] overlaps = Physics.OverlapBox(
            overlapCenter,
            overlapHalfExtents,
            Quaternion.identity,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );

        Collider closestGround = null;
        float closestY = float.NegativeInfinity;

        foreach (Collider collider in overlaps)
        {
            if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy)
                continue;

            Bounds bounds = collider.bounds;
            if (bounds.max.y > rayStart.y || bounds.max.y < rayEnd.y)
                continue;

            if (bounds.max.y > closestY)
            {
                closestY = bounds.max.y;
                closestGround = collider;
            }
        }

        if (closestGround == null)
            return TryGetGroundFromColliderBounds(rayStart, rayEnd, out hit);

        hit = new RaycastHit
        {
            point = new Vector3(rayStart.x, closestY, rayStart.z),
            normal = Vector3.up
        };

        return true;
    }

    private bool TryGetGroundFromColliderBounds(Vector3 rayStart, Vector3 rayEnd, out RaycastHit hit)
    {
        Collider[] colliders = FindObjectsByType<Collider>(FindObjectsSortMode.None);
        float radius = Mathf.Max(groundCheckRadius, 0.05f);
        float closestY = float.NegativeInfinity;

        foreach (Collider collider in colliders)
        {
            if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy)
                continue;

            if ((groundLayer.value & (1 << collider.gameObject.layer)) == 0)
                continue;

            Bounds bounds = collider.bounds;
            if (bounds.max.y > rayStart.y || bounds.max.y < rayEnd.y)
                continue;

            bool overlapsX = rayStart.x >= bounds.min.x - radius && rayStart.x <= bounds.max.x + radius;
            bool overlapsZ = rayStart.z >= bounds.min.z - radius && rayStart.z <= bounds.max.z + radius;
            if (!overlapsX || !overlapsZ)
                continue;

            if (bounds.max.y > closestY)
                closestY = bounds.max.y;
        }

        if (closestY == float.NegativeInfinity)
        {
            hit = default;
            return false;
        }

        hit = new RaycastHit
        {
            point = new Vector3(rayStart.x, closestY, rayStart.z),
            normal = Vector3.up
        };

        return true;
    }

    private void LogNearbyColliders(AvatarIKGoal ikGoal, Vector3 rayStart)
    {
        Collider[] colliders = FindObjectsByType<Collider>(FindObjectsSortMode.None);
        int logged = 0;

        foreach (Collider collider in colliders)
        {
            if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy)
                continue;

            Vector3 closestPoint = collider.bounds.ClosestPoint(rayStart);
            float distance = Vector3.Distance(rayStart, closestPoint);
            if (distance > 5f)
                continue;

            Debug.LogWarning(
                ikGoal + " nearby collider: " + collider.name +
                ", type: " + collider.GetType().Name +
                ", layer: " + LayerMask.LayerToName(collider.gameObject.layer) +
                " (" + collider.gameObject.layer + ")" +
                ", bounds: " + collider.bounds +
                ", closest bounds point: " + closestPoint +
                ", distance from ray start: " + distance
            );

            logged++;
            if (logged >= 8)
                break;
        }

        if (logged == 0)
            Debug.LogWarning(ikGoal + " found no enabled active 3D colliders within 5 units of the ray start.");
    }

    private void LogRaycastDiagnostics(AvatarIKGoal ikGoal, Vector3 rayStart)
    {
        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit anyHit, raycastDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            Debug.LogWarning(
                ikGoal + " ray hit without ground mask: " + anyHit.collider.name +
                " on layer " + LayerMask.LayerToName(anyHit.collider.gameObject.layer) +
                " (" + anyHit.collider.gameObject.layer + ") at " + anyHit.point
            );
        }
        else
        {
            Debug.LogWarning(ikGoal + " ray hit nothing at all without ground mask.");
        }

        Vector3 rayEnd = rayStart + Vector3.down * raycastDistance;
        if (Physics.Raycast(rayEnd, Vector3.up, out RaycastHit reverseHit, raycastDistance, groundLayer, QueryTriggerInteraction.Ignore))
        {
            Debug.LogWarning(
                ikGoal + " reverse ray hit ground: " + reverseHit.collider.name +
                " at " + reverseHit.point +
                ". This usually means the ground mesh is back-facing to the downward ray."
            );
        }
    }
}
