using System.Linq;
using Unity.Mathematics;
using UnityEngine;
using WindowsImport.User32;
using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts.Frontend.SideView
{
    /// <summary>
    /// Behaviour to handle the actual cutout visuals in scene.
    /// </summary>
    public class UnityRectCutout : UnityWallObject
    {
        #region Fields & References
        
        [SerializeField] private Transform cutoutPivot;
        [SerializeField] private Transform cutoutVisual;
        [SerializeField] private MeshFilter cutoutVisualMeshFilter;
        [SerializeField] private GameObject highlight;
        [SerializeField] private Transform lintelVisual;
        [SerializeField] private Renderer lintelVisualRenderer;
        [SerializeField] private Material lintelTTypeMaterial;
        [SerializeField] private Material lintelLTypeMaterial;

        internal UnityWallFacade Wall;
        
        internal RectCutout Data
        {
            get
            {
                var returnedVal = new RectCutout { userReqBottomRightPosMm = -1000000 };         // Safe default so faulty element is never visible.

                if (Wall.WallData.rectCutouts.Count == Wall.UnityRectCutouts.Count
                    && Wall.UnityRectCutouts.Contains(this))
                    returnedVal = Wall.WallData.rectCutouts[Wall.UnityRectCutouts.IndexOf(this)];
                
                return returnedVal;
            }
        }

        internal void SetData(RectCutout newData) =>
            Wall.WallData.rectCutouts[Wall.UnityRectCutouts.IndexOf(this)] = newData;

        private Transform _labelTransform;
        
        private float2 InitializedUserReqBottomRightPosMm { get; set; }
        private float2 InitializedUserReqClampedSizeMm { get; set; }

        private bool _isXPositionChangedFlag;
        private bool _isYPositionChangedFlag;
        private bool _isXSizeChangedFlag;
        private bool _isYSizeChangedFlag;
        
        private bool _highlightingAllowed;
        
        private int _elementNumber;

        #endregion Fields & References

        private void Awake() => highlight.SetActive(false);

        /// <summary>
        /// Initializes the cutout and all its components.
        /// </summary>
        internal void Initialize(RectCutout data, UnityWallFacade parentWall)
        {
            base.Initialize();
            
            _highlightingAllowed = true;
            
            Wall = parentWall;
            
            InitializedUserReqBottomRightPosMm = data.userReqBottomRightPosMm;
            InitializedUserReqClampedSizeMm = data.userReqSizeMm;

            UpdateVisualPositionAndScaling(true, data);
            UpdateIndexLabel();
            UpdateLintelAndHighlightVisual();
            
            _labelTransform.SetAsLastSibling();
        }
        
        internal void UpdateVisualWallOrdering()
        {
            InitializedUserReqBottomRightPosMm = Data.userReqBottomRightPosMm;
            InitializedUserReqClampedSizeMm = Data.userReqSizeMm;

            UpdateVisualPositionAndScaling();
            UpdateIndexLabel();
            UpdateLintelAndHighlightVisual();
        }

        private void UpdateVisualPositionAndScaling(bool useFirstInputData = false, RectCutout newData = default)
        {
            var selectedData = useFirstInputData ? newData : Data;
            
            Wall.UnityRectCutouts = Wall.UnityRectCutouts.OrderBy(c => c.Data.userReqBottomRightPosMm.x).ToList();
            cutoutPivot.localScale = new Vector3
            (
                selectedData.finalClampedSizeMm.x / 1000f,
                1,
                selectedData.finalClampedSizeMm.y / 1000f
            );
            transform.name = InterfaceManager.Instance.LocalizationData.rectCutout;
            transform.SetParent(Wall.transform, true);

            transform.position = new Vector3
            (
                Wall.transform.position.x + selectedData.finalBottomRightPosMm.x / 1000f - selectedData.finalClampedSizeMm.x / 1000f,
                0, selectedData.finalBottomRightPosMm.y / 1000f);

            highlight.transform.localPosition = Vector3.zero;
            highlight.transform.position = new Vector3(highlight.transform.position.x, highlight.transform.position.y,
                highlight.transform.position.z + MainProgram.MainParameters.mortarThicknessMm / 1000f);
        }

        /// <summary>
        /// Update visual index label, incremented from actual index value.
        /// </summary>
        private void UpdateIndexLabel()
        {
            var index = Wall.UnityRectCutouts.IndexOf(this);

            if (!Label)
            {
                _labelTransform = Instantiate(interfaceManager.unityCutoutLabelPrefab).transform;
                Label = _labelTransform.GetComponent<NumberingObject>();
                _labelTransform.SetParent(transform,true);
                _labelTransform.localScale = Vector3.one;
            }
            
            _labelTransform.position = transform.position + new Vector3(cutoutPivot.lossyScale.x - 0.06f, 1, 0.06f);
            
            Label.UpdateWithIncrementedIndex(index);
            
            _elementNumber = index + 1;
        }

        /// <summary>
        /// Has any property changed from last values?
        /// </summary>
        /// <returns>A boolean indicating the truth.</returns>
        private bool IsAnythingChanged => _isXPositionChangedFlag
                                          || _isYPositionChangedFlag
                                          || _isXSizeChangedFlag
                                          || _isYSizeChangedFlag;

        /// <summary>
        /// Set this cutout as highlighted visually.
        /// </summary>
        /// <param name="activate"></param>
        internal void SetHighlighted(bool activate)
        {
            if (!_highlightingAllowed)
                return;
        
            highlight.SetActive(activate);
        }

        /// <summary>
        /// Show a lintel line visual over the cutout, by activating the gameObject.
        /// </summary>
        internal void UpdateLintelAndHighlightVisual()
        {
            var show = MainProgram.MainParameters.defaultRectCutoutLintelType != LintelType.None
                       && Data.TopEdgeYMm <= MainProgram.MainParameters.wallHeightMm - MainProgram.MainParameters.brickHeightMm - MainProgram.MainParameters.mortarThicknessMm;
            
            lintelVisual.gameObject.SetActive(show);
            
            if (!show) return;
            
            var visualMeshSize = cutoutVisualMeshFilter.mesh.bounds.size;
        
            var pivotXZPosition = cutoutPivot.position;
            var visualXScale = cutoutVisual.lossyScale.x * visualMeshSize.x;
            var visualYScale = cutoutVisual.lossyScale.y * visualMeshSize.y;

            lintelVisual.SetParent(null, true);
        
            lintelVisual.position = new Vector3(pivotXZPosition.x + visualXScale / 2f, 2.96f,
                pivotXZPosition.z + MainProgram.MainParameters.mortarThicknessMm + visualYScale + MainProgram.MainParameters.mortarThicknessMm / 1000f / 2f);
            
            lintelVisual.localScale = new Vector3(visualXScale, MainProgram.MainParameters.mortarThicknessMm / 1000f + 0.002f, 1);
            
            lintelVisual.SetParent(transform, true);
            
            lintelVisual.localPosition = new Vector3(cutoutPivot.transform.localScale.x/2f, MainProgram.MainParameters.mortarThicknessMm / 1000f + 0.002f, cutoutPivot.transform.localScale.z + MainProgram.MainParameters.mortarThicknessMm / 1000f + 0.004f);
            
            lintelVisualRenderer.sharedMaterial = MainProgram.MainParameters.defaultRectCutoutLintelType != LintelType.TType ? lintelTTypeMaterial : lintelLTypeMaterial;
        }
        
        internal void UpdateComponent()
        {
            _isXPositionChangedFlag = !MainProgram.IsFloatApproximatelyEqualTo(Data.userReqBottomRightPosMm.x, InitializedUserReqBottomRightPosMm.x);
            _isYPositionChangedFlag = !MainProgram.IsFloatApproximatelyEqualTo(Data.userReqBottomRightPosMm.y, InitializedUserReqBottomRightPosMm.y);
            _isXSizeChangedFlag = !MainProgram.IsFloatApproximatelyEqualTo(Data.userReqSizeMm.x, InitializedUserReqClampedSizeMm.x);
            _isYSizeChangedFlag = !MainProgram.IsFloatApproximatelyEqualTo(Data.userReqSizeMm.y, InitializedUserReqClampedSizeMm.y);

            var testNewClampedBottomRightPosMm =
                MortarPatternCalculator.GetRectCutoutNearestStartOrHalfBrickPosition(Data.userReqBottomRightPosMm,
                    Wall.allRowBrickDataSets);
            
            var testNewClampedYSizeMm = InterfaceManager.ClampRectCutoutHeightToBrickRows(Data.userReqSizeMm.y);
            
            // If nothing's changed or if the new clamped value is invalid, abort.
            if (!IsAnythingChanged || !testNewClampedBottomRightPosMm.HasValue)
            {
                Debug.Log("Nothing changed on rect cutout, aborting update.");
                return;
            }
        
            if (Wall == null)
            {
                Debug.LogError("Given wall segment for rect cutout is null, aborting update.");
                return;
            }

            if (wallFacadeManager == null) return;

            var wallPosMm = new float2(Wall.transform.position.x * 1000f, 0);
            
            var validityStateBottomLeft = InterfaceManager.IsWallObjectPlacementInAnyIgnoreZone(Wall,
                wallPosMm + new float2(testNewClampedBottomRightPosMm.Value.x - Data.userReqSizeMm.x,
                    testNewClampedBottomRightPosMm.Value.y), default, Data,
                InteractionMode.PlaceRectangularCutout);
            
            var validityStateBottomRight = InterfaceManager.IsWallObjectPlacementInAnyIgnoreZone(Wall,
                wallPosMm + testNewClampedBottomRightPosMm.Value, default, Data,
                InteractionMode.PlaceRectangularCutout);
            
            var validityStateTopLeft= InterfaceManager.IsWallObjectPlacementInAnyIgnoreZone(Wall,
                wallPosMm + new float2(testNewClampedBottomRightPosMm.Value.x - Data.userReqSizeMm.x,
                    testNewClampedBottomRightPosMm.Value.y + testNewClampedYSizeMm), default, Data,
                InteractionMode.PlaceRectangularCutout);
            
            var validityStateTopRight = InterfaceManager.IsWallObjectPlacementInAnyIgnoreZone(Wall,
                wallPosMm + new float2(testNewClampedBottomRightPosMm.Value.x,
                    testNewClampedBottomRightPosMm.Value.y + testNewClampedYSizeMm), default, Data,
                InteractionMode.PlaceRectangularCutout);
                
            if (!validityStateBottomLeft.IsAnyInvalidState
                && !validityStateBottomRight.IsAnyInvalidState
                && !validityStateTopLeft.IsAnyInvalidState
                && !validityStateTopRight.IsAnyInvalidState)
            {
                // Is a valid state, apply update.
                wallFacadeManager.UpdateRectCutout(Wall, this);
                    
                InitializedUserReqBottomRightPosMm = Data.finalBottomRightPosMm;
                InitializedUserReqClampedSizeMm = Data.finalClampedSizeMm;
                
                Wall.WallData.rectCutouts.Sort((a, b) => a.finalBottomRightPosMm.x.CompareTo(b.finalBottomRightPosMm.x));
                Wall.UnityRectCutouts.Sort((a, b) => a.Data.finalBottomRightPosMm.x.CompareTo(b.Data.finalBottomRightPosMm.x));
            }
            else
            {
                if (validityStateBottomLeft.IsAnyInvalidState)
                    ShowRelevantInvalidDialog(validityStateBottomLeft, interfaceManager.LocalizationData.bottomLeft);
                else if (validityStateBottomRight.IsAnyInvalidState)
                    ShowRelevantInvalidDialog(validityStateBottomRight, interfaceManager.LocalizationData.bottomRight);
                else if (validityStateTopLeft.IsAnyInvalidState)
                    ShowRelevantInvalidDialog(validityStateTopLeft, interfaceManager.LocalizationData.topLeft);
                else if (validityStateTopRight.IsAnyInvalidState)
                    ShowRelevantInvalidDialog(validityStateTopRight, interfaceManager.LocalizationData.topRight);
                
                // Reset data to previous as new one is not valid.
                var data = Data;
                data.userReqBottomRightPosMm = InitializedUserReqBottomRightPosMm;
                data.userReqSizeMm = InitializedUserReqClampedSizeMm;
                SetData(data);
            }
            
            _isXPositionChangedFlag = _isYPositionChangedFlag = _isXSizeChangedFlag = _isYSizeChangedFlag = false;
            
            HierarchyInspectorView.ClearInspectorEmptyGlobal();
            BrickWallFacadeManager.Instance.UpdateAllWallsAndSnapPositions();
            
            UpdateVisualWallOrdering();
        }

        private void ShowRelevantInvalidDialog(WallElementPlacementValidityState validityStateData, string conflictingInputEdgeSide)
        {
            // Else we have a conflict, show where.
            var reason = string.Empty;
            
            if (validityStateData.IsOutsideWallStartZoneForWallIndex.IsInvalid)
                reason = string.Format(interfaceManager.LocalizationData.rectCutoutInvalidUpdateReasonWallStart, conflictingInputEdgeSide, validityStateData.IsOutsideWallStartZoneForWallIndex.ProximityObjectIndex + 1);
            else if (validityStateData.IsOutsideWallEndZoneForWallIndex.IsInvalid)
                reason = string.Format(interfaceManager.LocalizationData.rectCutoutInvalidUpdateReasonWallEnd, conflictingInputEdgeSide, validityStateData.IsOutsideWallEndZoneForWallIndex.ProximityObjectIndex + 1);
            else if (validityStateData.IsTooCloseToMotionJointWithIndex.IsInvalid)
                reason = string.Format(interfaceManager.LocalizationData.rectCutoutInvalidUpdateReasonMotionJoint, conflictingInputEdgeSide, validityStateData.IsTooCloseToMotionJointWithIndex.ProximityObjectIndex + 1);
            else if (validityStateData.IsTooCloseToRectCutoutEdgeWithIndex.IsInvalid)
                reason = string.Format(interfaceManager.LocalizationData.rectCutoutInvalidUpdateReasonRectCutout,
                    conflictingInputEdgeSide, validityStateData.IsTooCloseToRectCutoutEdgeWithIndex.ProximityObjectIndex + 1,
                    validityStateData.IsTooCloseToRectCutoutEdgeWithIndex.ProximityObjectEdgeDirection.ToString().ToLower());
            
            var message = string.Format(interfaceManager.LocalizationData.rectCutoutInvalidUpdateMainMessage, _elementNumber, validityStateData.WallIndex + 1, reason);
                
            // Use appropriate message for what is causing the invalidity.
            User32.MessageBox
            (
                message,
                interfaceManager.LocalizationData.updateCutoutError,
                User32.MessageBoxType.WARNING
            );
        }
    }
}