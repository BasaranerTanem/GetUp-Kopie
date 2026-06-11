using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MouthAnimationScript : MonoBehaviour
{
    public SkinnedMeshRenderer headMesh;
    public string mouthBlendShapeName = "MESHBlends.jawOpen";

    [Range(0.0001f, 0.2f)] public float sensitivity = 0.02f; // smaller => opens more
    [Range(0f, 30f)] public float smooth = 12f;
    [Range(0f, 100f)] public float maxMouthOpen = 90f;

    [Range(32, 2048)] public int sampleWindow = 256;

    AudioSource _audio;
    int _mouthIndex = -1;
    float _current;

    void Awake()
    {
        _audio = GetComponent<AudioSource>();
    }

    void Start()
    {
        if (!headMesh)
        {
            Debug.LogError("Assign headMesh (SkinnedMeshRenderer).");
            enabled = false;
            return;
        }

        _mouthIndex = headMesh.sharedMesh.GetBlendShapeIndex(mouthBlendShapeName);
        if (_mouthIndex < 0)
        {
            Debug.LogError($"BlendShape '{mouthBlendShapeName}' not found on {headMesh.name}.");
            enabled = false;
        }
    }

    void Update()
    {
        // If Timeline isn’t currently outputting audio, close the mouth smoothly
        if (!_audio || !_audio.isPlaying)
        {
            _current = Mathf.Lerp(_current, 0f, Time.deltaTime * smooth);
            headMesh.SetBlendShapeWeight(_mouthIndex, _current);
            return;
        }

        float rms = GetRmsVolume(_audio, sampleWindow);
        float target = Mathf.Clamp01(rms / sensitivity) * maxMouthOpen;

        _current = Mathf.Lerp(_current, target, Time.deltaTime * smooth);
        headMesh.SetBlendShapeWeight(_mouthIndex, _current);
    }

    static float GetRmsVolume(AudioSource audio, int window)
    {
        float[] samples = new float[window];
        audio.GetOutputData(samples, 0);

        double sum = 0;
        for (int i = 0; i < samples.Length; i++)
            sum += samples[i] * samples[i];

        return Mathf.Sqrt((float)(sum / window));
    }
}
