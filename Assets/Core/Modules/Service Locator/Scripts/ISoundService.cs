using UnityEngine;

namespace Core.Runtime.ServiceLocator
{
    public interface ISoundService
    {
        void PlaySound(AudioClip clip);
    }
}