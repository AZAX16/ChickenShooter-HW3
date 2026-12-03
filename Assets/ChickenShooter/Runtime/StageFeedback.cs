using UnityEngine;

namespace ChickenShooter
{
    public sealed class StageFeedback : MonoBehaviour
    {
        [SerializeField] private AudioSource music;
        [SerializeField] private AudioClip bossMusic;
        [SerializeField] private AudioSource effects;
        [SerializeField] private AudioClip shot, pickup, cluck, impact, bomb;
        [SerializeField] private AudioClip roosterCall;
        [SerializeField] private ParticleSystem[] feathers;
        [SerializeField] private ParticleSystem[] eggs;
        [SerializeField] private ParticleSystem shockwave;
        [SerializeField] private Transform cameraTransform;
        int featherIndex, eggIndex;
        float shake, nextCluck;
        Vector3 cameraHome;
        public static float MusicVolume { get => PlayerPrefs.GetFloat("ChickenShooter.music.v1", .45f); set { PlayerPrefs.SetFloat("ChickenShooter.music.v1", Mathf.Clamp01(value)); PlayerPrefs.Save(); } }
        public static float EffectsVolume { get => PlayerPrefs.GetFloat("ChickenShooter.effects.v1", .72f); set { PlayerPrefs.SetFloat("ChickenShooter.effects.v1", Mathf.Clamp01(value)); PlayerPrefs.Save(); } }

        void Awake() => cameraHome = cameraTransform.localPosition;
        void LateUpdate()
        {
            shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * .65f);
            var offset = Time.timeScale > 0 ? Random.insideUnitCircle * shake : Vector2.zero;
            cameraTransform.localPosition = cameraHome + (Vector3)offset;
        }

        public void PlayMusic(AudioClip clip)
        {
            if (!clip || (music.clip == clip && music.isPlaying)) return;
            music.clip = clip;
            music.volume = MusicVolume;
            music.Play();
        }
        public void PlayBossMusic() => PlayMusic(bossMusic);
        void Play(AudioClip clip, float scale) { if (clip) effects.PlayOneShot(clip, EffectsVolume * scale); }
        public void PlayShot() => Play(shot, .26f);
        public void PlayPickup() => Play(pickup, .65f);
        public void PlayRoosterCall() => Play(roosterCall ? roosterCall : cluck, .75f);
        public void PlayCluck()
        {
            if (Time.time < nextCluck) return;
            nextCluck = Time.time + .32f; Play(cluck, .4f);
        }
        public void EggBreak(Vector2 at) => Burst(eggs[eggIndex++ % eggs.Length], at);
        public void Explode(Vector2 at, bool big)
        {
            Burst(feathers[featherIndex++ % feathers.Length], at);
            if (big) { shake = .29f; Play(bomb, .85f); }
            else Play(cluck, .19f);
        }
        public void Bomb(Vector2 at) { shake = .32f; Burst(shockwave, at); Play(bomb, 1); }
        public void ShipHit(Vector2 at) { shake = .16f; EggBreak(at); Play(impact, .65f); }

        static void Burst(ParticleSystem particles, Vector2 position)
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particles.transform.position = position;
            particles.Play(true);
        }
    }
}
