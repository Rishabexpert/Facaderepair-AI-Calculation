using UnityEngine;

namespace ShaderRevamp.Scripts.Frontend.Utilities
{
    /// <summary>
    /// Small utility behaviour to define a custom transform as parent for collider interaction.
    /// Currently Unused as of latest version of program, as physics raycast
    /// or colliders for interactions are no longer used for performance reasons,
    /// but this component is preserved in source in case ever needed.
    /// </summary>
    public class HoverToParent : MonoBehaviour
    {
        public Transform hoverRootTransform;
    }
}