using System.Reflection;
using UnityEngine;
using Meta.XR.Movement.Utils;

public class AddMirrorTransformsToSidekick : MonoBehaviour
{
    [Header("The player / character to copy from")]
    [SerializeField] private Transform targetCharacter;

    [Header("Offset from target")]
    [SerializeField] private Vector3 sidekickOffset = new Vector3(0f, 0f, 2f);



    private void Start()
    {
        AddMirrorToSidekick();
    }

    public void AddMirrorToSidekick()
    {
        GameObject character = SidekickCharacterManager.Instance?.CurrentCharacter;

        if (character == null)
        {
            Debug.LogWarning("No Sidekick current character found.");
            return;
        }

        if (targetCharacter == null)
        {
            Debug.LogWarning("Target character is not assigned.");
            return;
        }

        // Move Sidekick 2 units away from target/player
        character.transform.position = targetCharacter.position + sidekickOffset;

        // Make Sidekick face the player
        FaceTarget(character.transform, targetCharacter);

        // Add MirrorTransforms if missing
        MirrorTransforms mirror = character.GetComponent<MirrorTransforms>();

        if (mirror == null)
        {
            mirror = character.AddComponent<MirrorTransforms>();
        }

        // Set private fields on MirrorTransforms
        SetPrivateField(mirror, "_target", targetCharacter);

        // Important: do NOT mirror positions,
        // otherwise Sidekick snaps onto the player.
        SetPrivateField(mirror, "_mirrorPositions", true);

        // Usually keep rotations on
        SetPrivateField(mirror, "_mirrorRotations", true);

        // Usually turn scales off unless you really need them
        SetPrivateField(mirror, "_mirrorScales", false);

        // Optional: local mode usually works better for bone mirroring
        SetPrivateField(mirror, "_isLocal", true);

        // Build bone pairs
        InvokePrivateMethod(mirror, "FindBonePairs");
        RemoveRootBonePair(mirror, character.transform);

        // Initialize internal arrays
        mirror.Start();

        // Set position again after initialization, just in case
        character.transform.position = targetCharacter.position + sidekickOffset;

        // Face player again after initialization
        FaceTarget(character.transform, targetCharacter);

        Debug.Log("MirrorTransforms added to Sidekick without modifying MirrorTransforms.cs");
    }

    private void FaceTarget(Transform character, Transform target)
    {
        Vector3 directionToPlayer = target.position - character.position;
        directionToPlayer.y = 0f;

        if (directionToPlayer == Vector3.zero)
        {
            return;
        }

        character.rotation = Quaternion.LookRotation(directionToPlayer);
    }

    private void RemoveRootBonePair(MirrorTransforms mirror, Transform characterRoot)
    {
        FieldInfo bonePairsField = mirror.GetType().GetField(
            "_bonePairs",
            BindingFlags.NonPublic | BindingFlags.Instance
        );

        if (bonePairsField == null)
        {
            Debug.LogError("Could not find field: _bonePairs");
            return;
        }

        System.Array bonePairs = bonePairsField.GetValue(mirror) as System.Array;

        if (bonePairs == null || bonePairs.Length == 0)
        {
            return;
        }

        System.Type bonePairType = bonePairs.GetType().GetElementType();
        FieldInfo jointField = bonePairType.GetField("Joint");

        if (jointField == null)
        {
            Debug.LogError("Could not find Joint field on bone pair.");
            return;
        }

        int keptCount = 0;

        for (int i = 0; i < bonePairs.Length; i++)
        {
            object bonePair = bonePairs.GetValue(i);
            Transform joint = jointField.GetValue(bonePair) as Transform;

            if (joint != characterRoot)
            {
                keptCount++;
            }
        }

        System.Array filteredBonePairs = System.Array.CreateInstance(bonePairType, keptCount);
        int filteredIndex = 0;

        for (int i = 0; i < bonePairs.Length; i++)
        {
            object bonePair = bonePairs.GetValue(i);
            Transform joint = jointField.GetValue(bonePair) as Transform;

            if (joint == characterRoot)
            {
                continue;
            }

            filteredBonePairs.SetValue(bonePair, filteredIndex);
            filteredIndex++;
        }

        bonePairsField.SetValue(mirror, filteredBonePairs);
    }

    private void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.NonPublic | BindingFlags.Instance
        );

        if (field == null)
        {
            Debug.LogError("Could not find field: " + fieldName);
            return;
        }

        field.SetValue(target, value);
    }

    private void InvokePrivateMethod(object target, string methodName)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.NonPublic | BindingFlags.Instance
        );

        if (method == null)
        {
            Debug.LogError("Could not find method: " + methodName);
            return;
        }

        method.Invoke(target, null);
    }
}
