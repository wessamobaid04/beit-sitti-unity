using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeitSitti.Gameplay
{
    /// <summary>خلفية صوتية (مي/نسمة) بتنولد وقت التشغيل.</summary>
    public class AmbientBed : MonoBehaviour
    {
        public string kind = "water"; public float volume = 0.4f, range = 9f;
        void Start() { PlayAudio.Bed(transform, transform.position, kind, volume, range); }
    }
}
