using UnityEngine;
using Core.AnimationSystem;
using Core.Runtime.ColorAtlas;
using Game.Runtime.Gameplay;
using Game.Runtime.Extensions; // ToBaseColor()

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

        void Awake() { Initialize(); }

        void Initialize()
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
            atlas.SetColor(new AtlasColor(gridType.ToBaseColor(), ColorTone.Pastel));
            atlas.SetOutline(false);
        }

        public void SetOutline(bool enabled)
        {
            if (atlas == null) return;
            atlas.SetOutline(enabled);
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
    }
}
