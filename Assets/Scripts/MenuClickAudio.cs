using UnityEngine;
using UnityEngine.Audio;

[DisallowMultipleComponent]
public sealed class MenuClickAudio : MonoBehaviour
{
    [SerializeField] private AudioClip click;
    [SerializeField] private AudioMixerGroup output;

    private static AudioSource player;

    public void PlayClick()
    {
        if (click == null)
            return;

        if (player == null)
        {
            var audioObject = new GameObject("Menu Click Audio");
            DontDestroyOnLoad(audioObject);
            player = audioObject.AddComponent<AudioSource>();
            player.playOnAwake = false;
            player.spatialBlend = 0f;
            player.ignoreListenerPause = true;
            player.priority = 32;
        }

        player.outputAudioMixerGroup = output;
        player.PlayOneShot(click, .72f);
    }
}
