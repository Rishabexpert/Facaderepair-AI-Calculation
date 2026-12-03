using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PrimeTween;
using ShaderRevamp.Scripts.Frontend;
using ShaderRevamp.Scripts.Frontend.SideView;
using ShaderRevamp.Scripts.Frontend.TopView;
using UnityEngine;
using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts
{
    /// <summary>
    /// This class manages multiple wall segments and handles UI integration for each of them.
    /// The class also handles ordering logic, and interlocking pattern between each wall.
    /// The class also contains global methods for creation/deletion of wall elements.
    /// </summary>
    public class BrickWallFacadeManager : MonoBehaviour
    {
        #region Fields & Reference
        
        internal static BrickWallFacadeManager Instance;

        [Header("References")]
        [SerializeField] internal Transform wallControllersParent;
        
        [Header("Prefabs")]
        [SerializeField] internal GameObject unityRectCutoutPrefab;
        [SerializeField] internal GameObject unityPitchCutoutPrefab;
        [SerializeField] internal GameObject wallPrefab;

        [Header("Appearance")] 
        [SerializeField] internal Material wallMaterial;

        [Header("Capacity Settings (POT values ONLY)")] 
        [Range(4, 512)] [SerializeField] internal int faultyBricksDataTextureSize = 256;
        [Range(4, 512)] [SerializeField] internal int motionJointsDataTextureSize = 16;
        [Range(4, 512)] [SerializeField] internal int rectCutoutsDataTextureSize = 16;
        
        internal List<UnityWallFacade> Walls = new();

        internal DebugTestsManager debugTestsManager;
        
        private InterfaceManager _interfaceManager;

        #endregion Fields & Reference
    
        private void Awake()
        {
            Instance = this;

            debugTestsManager = GetComponent<DebugTestsManager>();
            _interfaceManager = GetComponent<InterfaceManager>();

            PrimeTweenConfig.warnEndValueEqualsCurrent = false;
        }
        
        private void Start() => ClampWallHeightToBrickRows();

        internal UnityWallFacade CreateNewWallWithData(WallData newData, UnityTopViewWallSegment floorPlanDrawingLine)
        {
            // Create a new wall GameObject with the BrickWallController
            var wallObject = Instantiate(wallPrefab, wallControllersParent);
        
            // Get and configure the controller
            var newWallController = wallObject.GetComponent<UnityWallFacade>();
            if (newWallController != null)
            {
                newWallController.Initialize();
                newWallController.TopViewDrawingLine = floorPlanDrawingLine;
                newWallController.WallData = newData;
                Walls.Add(newWallController);
                _interfaceManager.SetActiveFacadeViewWall(newWallController);
                
                wallObject.name = GetWallHierarchyName(newWallController.WallData);
            }
            
            floorPlanDrawingLine.Initialize(newWallController);
            
            UpdateAllWallsAndSnapPositions();
            
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();

            return newWallController;
        }
        
        internal void DeleteWallByIndex(int index)
        {
            if (Walls.Count <= index || !Walls.Contains(Walls[index])) return;
            
            var wallToDelete = Walls[index];

            // First destroy top view drawing line.
            if (wallToDelete.TopViewDrawingLine && wallToDelete.TopViewDrawingLine.gameObject)
                Destroy(wallToDelete.TopViewDrawingLine.gameObject);
            
            // Then destroy all child elements.
            for (var i = wallToDelete.UnityRectCutouts.Count - 1; i >= 0; i--)
                Destroy(wallToDelete.UnityRectCutouts[i].gameObject);
            for (var i = wallToDelete.UnityMotionJoints.Count - 1; i >= 0; i--)
                Destroy(wallToDelete.UnityMotionJoints[i].gameObject);
            
            // Then finally destroy wall.
            Destroy(Walls[index].gameObject);
            Walls.RemoveAt(index);
            
            _interfaceManager.SetActiveFacadeViewWall(Walls.Count > 0 ? Walls[0] : null);

            StartCoroutine(DelayedWallConnectorsUpdate());
        }

        private IEnumerator DelayedWallConnectorsUpdate()
        {
            yield return new WaitForSeconds(0.2f);
            UpdateAllWallsAndSnapPositions();
        }
        
        internal void UpdateMotionJoint(UnityWallFacade wall, UnityMotionJoint motionJoint)
        {
            // Basic safety checks.
            if (!wall.UnityMotionJoints.Contains(motionJoint)) 
                return;

            var index = wall.UnityMotionJoints.IndexOf(motionJoint);
            
            if (index < 0 || index >= wall.WallData.motionJoints.Count || wall.WallData.motionJoints[index].xPositionMm == 0) 
                return;
            
            // Apply changes.
            wall.UpdateMotionJointByIndex(index, motionJoint.Data.xPositionMm);
            
            UpdateAllWallsAndSnapPositions();
            
            HierarchyInspectorView.ClearInspectorEmptyGlobal();
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }
        
        internal void UpdateRectCutout(UnityWallFacade wall, UnityRectCutout rectCutout)
        {
            // Basic safety checks.
            if (!wall.UnityRectCutouts.Contains(rectCutout)) 
                return;

            var index = wall.UnityRectCutouts.IndexOf(rectCutout);
            
            if (index < 0 || index >= wall.WallData.rectCutouts.Count)// || wall.WallData.rectCutouts[index].userReqWidthMm == 0) 
                return;
            
            // Apply changes.
            wall.UpdateRectCutoutByIndex(index, rectCutout.Data);
            
            UpdateAllWallsAndSnapPositions();
            
            HierarchyInspectorView.ClearInspectorEmptyGlobal();
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }
        
        internal void UpdatePitchCutoutBySide(UnityWallFacade wall, PitchCutout updatedData, bool isChangingDirection, bool initializedIsLeftDirection)
        {
            // If changing direction, and we reached here, it means there's no pitch cutout on the other side, so create that side's data and delete this one.
            if (isChangingDirection)
            {
                // If changing existing element's direction which is now deleted, create it's other direction version,
                // directly from passed in data, which already has updated direction.
                wall.CreatePitchCutout(updatedData.isLeftSideDirection, 0, 0, 0, updatedData);
                        
                // Then delete existing unity object (This copy).
                DeletePitchCutout(initializedIsLeftDirection ? wall.UnityPitchCutoutLeft : wall.UnityPitchCutoutRight, initializedIsLeftDirection);
                
                // Return early as the creation/deletion operations already refresh everything on wall.
                return;
            }

            // Otherwise, update the same pitch cutout's data normally with checks.
            if (updatedData.isLeftSideDirection ? !wall.WallData.leftPitchCutout.isPlaced : !wall.WallData.rightPitchCutout.isPlaced) 
                return;
            
            wall.UpdatePitchCutout(updatedData);

            UpdateAllWallsAndSnapPositions();
            
            HierarchyInspectorView.ClearInspectorEmptyGlobal();
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }
        
        internal void UpdateRefGridLine(UnityWallFacade wall, UnityReferenceGridLine refGridLine)
        {
            var selectedObjList = refGridLine.Data.isHorizontal
                ? ref refGridLine.Wall.UnityReferenceGridLinesHorizontal
                : ref refGridLine.Wall.UnityReferenceGridLinesVertical;
            
            // Basic safety checks.
            if (!selectedObjList.Contains(refGridLine)) 
                return;

            var index = selectedObjList.IndexOf(refGridLine);
            
            if (index < 0 || index >= selectedObjList.Count) 
                return;
            
            // Apply changes.
            wall.UpdateRefGridLineByIndex(index, refGridLine.Data);
            
            UpdateAllWallsAndSnapPositions();
            
            HierarchyInspectorView.ClearInspectorEmptyGlobal();
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }

        /// <summary>
        /// Updates all wall positions, starting brick (Full or half), and shader parameters taking everything into account.
        /// </summary>
        internal void UpdateAllWallsAndSnapPositions()
        {
            if (Walls.Count > 0)
            {
                for (var i = 0; i < Walls.Count; i++)
                {
                    if (i == 0)
                    {
                        // The first wall always starts with full
                        var thisWall = Walls[0];
                        
                        thisWall.StartWithHalfBrick = false;
                        
                        // Always start first wall from x = 0.
                        thisWall.transform.position = Vector3.zero;
                    }
                    else
                    {
                        var precedingWall = Walls[i - 1];
                        var xPosition = precedingWall.transform.position.x + precedingWall.WallData.lengthMeters + MainProgram.MainParameters.wallSpacingMeters;

                        Walls[i].transform.position = new Vector3(xPosition, 0, 0);
                    
                        // Set flip pattern based on previous wall's ending
                        var lastWallEndsWithHalf = MortarPatternCalculator.ShouldWallRow0EndWithHalfBrick(precedingWall.WallData.isDesignClosingWall,
                            precedingWall.WallData.isRow0StartWithHalfBrick,
                            MainProgram.MainParameters.wholeBrickLengthMm,
                            MainProgram.MainParameters.mortarThicknessMm,
                            precedingWall.WallData.lengthMm);
                    
                        Walls[i].StartWithHalfBrick = !lastWallEndsWithHalf; // Interlock pattern
                    }
                }
            }

            foreach (var wall in Walls)
                wall.TopViewDrawingLine.UpdateConnectionsState();

            // Special case for closed design.
            UpdateDesignClosedState();
            
            foreach (var wall in Walls)
                wall.UpdateCompleteWallFacade();
            
            _interfaceManager.UpdateFacadeBrickLengthLabels();
            
            _interfaceManager.TopViewInput.UpdateGuidanceAndOpenEndLines();
            
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }

        private void UpdateDesignClosedState()
        {
            if (Walls.Count < 1) return;
            
            var lastWall = Walls[^1];
            
            if (lastWall.WallData.isDesignClosingWall)
            {
                Walls[0].IsLeftOpen = false;
                lastWall.IsRightOpen = false;
            }
        }

        internal void UpdateMortarAndSnapPositionsForAllWalls() 
            => StartCoroutine(UpdateSnapPositionsForAllWallsCoroutine());
        
        private IEnumerator UpdateSnapPositionsForAllWallsCoroutine()
        {
            foreach (var wall in Walls)
            {
                yield return new WaitForSeconds(0.1f);
                wall.UpdateMortarAndSnapPositions();
            }
            
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }
        
        public void UpdateActiveHoveredWallLength(float value)
        {
            if (!_interfaceManager.ActiveHoveredWall) return;
            UpdateWallLength(_interfaceManager.ActiveHoveredWall, value);
        }
        
        public void DebugUpdateFirstMotionJointPosXIfAny(float value)
        {
            if (!_interfaceManager.ActiveHoveredWall || _interfaceManager.ActiveHoveredWall.UnityMotionJoints.Count < 1) return;
            
            var unityMotionJoint = _interfaceManager.ActiveHoveredWall.UnityMotionJoints[0];

            var motionJoint0Data = unityMotionJoint.Data;
            motionJoint0Data.xPositionMm = value;
            unityMotionJoint.SetData(motionJoint0Data);
            
            UpdateMotionJoint(_interfaceManager.ActiveHoveredWall, unityMotionJoint);
            unityMotionJoint.InitializedPositionXMm = unityMotionJoint.Data.xPositionMm;
                    
            var thicknessOffsetMeters = unityMotionJoint.Data.thicknessMm / 2000f;
            unityMotionJoint.transform.position = _interfaceManager.ActiveHoveredWall.transform.position
                                                  + new Vector3(unityMotionJoint.Data.xPositionMm / 1000f + thicknessOffsetMeters, 1f, 500f);
        }
    
        // Methods to update wall properties (called from UI callbacks)
        internal void UpdateWallLength(UnityWallFacade wall, float value)
        {
            var intVal = (int) value;
            
            wall.WallData.lengthMm = 
                Mathf.Clamp(intVal, MainProgram.MainParameters.minWallLengthMm, MainProgram.MainParameters.maxWallLengthMm);
            
            wall.WallData.lengthMeters = wall.WallData.lengthMm / 1000f;
            
            UpdateAllWallsAndSnapPositions();
            
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
            
            // Debug slider
            if (_interfaceManager.debugActiveWallLengthSlider)
                _interfaceManager.debugActiveWallLengthSlider.SetValueWithoutNotify(value);
        }
    
        internal void UpdateWallHeight(float value)
        {
            MainProgram.MainParameters.wallHeightMm = Mathf.Clamp((int) value, 50, 10000000);
            ClampWallHeightToBrickRows();
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }
    
        internal void UpdateBrickLength(float value)
        {
            var intVal = (int) value;
            MainProgram.MainParameters.wholeBrickLengthMm = Mathf.Clamp(intVal, 160, 280);
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }

        internal void UpdateBrickHeight(float value)
        {
            var intVal = (int) value;
            MainProgram.MainParameters.brickHeightMm = Mathf.Clamp(intVal, 30, 80);
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }

        internal void UpdateMortarThickness(float value)
        {
            var intVal = (int) value;
            MainProgram.MainParameters.mortarThicknessMm = Mathf.Clamp(intVal, 5, 15);
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }

        internal void UpdateDefaultMotionJointThickness(float value)
        {
            var intVal = (int) value;
            MainProgram.MainParameters.motionJointThicknessMm = Mathf.Clamp(intVal, 5, 15);
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }

        private void UpdateNewCutoutWidthFromInput(string value)
        {
            UpdateNewCutoutWidth(int.Parse(value));
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }

        private void UpdateNewCutoutHeightFromInput(string value)
        {
            UpdateNewCutoutHeight(int.Parse(value));
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }

        private void UpdateNewCutoutWidth(float value)
        {
            MainProgram.MainParameters.newRectCutoutSizeMm = new Vector2(Mathf.Clamp(value, MainProgram.MainParameters.wholeBrickLengthMm * 2,
                MainProgram.MainParameters.defaultWallLengthMm * 0.5f), MainProgram.MainParameters.newRectCutoutSizeMm.y);
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }

        private void UpdateNewCutoutHeight(float value)
        {
            MainProgram.MainParameters.newRectCutoutSizeMm = new Vector2(MainProgram.MainParameters.newRectCutoutSizeMm.x, Mathf.Clamp(value, MainProgram.MainParameters.brickHeightMm * 2,
                MainProgram.MainParameters.wallHeightMm * 0.5f));
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }
        
        // Wall height clamping to brick row increments
        private static void ClampWallHeightToBrickRows()
        {
            var brickUnitHeight = MainProgram.MainParameters.brickHeightMm + MainProgram.MainParameters.mortarThicknessMm;
            var numberOfRows = Mathf.RoundToInt(MainProgram.MainParameters.wallHeightMm / brickUnitHeight);

            if (numberOfRows < 1) numberOfRows = 1;

            float clampedHeight = numberOfRows * brickUnitHeight;

            // Debug.Log(
            //     $"Wall height clamped: Requested {_brickWallManager.defaultWallHeightMm:F1}mm → Clamped {clampedHeight:F1}mm ({numberOfRows} rows)");
            
            if (Mathf.Abs(MainProgram.MainParameters.wallHeightMm - clampedHeight) > 0.1f)
                MainProgram.MainParameters.wallHeightMm = clampedHeight;
        }

        internal static float GetWallClosestGridLength(UnityWallFacade wall, Vector2 checkPosMm,
            out Vector2 checkPositionWallRelativeMm, out float doubleBrickLength)
        {
            checkPositionWallRelativeMm = new Vector2(
                checkPosMm.x - wall.transform.position.x * 1000f,
                checkPosMm.y
            );
            
            // print($"checkPositionWallRelativeMm: {checkPositionWallRelativeMm}, wall.transform.position.x: {wall.transform.position.x}, checkPosMm.x - wall.transform.position.x * 1000f: {checkPosMm.x - wall.transform.position.x * 1000f}");

            doubleBrickLength = MainProgram.MainParameters.DoubleBrickLengthMm;
            var wallLengthNValue = (wall.WallData.lengthMm - MainProgram.MainParameters.wholeBrickLengthMm) / (MainProgram.MainParameters.wholeBrickLengthMm + MainProgram.MainParameters.mortarThicknessMm);
            var wallLengthNValueInt = (int)Math.Truncate(wallLengthNValue);
            var wallLengthNValueFloatMid = wallLengthNValueInt + 0.5f;
            var wallLengthNValueIntMax = wallLengthNValueInt + 1;
            var nValueArray = new[] {wallLengthNValueInt, wallLengthNValueFloatMid, wallLengthNValueIntMax};
            var nextClosestGridLengthNValue = nValueArray[0];
                
            var difference = Math.Abs(wallLengthNValue - nValueArray[0]);
            foreach (var nValue in nValueArray)
            {
                var currentDifference = Math.Abs(wallLengthNValue - nValue);
                if (currentDifference < difference)
                {
                    nextClosestGridLengthNValue = nValue;
                    difference = currentDifference;
                }
            }
                
            var wallLengthClosestGridLength = MainProgram.MainParameters.wholeBrickLengthMm + nextClosestGridLengthNValue * (MainProgram.MainParameters.wholeBrickLengthMm + MainProgram.MainParameters.mortarThicknessMm);
            return wallLengthClosestGridLength;
        }
        
        internal void RecalculateNewPitchCutoutAngle()
        {
            var activeWall = _interfaceManager.ActiveHoveredWall;
            
            if (!activeWall) return;

            var wallOriginPosMeters = new Vector2(activeWall.transform.position.x, activeWall.transform.position.z);
            var halfWallLengthMm = activeWall.WallData.lengthMm / 2;

            _interfaceManager.NewPitchCutoutCenterOffsetMm = Mathf.Clamp(_interfaceManager.NewPitchCutoutCenterOffsetMm, 0,
                halfWallLengthMm - (MainProgram.MainParameters.wholeBrickLengthMm + MainProgram.MainParameters.mortarThicknessMm));

            // Calculate anchor position from wall center
            var wallTopPlaneCenterAnchorPosMeters = new Vector2(
                wallOriginPosMeters.x + activeWall.WallData.lengthMeters / 2f, 
                MainProgram.MainParameters.wallHeightMm / 1000f
            );
            
            wallTopPlaneCenterAnchorPosMeters += new Vector2(
                _interfaceManager.NewPitchCutoutIsLeftSideDirection ?
                    -_interfaceManager.NewPitchCutoutCenterOffsetMm / 1000f : 
                    _interfaceManager.NewPitchCutoutCenterOffsetMm / 1000f, 
                0
            );

            // For BOTH sides: calculate distance from their respective edge to anchor
            // Left: distance from left edge (origin) to anchor
            // Right: distance from right edge (end) to anchor
            var topPlaneLengthMeters = _interfaceManager.NewPitchCutoutIsLeftSideDirection ? 
                wallTopPlaneCenterAnchorPosMeters.x - wallOriginPosMeters.x :
                wallOriginPosMeters.x + activeWall.WallData.lengthMeters - wallTopPlaneCenterAnchorPosMeters.x;

            var levelHeightMeters = _interfaceManager.NewPitchCutoutLevelHeightMm / 1000f;
            var pitchCutoutHeightMeters = MainProgram.MainParameters.wallHeightMm / 1000f - levelHeightMeters;

            // Same angle calculation for both sides now (both use positive tan)
            _interfaceManager.NewPitchCutoutDegrees = Mathf.Rad2Deg * Mathf.Atan(pitchCutoutHeightMeters / topPlaneLengthMeters);

            _interfaceManager.NewPitchCutoutDegrees = Mathf.Clamp(_interfaceManager.NewPitchCutoutDegrees,
                MainProgram.MainParameters.newPitchCutoutPitchAngleDegreeMinValue, 
                MainProgram.MainParameters.newPitchCutoutPitchAngleDegreeMaxValue);
        }

        internal void ClearAllCutoutsAndMotionJoints()
        {
            foreach (var wall in Walls)
                wall.ClearAll();
            
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }
        
        internal void DeleteMotionJoint(UnityMotionJoint motionJoint)
        {
            motionJoint.Wall.DeleteMotionJointByIndex(MainProgram.GetMotionJointIndexFromWallSegment(motionJoint));
            UpdateAllWallsAndSnapPositions();
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }
        
        internal void DeleteRectCutout(UnityRectCutout rectCutout)
        {
            rectCutout.Wall.DeleteRectCutoutByIndex(MainProgram.GetRectCutoutIndexFromWallSegment(rectCutout));
            UpdateAllWallsAndSnapPositions();
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }
        
        internal void DeletePitchCutout(UnityPitchCutout pitchCutout, bool wasInitializedWasLeftDirection)
        {
            pitchCutout.Wall.DeletePitchCutout(pitchCutout, wasInitializedWasLeftDirection);
            UpdateAllWallsAndSnapPositions();
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }
        
        internal void DeleteRefGridLine(UnityReferenceGridLine gridLine)
        {
            gridLine.Wall.DeleteRefGridLineByIndex(MainProgram.GetReferenceGridLineIndexFromWallSegment(gridLine), gridLine.Data.isHorizontal);
            UpdateAllWallsAndSnapPositions();
            _interfaceManager.hierarchyInspectorView.UpdateHierarchyViewAndRefresh();
        }

        internal static int GetIndexOfWallSegment(UnityWallFacade wall) => Instance.Walls.IndexOf(wall);
        
        internal static string GetWallHierarchyName(WallData component)
        {
            if (!Instance._interfaceManager.LocalizationData) return null;
            
            var index = Instance.Walls
                .IndexOf(Instance.Walls.FirstOrDefault(w => w.WallData.uuid == component.uuid));
            return $"{Instance._interfaceManager.LocalizationData.wallSegment} {index + 1}";
        }
    }
}