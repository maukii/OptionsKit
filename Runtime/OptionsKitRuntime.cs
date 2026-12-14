using UnityEngine;

// Audio mixers ignore exposed parameters set before the first Start, so the volumes are set again here
[AddComponentMenu("")]
public class OptionsKitRuntime : MonoBehaviour
{
    static OptionsKitRuntime instance;

    internal static void Ensure()
    {
        if (instance != null || !Application.isPlaying) return;
        var go = new GameObject("Options Kit");
        go.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(go);
        instance = go.AddComponent<OptionsKitRuntime>();
    }

    void Start()
    {
        OptionsKitBuiltins.MixerReady = true;
        OptionsKit.ApplyAudio();
    }
}
