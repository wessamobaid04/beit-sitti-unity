using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeitSitti.Gameplay
{
    // ───────────────────────── تفاعل (E) ─────────────────────────
    public abstract class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();
        public float radius = 1.1f;
        protected virtual void OnEnable() { All.Add(this); }
        protected virtual void OnDisable() { All.Remove(this); }
        public abstract string Prompt { get; }
        public virtual bool CanInteract => true;
        public abstract void Interact();
    }
}
