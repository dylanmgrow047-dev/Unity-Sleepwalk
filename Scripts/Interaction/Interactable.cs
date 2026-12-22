using System.Collections.Generic;
using UnityEngine;

namespace Sleepwalk.Interaction
{
    /// <summary>What the on-screen prompt says for something you are looking at.</summary>
    public struct Prompt
    {
        public string label;
        public string sublabel;
        public string keyHint;

        public Prompt(string label, string sublabel = null, string keyHint = "E")
        {
            this.label = label;
            this.sublabel = sublabel;
            this.keyHint = keyHint;
        }
    }

    /// <summary>
    /// Anything the player can use with E. Make a new kind of interactable by inheriting this class.
    /// Every active Interactable registers itself; the InteractionSensor picks the best one to aim at.
    /// The thing you aim at is its position (the transform), just like the original game's target points.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        static readonly List<Interactable> all = new List<Interactable>();
        public static IList<Interactable> All { get { return all; } }

        [Tooltip("How close (meters) the player must be for the prompt to show.")]
        public float maxDistance = 2.5f;

        /// <summary>Return false to hide this interactable right now (for example, an item already taken).</summary>
        public virtual bool IsAvailable { get { return true; } }

        public virtual Vector3 AimPoint { get { return transform.position; } }

        public abstract Prompt GetPrompt();
        public abstract void Interact();

        protected virtual void OnEnable() { all.Add(this); }
        protected virtual void OnDisable() { all.Remove(this); }
    }
}
