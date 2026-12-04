#if KAWNEER_READY
using UnityEditor;
using UnityEngine;

namespace Kawneer.DFM.EditorTools
{
    public static class KawneerSystemInfo
    {
        [MenuItem("Kawneer/Print System Info", priority = 3)]
        static void Print()
        {
            Debug.Log("[Kawneer] SYSTEM INFO\n" +
                      "GPU: " + SystemInfo.graphicsDeviceName + "  |  VRAM: " + SystemInfo.graphicsMemorySize + " MB  |  API: " + SystemInfo.graphicsDeviceType + "\n" +
                      "CPU: " + SystemInfo.processorType + "  |  cores: " + SystemInfo.processorCount + "\n" +
                      "RAM: " + SystemInfo.systemMemorySize + " MB  |  OS: " + SystemInfo.operatingSystem);
        }
    }
}
#endif
