#if KAWNEER_READY
using UnityEngine;

namespace Kawneer.DFM
{
    /// <summary>Scene-wide references to shared materials/textures, filled in by the editor scene builder.</summary>
    public class KawneerAssets : MonoBehaviour
    {
        public Material glowAlpha;      // Kawneer/Glow, alpha blended
        public Material glowAdditive;   // Kawneer/Glow, additive, radial texture
        public Material plugMaterial;   // matches the door aluminum (used to "fill" holes before they are drilled)
        public Material screenFX;       // Kawneer/ScreenFX
        public Sprite roundedSprite;    // 9-sliced rounded rectangle for UI

        static KawneerAssets instance;
        public static KawneerAssets Instance
        {
            get
            {
                if (instance == null) instance = FindFirstObjectByType<KawneerAssets>();
                return instance;
            }
        }

        void Awake() { instance = this; }
    }
}

#endif
