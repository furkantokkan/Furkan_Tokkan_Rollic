using UnityEngine;

namespace Core.Runtime.ServiceLocator
{
    public class SoundService2D : MonoBehaviour, ISoundService
    {
        [SerializeField] private AudioSource audioSource;

        public void PlaySound(AudioClip clip)
        {
            audioSource.clip = clip;
            audioSource.Play();
        }
    }
}