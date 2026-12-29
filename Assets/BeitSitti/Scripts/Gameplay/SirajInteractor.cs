using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeitSitti.Gameplay
{
    /// <summary>على سراج: بيلاقي أقرب شي بيتفاعل معه وبيظهّر التلميح.</summary>
    public class SirajInteractor : MonoBehaviour
    {
        Interactable current;
        void Update()
        {
            Interactable best = null; float bd = float.MaxValue;
            foreach (var it in Interactable.All)
            {
                float d = Vector3.Distance(transform.position, it.transform.position);
                if (d < it.radius && d < bd) { bd = d; best = it; }
            }
            if (best != current && best != null) PlayAudio.I?.Play("prompt", 0.25f, 0);
            current = best;
            PlayHUD.I?.Prompt(current ? current.Prompt : null);
            if (current && current.CanInteract && PlayInput.InteractDown && !(SirajPlayer.I && SirajPlayer.I.frozen)) current.Interact();
        }
    }
}
