using System.Collections.Generic;
using UnityEngine;

public class ReplaceCharacter : MonoBehaviour
{
    [Header("Character B: target character whose renderers will be replaced")]
    public GameObject characterB;

    [Header("Optional: where copied renderers should be placed on Character B")]
    public Transform targetVisualParent;

    [Header("If true, old renderers on Character B are destroyed. If false, only disabled.")]
    public bool destroyOldRenderers = true;

    private void Start()
    {
        ReplaceRenderers();
    }

    [ContextMenu("Replace B Renderers With A")]
    public void ReplaceRenderers()
    {
        GameObject characterA = SidekickCharacterManager.Instance?.CurrentCharacter;

        if (characterA == null)
        {
            Debug.LogWarning("Character A not found: CurrentCharacter is null.");
            return;
        }

        if (characterB == null)
        {
            Debug.LogWarning("Character B is not assigned.");
            return;
        }

        Transform parentForNewRenderers = targetVisualParent != null
            ? targetVisualParent
            : characterB.transform;

        ReplaceAvatar(characterA, characterB);

        // Build bone lookup from Character B
        Dictionary<string, Transform> bonesB = new Dictionary<string, Transform>();

        foreach (Transform t in characterB.GetComponentsInChildren<Transform>(true))
        {
            if (!bonesB.ContainsKey(t.name))
                bonesB.Add(t.name, t);
        }

        // Remove / disable old visible renderers from Character B
        RemoveOldRenderers(characterB);

        // Copy SkinnedMeshRenderers from Character A to Character B
        foreach (SkinnedMeshRenderer sourceRenderer in characterA.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            GameObject newRendererObject = new GameObject(sourceRenderer.gameObject.name);
            newRendererObject.transform.SetParent(parentForNewRenderers, false);

            SkinnedMeshRenderer newRenderer = newRendererObject.AddComponent<SkinnedMeshRenderer>();

            newRenderer.sharedMesh = sourceRenderer.sharedMesh;
            newRenderer.sharedMaterials = sourceRenderer.sharedMaterials;

            // Remap bones from A skeleton to B skeleton by bone name
            Transform[] newBones = new Transform[sourceRenderer.bones.Length];

            for (int i = 0; i < sourceRenderer.bones.Length; i++)
            {
                Transform sourceBone = sourceRenderer.bones[i];

                if (sourceBone != null && bonesB.TryGetValue(sourceBone.name, out Transform matchingBoneB))
                {
                    newBones[i] = matchingBoneB;
                }
                else
                {
                    Debug.LogWarning($"Could not find matching bone on Character B for: {sourceBone?.name}");
                    newBones[i] = null;
                }
            }

            newRenderer.bones = newBones;

            if (sourceRenderer.rootBone != null &&
                bonesB.TryGetValue(sourceRenderer.rootBone.name, out Transform matchingRootBone))
            {
                newRenderer.rootBone = matchingRootBone;
            }

            newRenderer.updateWhenOffscreen = sourceRenderer.updateWhenOffscreen;
            newRenderer.localBounds = sourceRenderer.localBounds;
        }

        // Copy normal MeshRenderers from Character A to Character B
        foreach (MeshRenderer sourceRenderer in characterA.GetComponentsInChildren<MeshRenderer>(true))
        {
            MeshFilter sourceFilter = sourceRenderer.GetComponent<MeshFilter>();

            if (sourceFilter == null)
                continue;

            GameObject newRendererObject = new GameObject(sourceRenderer.gameObject.name);
            newRendererObject.transform.SetParent(parentForNewRenderers, false);

            MeshFilter newFilter = newRendererObject.AddComponent<MeshFilter>();
            MeshRenderer newRenderer = newRendererObject.AddComponent<MeshRenderer>();

            newFilter.sharedMesh = sourceFilter.sharedMesh;
            newRenderer.sharedMaterials = sourceRenderer.sharedMaterials;
        }

        Debug.Log("Character B renderers replaced with Character A renderers.");
    }

    private void ReplaceAvatar(GameObject characterA, GameObject characterB)
    {
        Animator sourceAnimator = characterA.GetComponentInChildren<Animator>(true);
        Animator targetAnimator = characterB.GetComponentInChildren<Animator>(true);

        if (sourceAnimator == null)
        {
            Debug.LogWarning("Could not replace avatar: Character A has no Animator.");
            return;
        }

        if (targetAnimator == null)
        {
            Debug.LogWarning("Could not replace avatar: Character B has no Animator.");
            return;
        }

        if (sourceAnimator.avatar == null)
        {
            Debug.LogWarning("Could not replace avatar: Character A Animator has no Avatar assigned.");
            return;
        }

        targetAnimator.avatar = sourceAnimator.avatar;
        targetAnimator.Rebind();
        targetAnimator.Update(0f);

        Debug.Log($"Character B Animator avatar replaced with Character A avatar: {sourceAnimator.avatar.name}");
    }

    private void RemoveOldRenderers(GameObject characterB)
    {
        SkinnedMeshRenderer[] skinnedRenderers =
            characterB.GetComponentsInChildren<SkinnedMeshRenderer>(true);

        foreach (SkinnedMeshRenderer renderer in skinnedRenderers)
        {
            if (destroyOldRenderers)
                Destroy(renderer.gameObject);
            else
                renderer.enabled = false;
        }

        MeshRenderer[] meshRenderers =
            characterB.GetComponentsInChildren<MeshRenderer>(true);

        foreach (MeshRenderer renderer in meshRenderers)
        {
            if (destroyOldRenderers)
                Destroy(renderer.gameObject);
            else
                renderer.enabled = false;
        }
    }
}
