using UnityEngine;
using UnityEngine.Audio;

internal enum RunnerBiome { Jungle, Outpost, Convoy, Cave }

public sealed class RunnerAudioSettings : ScriptableObject
{
    [SerializeField] internal AudioMixerGroup sfxGroup;
    [SerializeField] internal AudioMixerGroup ambienceGroup;

    [Header("Movement")]
    [SerializeField] internal AudioClip[] footsteps;
    [SerializeField] internal AudioClip takeoff;
    [SerializeField] internal AudioClip landing;
    [SerializeField] internal AudioClip slideStart;
    [SerializeField] internal AudioClip slideScrapeLoop;
    [SerializeField] internal AudioClip impact;

    [Header("Optional UI")]
    [SerializeField] internal AudioClip missionFailed;
    [SerializeField] internal AudioClip restart;

    [Header("Loopable biome beds")]
    [SerializeField] internal AudioClip jungle;
    [SerializeField] internal AudioClip outpost;
    [SerializeField] internal AudioClip convoy;
    [SerializeField] internal AudioClip cave;

    internal AudioClip Ambience(RunnerBiome biome)
    {
        switch (biome)
        {
            case RunnerBiome.Jungle: return jungle;
            case RunnerBiome.Outpost: return outpost;
            case RunnerBiome.Convoy: return convoy;
            default: return cave;
        }
    }
}
