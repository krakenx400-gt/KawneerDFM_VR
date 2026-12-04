#if KAWNEER_READY
using UnityEngine;

namespace Kawneer.DFM
{
    /// <summary>All non-positional game sounds (UI, quiz feedback). Machine sounds live on the CNC itself.</summary>
    public class SoundBank : MonoBehaviour
    {
        public AudioClip click, correct, success, wrong, whoosh, intro;
        public AudioSource source;

        public static SoundBank Instance { get; private set; }

        void Awake()
        {
            Instance = this;
            if (source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
            }
        }

        public void Play(AudioClip clip, float volume = 1f)
        {
            if (clip != null && source != null) source.PlayOneShot(clip, volume);
        }

        public static void Click() { if (Instance != null) Instance.Play(Instance.click, 0.7f); }
        public static void Correct() { if (Instance != null) Instance.Play(Instance.correct, 0.8f); }
        public static void Success() { if (Instance != null) Instance.Play(Instance.success, 1f); }
        public static void Wrong() { if (Instance != null) Instance.Play(Instance.wrong, 1f); }
        public static void Intro() { if (Instance != null) Instance.Play(Instance.intro, 0.8f); }
    }
}

#endif
