using PrimeTween;
using UnityEngine;

namespace ShaderRevamp.Scripts.Frontend.TopView
{
    /// <summary>
    /// End cap behaviour indicating open ends of wall segments in top view.
    /// </summary>
    public class TopViewWallSegmentEndCap : MonoBehaviour
    {
        [SerializeField] private Renderer rend;

        private void Start() 
            => Tween.MaterialAlpha(rend.material, endValue: 0, duration: 0.45f, cycles: int.MaxValue,
                cycleMode: CycleMode.Yoyo);
    }
}