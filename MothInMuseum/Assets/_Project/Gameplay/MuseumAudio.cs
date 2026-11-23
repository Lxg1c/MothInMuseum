using UnityEngine;

namespace MothInMuseum.Gameplay
{
    internal sealed class MuseumAudio
    {
        private readonly AudioSource _music;
        private readonly AudioSource _effects;
        private readonly AudioClip _lamp;
        private readonly AudioClip _shutter;
        private readonly AudioClip _passage;

        public MuseumAudio(GameObject owner, float music, float effects)
        {
            _music = AddSource(owner);
            _music.clip = Resources.Load<AudioClip>("Audio/NightMusic");
            _music.loop = true;
            _effects = AddSource(owner);
            _lamp = Resources.Load<AudioClip>("Audio/LampClick");
            _shutter = Resources.Load<AudioClip>("Audio/ShutterClick");
            _passage = Resources.Load<AudioClip>("Audio/Passage");
            SetMusic(music);
            SetEffects(effects);
        }

        public void Start()
        {
            if (_music.clip != null) _music.Play();
        }

        public void SetMusic(float value) => _music.volume = value;
        public void SetEffects(float value) => _effects.volume = value;
        public void Lamp() => Play(_lamp);
        public void Shutter() => Play(_shutter);
        public void Passage() => Play(_passage);

        private void Play(AudioClip clip)
        {
            if (clip != null) _effects.PlayOneShot(clip);
        }

        private static AudioSource AddSource(GameObject owner)
        {
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            return source;
        }
    }
}
