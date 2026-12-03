using UnityEngine;

namespace ShaderRevamp.Scripts.Frontend.SideView
{
    /// <summary>
    /// Base class for any object/feature added to a wall segment.
    /// </summary>
    public class UnityWallObject : MonoBehaviour
    {
        protected BrickWallFacadeManager wallFacadeManager;
        protected InterfaceManager interfaceManager;
        
        // This boolean is only used as a temporary state flag to let other methods know this is the wall object which was changed manually via Inspector.
        // This boolean resets once all wall objects of a type are regenerated after updating from here (Including this one).
        public bool isPropertiesChangedFlag { get; protected set; }
        
        internal NumberingObject Label;

        protected void Initialize()
        {
            wallFacadeManager = BrickWallFacadeManager.Instance;
            interfaceManager = InterfaceManager.Instance;
        }
    }
}