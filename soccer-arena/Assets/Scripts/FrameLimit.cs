using UnityEngine;

// Caps the game at 60 frames per second so the computer doesn't heat up for nothing.
// No need to add it to an object, it runs by itself when the game starts.
public static class FrameLimit
{
    const int MaxFps = 60;

    [RuntimeInitializeOnLoadMethod]
    static void Apply()
    {
        if (SoccerAgent.IsTraining) return; // training should run as fast as it can

        QualitySettings.vSyncCount = 0; // with VSync on, Unity ignores the limit below
        Application.targetFrameRate = MaxFps;
    }
}
