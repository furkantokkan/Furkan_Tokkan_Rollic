using UnityEngine;
using Core.AnimationSystem;
using Core.Runtime.ColorAtlas;
using Game.Runtime.Gameplay;

namespace Game.Runtime.Actor
{
    public class CharacterController : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private AnimationList idleAnimations;
        [SerializeField] private AnimationList runAnimations;
        [SerializeField] private AnimationList sitAnimations;

        public CharacterAnimState State { get; private set; } = CharacterAnimState.Idle;
        public GridType ColorType { get; private set; }
        public Vector2Int CurrentCell { get; set; }
        public bool IsMoving { get; set; }

        AtlasColorController atlas;

        void Awake()
        {
            Initialize();
        }
        private void Initialize()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator == null) animator = GetComponent<Animator>();
            if (animator != null)
            {
                idleAnimations?.Initialize(animator);
                runAnimations?.Initialize(animator);
                sitAnimations?.Initialize(animator);
            }

            atlas = GetComponent<AtlasColorController>();
            if (atlas == null) atlas = GetComponentInChildren<AtlasColorController>();
        }

        public void InitializeColor(GridType gridType)
        {
            ColorType = gridType;
            if (atlas == null) return;

            int colorIndex = GridToAtlasVerticalIndex(gridType);
            atlas.SetColor(new AtlasColor((BaseColor)colorIndex, ColorTone.Pastel));
        }

        public void PlayIdle()
        {
            State = CharacterAnimState.Idle;
            AnimationEntry e;
            if (!(idleAnimations != null && idleAnimations.TryPlayRandom(out e)) && animator != null)
                animator.Play("Idle");
        }

        public void PlayRun()
        {
            State = CharacterAnimState.Run;
            AnimationEntry e;
            if (!(runAnimations != null && runAnimations.TryPlayRandom(out e)) && animator != null)
                animator.Play("Run");
        }

        public void PlaySit()
        {
            State = CharacterAnimState.Sit;
            AnimationEntry e;
            if (!(sitAnimations != null && sitAnimations.TryPlayRandom(out e)) && animator != null)
                animator.Play("Sit");
        }

        int GridToAtlasVerticalIndex(GridType t)
        {
            switch (t)
            {
                case GridType.Red: return 1;
                case GridType.Pink: return 2;
                case GridType.Purple: return 3;
                case GridType.Blue: return 5;
                case GridType.Teal: return 6;
                case GridType.Green: return 9;
                case GridType.Yellow: return 11;
                default: return 0;
            }
        }
    }
}
