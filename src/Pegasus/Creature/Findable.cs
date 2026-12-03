using UnityEngine;

namespace PegasusMod
{
    /// <summary>LethalLib marks its prefabs HideAndDontSave, and copies inherit that, so the game's searches miss them. This takes the mark off each copy.</summary>
    internal class Findable : MonoBehaviour { void Awake() { gameObject.hideFlags = HideFlags.None; } }
}
