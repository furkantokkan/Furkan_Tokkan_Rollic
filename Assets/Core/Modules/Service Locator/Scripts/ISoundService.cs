using UnityEngine;

namespace Core.ServiceLocator
{
    public interface ISoundService
    {
        void PlaySound(AudioClip clip);
    }
}