using UnityEngine;
using UnityEngine.Audio;

[DisallowMultipleComponent]
public sealed class RunnerAudio : MonoBehaviour
{
    private const float AmbienceVolume = .24f;
    private const float FadeSeconds = 1.2f;
    private static bool restartRequested;

    private RunnerAudioSettings settings;
    private PlayerControl player;
    private LevelGenerator generator;
    private AudioSource oneShots;
    private AudioSource scrape;
    private AudioSource ambientA;
    private AudioSource ambientB;
    private AudioSource incoming;
    private AudioSource outgoing;
    private float outgoingStart;
    private float fade = 1f;
    private bool hasBiome;
    private RunnerBiome currentBiome;
    private float lastFootstep = -10f;
    private int nextFootstep;
    private bool playedImpact;

    private void Awake()
    {
        player = GetComponent<PlayerControl>();
        settings = Resources.Load<RunnerAudioSettings>("RunnerAudioSettings");
        if (settings == null)
            return;

        oneShots = Source(settings.sfxGroup, false);
        scrape = Source(settings.sfxGroup, true);
        ambientA = Source(settings.ambienceGroup, true);
        ambientB = Source(settings.ambienceGroup, true);
    }

    private void Start()
    {
        generator = FindFirstObjectByType<LevelGenerator>();
        if (!restartRequested)
            return;
        restartRequested = false;
        if (settings != null)
            Play(settings.restart, .45f);
    }

    internal void QueueRestart()
    {
        restartRequested = settings != null && settings.restart != null;
    }

    private AudioSource Source(AudioMixerGroup group, bool loop)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        source.outputAudioMixerGroup = group;
        return source;
    }

    // Animation events on the imported run clips are timed to foot contact.
    public void RunnerFootstep(AnimationEvent contact)
    {
        if (settings == null || !player.AllowsFootsteps || contact.animatorClipInfo.weight < .5f ||
            Time.time - lastFootstep < .10f)
            return;

        lastFootstep = Time.time;
        var clips = settings.footsteps;
        if (clips == null || clips.Length == 0)
            return;
        for (int i = 0; i < clips.Length; i++)
        {
            var clip = clips[nextFootstep];
            nextFootstep = (nextFootstep + 1) % clips.Length;
            if (clip == null)
                continue;
            Play(clip, .55f);
            return;
        }
    }

    internal void Takeoff() { if (settings != null) Play(settings.takeoff, .55f); }
    internal void Land() { if (settings != null) Play(settings.landing, .7f); }
    internal void MissionFailed() { if (settings != null) Play(settings.missionFailed, .42f); }

    internal void BeginSlide()
    {
        if (settings == null)
            return;
        Play(settings.slideStart, .55f);
        if (settings.slideScrapeLoop == null)
            return;
        scrape.clip = settings.slideScrapeLoop;
        scrape.volume = .34f;
        scrape.Play();
    }

    internal void EndSlide()
    {
        if (scrape != null)
            scrape.Stop();
    }

    internal void Impact()
    {
        if (playedImpact)
            return;
        playedImpact = true;
        EndSlide();
        if (settings != null)
            Play(settings.impact, .82f);
    }

    private void Play(AudioClip clip, float volume)
    {
        if (clip != null && oneShots != null && isActiveAndEnabled)
            oneShots.PlayOneShot(clip, volume);
    }

    private void LateUpdate()
    {
        if (settings == null || generator == null || AudioListener.pause)
            return;

        if (generator.TryGetRunnerBiome(out var biome) && (!hasBiome || currentBiome != biome))
        {
            hasBiome = true;
            currentBiome = biome;
            BeginAmbience(settings.Ambience(biome));
        }

        if (fade >= 1f)
            return;
        fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / FadeSeconds);
        incoming.volume = Mathf.Lerp(incomingStart, AmbienceVolume, fade);
        outgoing.volume = outgoingStart * (1f - fade);
        if (fade >= 1f)
            outgoing.Stop();
    }

    private void BeginAmbience(AudioClip clip)
    {
        // Reuse the matching loop if the player crosses back during a fade.
        if (ambientA.isPlaying && ambientA.clip == clip)
            incoming = ambientA;
        else if (ambientB.isPlaying && ambientB.clip == clip)
            incoming = ambientB;
        else
        {
            incoming = ambientA.volume * (ambientA.isPlaying ? 1f : 0f) <=
                ambientB.volume * (ambientB.isPlaying ? 1f : 0f) ? ambientA : ambientB;
            incoming.Stop();
            incoming.clip = clip;
            incoming.volume = 0f;
            if (clip != null)
                incoming.Play();
        }
        outgoing = incoming == ambientA ? ambientB : ambientA;
        outgoingStart = outgoing.isPlaying ? outgoing.volume : 0f;
        incomingStart = incoming.isPlaying ? incoming.volume : 0f;
        fade = 0f;
    }

    private float incomingStart;

    private void OnDisable()
    {
        if (oneShots != null)
            oneShots.Stop();
        EndSlide();
        if (ambientA != null)
        {
            ambientA.Stop();
            ambientB.Stop();
        }
        hasBiome = false;
        fade = 1f;
    }
}
