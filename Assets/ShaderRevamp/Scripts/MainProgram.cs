using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ShaderRevamp.Scripts.Frontend;
using ShaderRevamp.Scripts.Frontend.SideView;
using ShaderRevamp.Scripts.Localization;
using UnityEngine;
using WindowsImport.User32;
using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts
{
    /// <summary>
    /// The main backend class for the entire program,
    /// containing parameter values, colors, and application/feature lifecycle handling.
    /// </summary>
    public class MainProgram : MonoBehaviour
    {
        /// <summary>
        /// Main parameters used in the program
        /// </summary>
        internal static MainParametersData MainParameters;
    
        /// <summary>
        /// Global colors used in the program
        /// </summary>
        internal static GlobalColorsData GlobalColors;

        /// <summary>
        /// Application target frame rate.
        /// </summary>
        [SerializeField] private int applicationFps = 72;

        /// <summary>
        /// Default parameters declared in inspector.
        /// </summary>
        [SerializeField] private MainParametersData defaultParameters;
    
        /// <summary>
        /// Default colors declared in inspector.
        /// </summary>
        [SerializeField] private GlobalColorsData defaultGlobalColors;
        
        [SerializeField] private RibbonView ribbonView;
        [SerializeField] private ProjectSettingsView projectSettingsView;
        
        private TopViewManager _topViewManager;
        private BrickWallFacadeManager _wallFacadeManager;
        
        private void Awake()
        {
            MainParameters = defaultParameters;
            GlobalColors = defaultGlobalColors;

            _topViewManager = GetComponent<TopViewManager>();
            _wallFacadeManager = GetComponent<BrickWallFacadeManager>();
        }
        
        private IEnumerator Start()
        {
            yield return new WaitForSeconds(0.1f);
            
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = applicationFps;
        }
        
        private void CreateUnityWall(Vector3 floorPlanVisualPosition, Direction floorPlanWallDirection,
            bool isFirstWall, int index, WallData wallData, bool isDesignClosingWall = false)
        {
            // Mid or end walls in design.
            _topViewManager.GenerateWallSegment(floorPlanVisualPosition, floorPlanWallDirection,
                isFirstWall,
                wallData.lengthMeters, isDesignClosingWall, wallData.uuid);

            // Create motion joints, rect cutouts, ref lines and pitch cutouts for the wall.
            if (!isFirstWall)
            {
                _wallFacadeManager.Walls[index - 1].ConnectedEndSideWall = _wallFacadeManager.Walls[index];
                _wallFacadeManager.Walls[index].ConnectedStartSideWall = _wallFacadeManager.Walls[index - 1];
                _wallFacadeManager.Walls[index].TopViewDrawingLine.UpdatePositionRotationByConnected();
            }
            
            // Then populate all cutouts and motion joints.
            CreateWallElements(index, wallData);
        }
        
        private void CreateWallElements(int index, WallData wallData)
        {
            foreach (var rectCutout in wallData.rectCutouts)
                _wallFacadeManager.Walls[index].CreateRectCutout(default, default, rectCutout);
            
            foreach (var motionJoint in wallData.motionJoints)
                _wallFacadeManager.Walls[index].CreateMotionJoint(default, false, motionJoint);
            
            foreach (var horizontalRefLine in wallData.referenceGridLinesHorizontal)
                _wallFacadeManager.Walls[index].CreateReferenceGridLine(horizontalRefLine);
            
            foreach (var verticalRefLine in wallData.referenceGridLinesVertical)
                _wallFacadeManager.Walls[index].CreateReferenceGridLine(verticalRefLine);
            
            if (wallData.leftPitchCutout.isPlaced)
                _wallFacadeManager.Walls[index].CreatePitchCutout(true, 0, 0, 0, wallData.leftPitchCutout);
            
            if (wallData.rightPitchCutout.isPlaced)
                _wallFacadeManager.Walls[index].CreatePitchCutout(false, 0, 0, 0, wallData.rightPitchCutout);
            
            _wallFacadeManager.Walls[index].TopViewDrawingLine.UpdatePositionRotationByConnected();
        }
        
        /// <summary>
        /// Loads and generates the design.
        /// </summary>
        /// <param name="fileDirectPath">Direct file path to load, if any.</param>
        /// <returns>Loaded file label to show in hierarchy, with a default value.</returns>
        internal string LoadAndGenerateDesign(string fileDirectPath = null)
        {    
            var (designFileNameLabel, loadedData)
                = FileDataSerializer.LoadDesignDataFromFile(
                    LocalizationManager.LocalizationData.hierarchyDesignUnsaved,
                    LocalizationManager.LocalizationData.designConfiguration,
                    LocalizationManager.LocalizationData.loadDesign,
                    fileDirectPath);

            if (loadedData?.wallSegments == null || loadedData.wallSegments.Count < 1) return designFileNameLabel;
    
            ribbonView.OnNewProjectClick(null);
            TopViewManager.IsLoadingDesignFromFile = true;
            LoadMainProgramParametersFromFile(loadedData.projectSettingsData);
    
            _wallFacadeManager.Walls = new List<UnityWallFacade>(loadedData.wallSegments.Count);

            // Create walls sequentially in both top view and side view.
            for (var i = 0; i < loadedData.wallSegments.Count; i++)
            {
                var wallData = loadedData.wallSegments[i];
                if (i < loadedData.wallSegments.Count)
                    CreateUnityWall(wallData.floorPlanVisualPosition, 
                        wallData.floorPlanWallDirection, i == 0, i, wallData,
                        i == loadedData.wallSegments.Count - 1);
            }
    
            _wallFacadeManager.UpdateAllWallsAndSnapPositions();
            TopViewManager.IsLoadingDesignFromFile = false;

            return designFileNameLabel;
        }
        
        private void LoadMainProgramParametersFromFile(ProjectSettingsData projectSettingsData)
        {
            MainParameters.wholeBrickLengthMm = projectSettingsData.brickDimensionsMm.x;
            MainParameters.brickHeightMm = projectSettingsData.brickDimensionsMm.y;
            MainParameters.wallHeightMm = projectSettingsData.wallHeightMm;
            MainParameters.mortarThicknessMm = projectSettingsData.mortarThicknessMm;
            MainParameters.motionJointThicknessMm = projectSettingsData.motionJointThicknessMm;
            MainParameters.defaultRectCutoutRevealType = projectSettingsData.globalRevealType;
            
            projectSettingsView.ApplyCurrentMainParametersToProjectSettings();
        }
        
        /// <summary>
        /// Generates the Unity scene elements for a motion joint
        /// </summary>
        /// <param name="wall">The index of the target wall segment</param>
        /// <param name="data">The index of the motion joint to generate scene elements for</param>
        internal static void GenerateUnityMotionJoint(UnityWallFacade wall, MotionJoint data)
        {
            var unityObjectName = InterfaceManager.Instance.LocalizationData.motionJoint;
            var unityObjectEndName = InterfaceManager.Instance.LocalizationData.motionJointEnd;
        
            var preMotionJointLengthMeters = 0f;
        
            preMotionJointLengthMeters += data.thicknessMm / 2000f;

            var motionJointPosMeters = new Vector3(data.xPositionMm / 1000f, 1f, 500f);

            var isMortarThickness = Mathf.RoundToInt(data.thicknessMm) == Mathf.RoundToInt(MainParameters.mortarThicknessMm);
            var chosenColor = isMortarThickness ? GlobalColors.motionJointMortarThicknessLineVisualColor : GlobalColors.motionJointLineVisualColor;
        
            var motionJointLine = DrawLines.CreateLine(
                wall.transform.position + new Vector3(motionJointPosMeters.x + preMotionJointLengthMeters, 1f, 500f),
                Vector3.back * 1000f, chosenColor, MainParameters.motionJointEdgeVisualLineThicknessPixels);
        
            var motionJointEndLine = DrawLines.CreateLine(
                wall.transform.position + new Vector3(motionJointPosMeters.x - preMotionJointLengthMeters, 1f, 500f),
                Vector3.back * 1000f, chosenColor, MainParameters.motionJointEdgeVisualLineThicknessPixels);

            var unityMotionJoint = motionJointLine.AddComponent<UnityMotionJoint>();
            wall.UnityMotionJoints.Add(unityMotionJoint);
            
            var topViewMotionJointLine = DrawLines.CreateLine(Vector3.zero, Vector3.back
                * MainParameters.HalfBrickLengthMm / 1000f / 0.1f, chosenColor, data.thicknessMm / 2f);
        
            topViewMotionJointLine.transform.parent = wall.TopViewDrawingLine.transform;
            topViewMotionJointLine.transform.localPosition = new Vector3
            (
                MainParameters.HalfBrickLengthMm / 2000f / 0.1f,
                4f,
                motionJointPosMeters.x / topViewMotionJointLine.transform.parent.localScale.z);
            
            topViewMotionJointLine.transform.localRotation = Quaternion.Euler(0, 90, 0);
            topViewMotionJointLine.transform.localScale = new Vector3(topViewMotionJointLine.transform.localScale.x, topViewMotionJointLine.transform.localScale.y, 1);
            topViewMotionJointLine.name = unityObjectName;
            topViewMotionJointLine.layer = LayerMask.NameToLayer(StringConstants.TopViewLayerName);
            
            unityMotionJoint.Initialize(wall, data, motionJointEndLine, topViewMotionJointLine);
            wall.UnityMotionJoints = wall.UnityMotionJoints.OrderBy(c => c.Data.xPositionMm).ToList();
        
            motionJointLine.name = unityObjectName;
            motionJointEndLine.name = unityObjectEndName;
            
            motionJointLine.transform.SetParent(wall.transform, true);
            motionJointEndLine.transform.SetParent(motionJointLine.transform, true);
            
            motionJointLine.layer = motionJointEndLine.layer = LayerMask.NameToLayer(StringConstants.SideViewLayerName);
        }
        
        /// <summary>
        /// Generates the Unity scene elements for a reference grid line.
        /// </summary>
        /// <param name="wall">The index of the target wall segment</param>
        /// <param name="data">The index of the reference grid line to generate scene elements for</param>
        internal static void GenerateUnityReferenceGridLine(UnityWallFacade wall, ReferenceGridLine data)
        {
            var inputManager = InterfaceManager.Instance;
            
            var isHorizontal = data.isHorizontal;

            var selectedUnityObjList = isHorizontal ? ref wall.UnityReferenceGridLinesHorizontal : ref wall.UnityReferenceGridLinesVertical;
            
            var unityObjectName = $"{inputManager.LocalizationData.referenceGridLine} : "
                                  + (isHorizontal ? inputManager.LocalizationData.horizontal
                                      : inputManager.LocalizationData.vertical);
            
            var wallPos = wall.transform.position;

            var linePosMeters = isHorizontal
                ? new Vector3(wallPos.x + wall.WallData.lengthMeters, 1f, data.positionMm.y / 1000f)
                : new Vector3(wallPos.x + data.positionMm.x / 1000f, 1f, MainParameters.wallHeightMm / 1000f);
        
            var line = DrawLines.CreateLine
            (
                new Vector3(linePosMeters.x, 1f, linePosMeters.z),
                isHorizontal ? Vector3.left * (wall.WallData.lengthMeters + 0.025f) : Vector3.back * (MainParameters.wallHeightMm / 1000 + 0.15f),
                GlobalColors.referenceGridLineVisualColor,
                MainParameters.motionJointEdgeVisualLineThicknessPixels
            );

            var unityReferenceGridLine = line.AddComponent<UnityReferenceGridLine>();
            
            selectedUnityObjList.Add(unityReferenceGridLine);

            ReOrderReferenceGridLinesList(wall, isHorizontal);
            
            unityReferenceGridLine.Initialize(wall, data);

            line.name = unityObjectName;
            line.transform.SetParent(wall.transform, true);
            line.layer = LayerMask.NameToLayer(StringConstants.SideViewLayerName);
        }
        
        internal static void GenerateUnityPitchCutout(UnityWallFacade wall, PitchCutout data, GameObject obj)
        {
            obj.name = InterfaceManager.Instance.LocalizationData.pitchCutout;

            var unityPitchCutout = obj.GetComponent<UnityPitchCutout>();
            unityPitchCutout.Initialize(data, wall);
        }
    
        internal static void GenerateUnityRectCutout(UnityWallFacade wall, RectCutout data, GameObject obj)
        {
            // Prepare the cutout visual.
            var newUnityCutoutComponent = obj.GetComponent<UnityRectCutout>();
            wall.UnityRectCutouts.Add(newUnityCutoutComponent);
            newUnityCutoutComponent.Initialize(data, wall);
        }
        
        internal static void DeleteWallSegmentElements(List<UnityWallFacade> wallSegmentsToDelete = null,
            List<UnityRectCutout> rectCutoutsToDelete = null, List<UnityPitchCutout> pitchCutoutsToDelete = null,
            List<UnityMotionJoint> motionJointsToDelete = null, List<UnityReferenceGridLine> refGridLinesToDelete = null)
        {
            // Validate wall segments before proceeding with any deletions
            if (wallSegmentsToDelete != null && wallSegmentsToDelete.Any())
            {
                // Get the indices of wall segments to be deleted
                var indicesToDelete = wallSegmentsToDelete
                    .Select(ws => BrickWallFacadeManager.Instance.Walls.FindIndex(w => w.WallData.uuid == ws.WallData.uuid))
                    .OrderBy(index => index)
                    .ToList();

                // Validation checks
                var isValidDeletion = true;
                var validationMessage = "";

                if (!TopViewManager.IsCreatingNewDesign)
                {
                    // Check 1: All indices must be valid (not -1)
                    if (indicesToDelete.Any(i => i == -1))
                    {
                        isValidDeletion = false;
                        validationMessage = LocalizationManager.LocalizationData.deleteWallSegmentNotFoundErrorMessage;
                    }
                    // Check 2: Must end with the last element
                    else if (indicesToDelete.Max() != BrickWallFacadeManager.Instance.Walls.Count - 1)
                    {
                        isValidDeletion = false;
                        validationMessage = LocalizationManager.LocalizationData.deleteWallSegmentMustIncludeLastErrorMessage;
                    }
                    // Check 3: Must be consecutive
                    else if (indicesToDelete.Count > 1)
                    {
                        for (var i = 1; i < indicesToDelete.Count; i++)
                        {
                            if (indicesToDelete[i] != indicesToDelete[i - 1] + 1)
                            {
                                isValidDeletion = false;
                                validationMessage = LocalizationManager.LocalizationData.deleteWallSegmentMustBeConsecutiveErrorMessage;
                                break;
                            }
                        }
                    }
                }

                if (!isValidDeletion)
                {
                    Debug.LogWarning($"Invalid wall segment deletion: {validationMessage}");
                
                    User32.MessageBox
                    (
                        $"{LocalizationManager.LocalizationData.invalidWallSegmentDeletionErrorMessagePrefix}.\n\n{validationMessage}",
                        LocalizationManager.LocalizationData.deleteElements,
                        User32.MessageBoxType.WARNING
                    );
                
                    return;
                }
            }
        
            if (rectCutoutsToDelete != null)
            {
                foreach (var cutOutToDelete in rectCutoutsToDelete)
                    BrickWallFacadeManager.Instance.DeleteRectCutout(cutOutToDelete);
            }
            
            if (pitchCutoutsToDelete != null)
            {
                foreach (var pitchCutout in pitchCutoutsToDelete)
                    BrickWallFacadeManager.Instance.DeletePitchCutout(pitchCutout, pitchCutout.Data.isLeftSideDirection);
            }
        
            if (motionJointsToDelete != null)
            {
                foreach (var motionJointToDelete in motionJointsToDelete)
                    BrickWallFacadeManager.Instance.DeleteMotionJoint(motionJointToDelete);
            }
            
            if (refGridLinesToDelete != null)
            {
                foreach (var refLineToDelete in refGridLinesToDelete)
                    BrickWallFacadeManager.Instance.DeleteRefGridLine(refLineToDelete);
            }
        
            if (wallSegmentsToDelete != null)
            {
                foreach (var wallSegmentToDelete in wallSegmentsToDelete.ToList())
                {
                    if (BrickWallFacadeManager.Instance.Walls.Any(w => w.WallData.uuid == wallSegmentToDelete.WallData.uuid))
                        BrickWallFacadeManager.Instance.DeleteWallByIndex(BrickWallFacadeManager.Instance.Walls.IndexOf(wallSegmentToDelete));
                }
            }
        }
    
        internal static int GetRectCutoutIndexFromWallSegment(UnityRectCutout component)
            => component.Wall.UnityRectCutouts.IndexOf(component);
    
        internal static int GetMotionJointIndexFromWallSegment(UnityMotionJoint component)
            => component.Wall.UnityMotionJoints.IndexOf(component);
        
        internal static int GetReferenceGridLineIndexFromWallSegment(UnityReferenceGridLine component)
        {
            var selectedObjList = component.Data.isHorizontal
                ? ref component.Wall.UnityReferenceGridLinesHorizontal
                : ref component.Wall.UnityReferenceGridLinesVertical;
            
            return selectedObjList.IndexOf(component);
        }

        internal static bool IsFloatApproximatelyEqualTo(float a, float b, float tolerance = 0.0001f) => Mathf.Abs(a - b) < tolerance;

        internal static void ReOrderReferenceGridLinesList(UnityWallFacade wall, bool isHorizontal)
        {
            ref var wallData = ref wall.WallData;
                
            var selectedDataList = isHorizontal
                ? wallData.referenceGridLinesHorizontal
                : wallData.referenceGridLinesVertical;
            var selectedUnityObjList = isHorizontal
                ? wall.UnityReferenceGridLinesHorizontal
                : wall.UnityReferenceGridLinesVertical;
    
            if (isHorizontal)
            {
                selectedDataList.Sort((a, b) => a.positionMm.y.CompareTo(b.positionMm.y));
                selectedUnityObjList.Sort((a, b) => a.Data.positionMm.y.CompareTo(b.Data.positionMm.y));
            }
            else
            {
                selectedDataList.Sort((a, b) => a.positionMm.x.CompareTo(b.positionMm.x));
                selectedUnityObjList.Sort((a, b) => a.Data.positionMm.x.CompareTo(b.Data.positionMm.x));
            }
        }
    }
}