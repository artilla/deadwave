using UnityEngine;
using System.Collections.Generic;

namespace ARFPS
{
    /// <summary>
    /// Allows for the Ultimate Character Controller components to be added/removed at runtime.
    /// </summary>
    public static class CharacterBuilder
    {
        /// <summary>
        /// Adds the essnetial components to the specified character and sets the MovementType.
        /// </summary>
        /// <param name="character">The GameObject of the character.</param>
        public static void BuildCharacter(GameObject character)
        {
            AddEssentials(character);
        }

        /// <summary>
        /// Adds the Ultimate Character Controller essential components to the specified character.
        /// </summary>
        /// <param name="character">The character to add the components to.</param>
        public static void AddEssentials(GameObject character)
        {
            character.tag = "Player";

            var rigidbody = character.GetComponent<Rigidbody>();
            if (rigidbody == null) {
                rigidbody = character.AddComponent<Rigidbody>();
            }
            rigidbody.useGravity = false;
            rigidbody.isKinematic = true;
            rigidbody.constraints = RigidbodyConstraints.FreezeAll;

            //var colliderIdentifier = character.GetComponent<CharacterColliderBaseIdentifier>();
            //if (colliderIdentifier == null) {
            //    var colliders = new GameObject("Colliders");
            //    colliders.layer = LayerManager.Character;
            //    colliders.transform.SetParentOrigin(character.transform);
            //    var collider = new GameObject("CapsuleCollider");
            //    collider.layer = LayerManager.Character;
            //    collider.transform.SetParentOrigin(colliders.transform);
            //    var capsuleCollider = collider.AddComponent<CapsuleCollider>();
            //    capsuleCollider.center = new Vector3(0, 1, 0);
            //    capsuleCollider.height = 2;
            //    capsuleCollider.radius = 0.4f;

            //    var animator = character.GetComponent<Animator>();
            //    if (animator != null && animator.isHuman) {
            //        var positioner = collider.AddComponent<CapsuleColliderPositioner>();
            //        positioner.FirstEndCapTarget = character.transform;

            //        // The CapsuleColliderPositioner should follow the character's movements.
            //        var head = animator.GetBoneTransform(HumanBodyBones.Head);
            //        if (head != null) {
            //            positioner.SecondEndCapTarget = head;
            //        }
            //    }
            //}
        }


        /// <summary>
        /// Removes the Ultimate Character Controller essential components from the specified character.
        /// </summary>
        /// <param name="character">The character to remove the components from.</param>
        public static void RemoveEssentials(GameObject character)
        {
            var rigidbody = character.GetComponent<Rigidbody>();
            if (rigidbody != null) {
                GameObject.DestroyImmediate(rigidbody, true);
            }
        }

        /// <summary>
        /// Adds the non-essential Ultimate Character Controller components to the character.
        /// </summary>
        /// <param name="character">The character to add the components to.</param>
        /// <param name="addAnimator">Should the animator components be added?</param>
        /// <param name="animatorController">A reference to the animator controller.</param>
        public static void BuildCharacterComponents(GameObject character, bool addAnimator, RuntimeAnimatorController animatorController)
        {
            if (addAnimator) {
                AddAnimator(character, animatorController);
            }
        }

        /// <summary>
        /// Adds the animator with the specified controller to the character.
        /// </summary>
        /// <param name="character">The character to add the animator to.</param>
        /// <param name="animatorController">A reference to the animator controller.</param>
        public static void AddAnimator(GameObject character, RuntimeAnimatorController animatorController)
        {
            Animator animator;
            if ((animator = character.GetComponent<Animator>()) == null) {
                animator = character.AddComponent<Animator>();
            }
            animator.runtimeAnimatorController = animatorController;
            animator.updateMode = AnimatorUpdateMode.AnimatePhysics;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        /// <summary>
        /// Removes the animator from the character.
        /// </summary>
        /// <param name="character">The character to remove the animator from.</param>
        public static void RemoveAnimator(GameObject character)
        {
            var animator = character.GetComponent<Animator>();
            if (animator != null) {
                GameObject.DestroyImmediate(animator, true);
            }
        }
    }
}
