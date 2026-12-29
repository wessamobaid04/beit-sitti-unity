using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeitSitti.Gameplay
{
    /// <summary>بيرجّع ألوان العالم كاملة (الشيدر العام للذكرى).</summary>
    public class GhoutaColour : MonoBehaviour
    {
        void Awake() { Shader.SetGlobalFloat("_MemGrey", 0f); }
    }
}
