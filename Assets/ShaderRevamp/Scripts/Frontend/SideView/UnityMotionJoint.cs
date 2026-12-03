using Plugins.Line_Renderer;
using UnityEngine;
using WindowsImport.User32;
using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts.Frontend.SideView
{
    /// <summary>
    /// Behaviour to handle the actual motion joint visuals in scene.
    /// </summary>
    public class UnityMotionJoint : UnityWallObject
    {
        internal UnityWallFacade Wall;
        
        internal MotionJoint Data
        {
            get
            {
                var returnedVal = new MotionJoint { xPositionMm = -1000000 };         // Safe default so faulty element is never visible.

                if (Wall.WallData.motionJoints.Count == Wall.UnityMotionJoints.Count
                        && Wall.UnityMotionJoints.Contains(this))
                    returnedVal = Wall.WallData.motionJoints[Wall.UnityMotionJoints.IndexOf(this)];
                
                return returnedVal;
            }
        }

        internal void SetData(MotionJoint newData) =>
            Wall.WallData.motionJoints[Wall.UnityMotionJoints.IndexOf(this)] = newData;

        private Renderer _startLineRenderer;
        private Renderer _endLineRenderer;
        
        private LineMesh _startLineMesh;
        private LineMesh _endLineMesh;
        
        private Transform _topViewLine;

        private Color _initializedColor;

        internal float InitializedPositionXMm { get; set; }
    
        internal bool IsPositionChanged { get; private set; }
        
        private bool _highlightingAllowed;

        private int _elementNumber;

        internal void Initialize(UnityWallFacade parentWall, MotionJoint data, GameObject endLine, GameObject topViewLine)
        {
            base.Initialize();
            
            _highlightingAllowed = true;
            
            Wall = parentWall;

            _startLineRenderer = GetComponent<Renderer>();
            _endLineRenderer = endLine.GetComponent<Renderer>();
            
            _startLineMesh = GetComponent<LineMesh>();
            _endLineMesh = endLine.GetComponent<LineMesh>();
            _topViewLine = topViewLine.transform;

            InitializedPositionXMm = data.xPositionMm;

            _initializedColor = _startLineRenderer.sharedMaterial.color;

            UpdateIndexLabel();
            
            _endLineRenderer.transform.SetParent(transform, true);
        }

        internal void DeleteTopViewLine()
        {
            if (_topViewLine) Destroy(_topViewLine.gameObject);
        }

        internal void UpdateVisualWallOrdering()
        {
            InitializedPositionXMm = Data.xPositionMm;
                    
            var thicknessOffsetMeters = Data.thicknessMm / 2000f;
            
            DrawLines.ChangeLine
            (
                _startLineMesh,
                Wall.transform.position + new Vector3(Data.xPositionMm / 1000f + thicknessOffsetMeters, 1f, 500f),
                Vector3.back * 1000f
            );
            
            DrawLines.ChangeLine
            (
                _endLineMesh,
                Wall.transform.position + new Vector3(Data.xPositionMm / 1000f - thicknessOffsetMeters, 1f, 500f),
                Vector3.back * 1000f
            );
            
            _topViewLine.localPosition = new Vector3
            (
                MainProgram.MainParameters.HalfBrickLengthMm / 2000f / 0.1f,
                4f,
                Data.xPositionMm / 1000f / _topViewLine.parent.localScale.z);
            
            UpdateIndexLabel();
        }
        
        private void UpdateIndexLabel()
        {
            var wallIndex = wallFacadeManager.Walls.IndexOf(Wall);
            var index = wallFacadeManager.Walls[wallIndex].UnityMotionJoints.IndexOf(this);

            if (!Label)
            {
                var labelObject = Instantiate(interfaceManager.unityMotionJointLabelPrefab).transform;
                Label = labelObject.GetComponent<NumberingObject>();
                labelObject.SetParent(transform,true);
                labelObject.localPosition = new Vector3(0, labelObject.localPosition.y, labelObject.localPosition.z);
            }
            
            Label.UpdateWithIncrementedIndex(index);

            _elementNumber = index + 1;

            // gameObject.name = $"{InterfaceManager.Instance.LocalizationData.motionJoint} {index + 1}";
        }
    
        internal void SetHighlighted(bool activate)
        {
            if (!_highlightingAllowed)
                return;
        
            _startLineRenderer.material.color = _endLineRenderer.material.color = activate ?
                MainProgram.GlobalColors.motionJointLineVisualHighlightedColor
                : _initializedColor;
        }

        // public void UpdateComponentPreview()
        // {
        //     if (MainProgram.IsFloatApproximatelyEqualTo(motionJoint.positionMeters ,InitializedPosition)) 
        //         return;
        //
        //     // var wallSegment = TopViewManager.GetWallSegmentFromUuid(motionJoint.wallSegmentUuid);
        //     // if (string.IsNullOrWhiteSpace(wallSegment.uuid))
        //     // {
        //     //     Debug.LogError("Given wall segment for motion joint is null");
        //     //     return;
        //     // }
        //
        //     var updatedMouseWorldPosition = new Vector3(motionJoint.positionMeters, 10f, 1f);
        //
        //     if (SideViewInput != null)
        //     {
        //         SideViewInput.SetMotionJointMode(true);
        //         SideViewInput.SetLooseMotionJointLoosePlacementMode(true);
        //     
        //         var validPosition = SideViewInput.UpdateSnapWorldPositionAndValidate(updatedMouseWorldPosition, true, motionJoint.uuid);
        //     
        //         // TODO: Show red preview for invalid.
        //         print($"validPosition 333333: {validPosition}");
        //     
        //         SideViewInput.SetLooseMotionJointLoosePlacementMode(false);
        //         SideViewInput.SetMotionJointModeSilently(false);
        //     }
        // }
    
        internal void UpdateComponent()
        {
            IsPositionChanged = !MainProgram.IsFloatApproximatelyEqualTo(Data.xPositionMm, InitializedPositionXMm);

            if (!IsPositionChanged)
            {
                Debug.Log("Nothing changed on motion joint, aborting update.");
                return;
            }
        
            if (Wall == null)
            {
                Debug.LogError("Given wall segment for motion joint is null");
                return;
            }

            if (wallFacadeManager == null) return;
            
            var validityState = InterfaceManager.IsWallObjectPlacementInAnyIgnoreZone(Wall,
                new Vector2(Wall.transform.position.x * 1000f + Data.xPositionMm, MainProgram.MainParameters.wallHeightMm / 2f), Data,
                default, InteractionMode.PlaceMotionJoint);
            
            // print($"Test updating motion joint x: {Data.xPositionMm}");
                
            if (!validityState.IsAnyInvalidState)
            {
                // Is a valid state, apply update.
                wallFacadeManager.UpdateMotionJoint(Wall, this);
                InitializedPositionXMm = Data.xPositionMm;
                    
                var thicknessOffsetMeters = Data.thicknessMm / 2000f;
                transform.position = Wall.transform.position + new Vector3(Data.xPositionMm / 1000f + thicknessOffsetMeters, 1f, 500f);
                
                Wall.WallData.motionJoints.Sort((a, b) => a.xPositionMm.CompareTo(b.xPositionMm));
                Wall.UnityMotionJoints.Sort((a, b) => a.Data.xPositionMm.CompareTo(b.Data.xPositionMm));
            }
            else
            {
                // Else we have a conflict, show where.
                var reason = string.Empty;
                
                if (validityState.IsOutsideWallStartZoneForWallIndex.IsInvalid)
                    reason = string.Format(interfaceManager.LocalizationData.motionJointInvalidUpdateReasonWallStart, validityState.IsOutsideWallStartZoneForWallIndex.ProximityObjectIndex + 1);
                else if (validityState.IsOutsideWallEndZoneForWallIndex.IsInvalid)
                    reason = string.Format(interfaceManager.LocalizationData.motionJointInvalidUpdateReasonWallEnd, validityState.IsOutsideWallEndZoneForWallIndex.ProximityObjectIndex + 1);
                else if (validityState.IsTooCloseToMotionJointWithIndex.IsInvalid)
                    reason = string.Format(interfaceManager.LocalizationData.motionJointInvalidUpdateReasonMotionJoint, validityState.IsTooCloseToMotionJointWithIndex.ProximityObjectIndex + 1);
                else if (validityState.IsTooCloseToRectCutoutEdgeWithIndex.IsInvalid)
                    reason = string.Format(interfaceManager.LocalizationData.motionJointInvalidUpdateReasonRectCutout, validityState.IsTooCloseToRectCutoutEdgeWithIndex.ProximityObjectIndex + 1,
                        validityState.IsTooCloseToRectCutoutEdgeWithIndex.ProximityObjectEdgeDirection.ToString().ToLower());
                
                var message = string.Format(interfaceManager.LocalizationData.motionJointInvalidUpdateMainMessage, _elementNumber, validityState.WallIndex + 1, reason);
                
                // Use appropriate message for what is causing the invalidity.
                User32.MessageBox
                (
                    message,
                    interfaceManager.LocalizationData.updateMotionJointError,
                    User32.MessageBoxType.WARNING
                );
                
                // Reset data to previous as new one is not valid.
                var data = Data;
                data.xPositionMm = InitializedPositionXMm;
                SetData(data);
            }
            
            IsPositionChanged = false;
            
            HierarchyInspectorView.ClearInspectorEmptyGlobal();
            BrickWallFacadeManager.Instance.UpdateAllWallsAndSnapPositions();

            UpdateVisualWallOrdering();
        }
    }
}