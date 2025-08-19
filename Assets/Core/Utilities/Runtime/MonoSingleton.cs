using UnityEngine;

namespace Core.Runtime.Utilities
{
   /// <summary>
    /// Mono singleton Class. Extend this class to make singleton component.
    /// Example: 
    /// <code>
    /// public class Foo : MonoSingleton<Foo>
    /// </code>. To get the instance of Foo class, use <code>Foo.instance</code>
    /// Override <code>Init()</code> method instead of using <code>Awake()</code>
    /// from this class.
    /// </summary>
    public abstract class MonoSingleton<T> : MonoBehaviour where T : MonoSingleton<T>
    {
        private static T m_Instance = null;

        public static T instance
        {
            get
            {
                // Instance required for the first time, we look for it
                if (m_Instance == null)
                {
                    m_Instance = FindObjectOfType(typeof(T)) as T;
                    if (!_isInitialized && m_Instance)
                    {
                        _isInitialized = true;
                        m_Instance.Init();
                    }
                }

                return m_Instance;
            }
        }

        public static bool isTemporaryInstance { private set; get; }

        private static bool _isInitialized;

        // If no other monobehaviour request the instance in an awake function
        // executing before this one, no need to search the object.
        protected virtual void Awake()
        {
            if (m_Instance == null)
            {
                m_Instance = this as T;
            }
            else if (m_Instance != this)
            {
                Debug.LogError("Another instance of " + GetType() + " is already exist! Destroying self...", gameObject);
                Debug.LogError("Another instance", m_Instance.gameObject);
                Destroy(gameObject);
                enabled = false;
                return;
            }

            if (!_isInitialized)
            {
                _isInitialized = true;
                m_Instance.Init();
            }
        }

        /// <summary>
        /// A singleton that gets destroy on a scene transition, for example, needs to set initialized to false.
        /// </summary>
        protected virtual void OnDestroy()
        {
            _isInitialized = false;
            m_Instance = null;
        }

        /// <summary>
        /// This function is called when the instance is used the first time
        /// Put all the initializations you need here, as you would do in Awake
        /// </summary>
        public virtual void Init() { }

        /// Make sure the instance isn't referenced anymore when the user quit, just in case.
        private void OnApplicationQuit()
        {
            m_Instance = null;
        }
    }
}
