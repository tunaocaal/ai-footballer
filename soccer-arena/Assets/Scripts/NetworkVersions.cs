using System;
using Unity.InferenceEngine;
using UnityEngine;

// The trained networks to choose from in the developer panel, and what each one is allowed to see.
// Kept in Assets/Resources/NetworkVersions.asset. Add a line there for every new version.
public class NetworkVersions : ScriptableObject
{
    [Serializable]
    public class Version
    {
        public string name;        // learning-1
        public ModelAsset network;
        public bool seesSpeed;     // see SoccerAgent
        public bool limitedView;   // see SoccerAgent
        public int moments = 1;    // how many moments it sees at once
    }

    public Version[] versions;
}
