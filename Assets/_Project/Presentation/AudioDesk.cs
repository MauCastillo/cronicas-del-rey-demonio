using Ceniza.Domain;
using UnityEngine;
using UnityEngine.Audio;

namespace Ceniza.Presentation
{
    public sealed class AudioDesk
    {
        private readonly AudioSource music, effects;
        private readonly AudioMixer mixer;

        public AudioDesk(GameObject host)
        {
            music = host.AddComponent<AudioSource>();
            music.loop = true;
            effects = host.AddComponent<AudioSource>();
            mixer = Resources.Load<AudioMixer>("Audio/Ceniza");
            if (mixer == null) return;
            music.outputAudioMixerGroup = System.Array.Find(mixer.FindMatchingGroups("Music"), group => group.name=="Music");
            effects.outputAudioMixerGroup = System.Array.Find(mixer.FindMatchingGroups("Effects"), group => group.name=="Effects");
        }

        public void Mix(Record record)
        {
            if (mixer == null || !mixer.SetFloat("Music", Decibels(record.music))) music.volume = record.music;
            if (mixer == null || !mixer.SetFloat("Effects", Decibels(record.effects))) effects.volume = record.effects;
        }

        private static float Decibels(float linear) => 20 * Mathf.Log10(Mathf.Max(.0001f,linear));

        public void Track(int track)
        {
            var clip = Resources.Load<AudioClip>("Audio/reino" + track);
            if (music.clip == clip) return;
            music.clip = clip;
            music.Play();
        }

        public void Play(string key, float pitch = 1)
        {
            var clip = Resources.Load<AudioClip>("Audio/" + key);
            if (clip == null) return;
            effects.pitch = pitch;
            effects.PlayOneShot(clip);
        }
    }
}
