using System;
using System.Collections.Generic;
using System.Linq;
using PrimeTween;
using ShaderRevamp.Scripts.Frontend;
using ShaderRevamp.Scripts.Frontend.SideView;
using ShaderRevamp.Scripts.Frontend.TopView;
using ShaderRevamp.Scripts.Localization;
using TMPro;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using WindowsImport.User32;
using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts
{
    /// <summary>
    /// Global input and validity checks class.
    /// This class contains logic for mouse based placement of walls/elements and their highlights on UI/Walls.
    /// Also contains complete logic to perform sanity/validity checks for all types of wall elements during their creation or updates.
    /// </summary>
    public class InterfaceManager : MonoBehaviour
    {
        internal static InterfaceManager Instance;
        
        internal UnityWallFacade ActiveHoveredWall;
        
        internal InteractionMode CurrentPlacementMode { get; private set; } = InteractionMode.None;
        
        /// <summary>
        /// Access to global localization data.
        /// </summary>
        public LocalizationData LocalizationData { get; private set; }
        
        private readonly Dictionary<string, VisualElement> _uiElements = new();
        
        [Header("References")]
        [SerializeField] internal HierarchyInspectorView hierarchyInspectorView;
        [SerializeField] internal BomView bomView;
        
        [SerializeField] private UIDocument uiDocument;
        
        [SerializeField] private TopView topView;
        [SerializeField] private SideView sideView;
        [SerializeField] private RibbonView ribbonView;
        
        [SerializeField] internal UnityEngine.UI.Slider debugActiveWallLengthSlider;
        
        [Header("Prefabs")] 
        [SerializeField] internal GameObject wallOriginPrefab;
        [SerializeField] private GameObject brickLengthLabelPrefab;
        [SerializeField] internal GameObject unityCutoutLabelPrefab;
        [SerializeField] internal GameObject unityMotionJointLabelPrefab;
        [SerializeField] internal GameObject unityReferenceGridLineLabelPrefab;
    
        [Header("Interaction Settings")]
        [Tooltip("Show snap indicators for better visual feedback")]
        [SerializeField] private Transform rectCutoutCrosshair;
        [SerializeField] private Transform pitchCutoutCrosshair;
        [SerializeField] private int brickLengthLabelPerWallPoolSize = 50;
        
        [SerializeField] private float snapIndicatorWidthMeters = 0.005f;
        [SerializeField] private List<GameObject> rectCutoutPlacementIndicatorLines = new();
        
        [SerializeField] private float referenceGridLinesProtrudeOffset = 0.005f;

        [SerializeField] private float mouseMoveUpdateSquaredThreshold = 0.00001f;
        
        /// <summary>
        /// The layer for all elements in top view.
        /// </summary>
        [SerializeField] private LayerMask topViewLayer;
        
        /// <summary>
        /// The layer for all elements in side view.
        /// </summary>
        [SerializeField] private LayerMask sideViewLayer;
        
        private BrickWallFacadeManager _wallFacadeManager;
        
        private LineRenderer _snapIndicator;
        
        internal bool NewPitchCutoutIsLeftSideDirection;
        internal float NewPitchCutoutCenterOffsetMm;
        internal float NewPitchCutoutDegrees;
        internal float NewPitchCutoutLevelHeightMm;
        
        internal float2 NewPitchCutoutWallLocalTopCornerMeters;
        internal float2 NewPitchCutoutWallLocalCenterAnchorPosMm;
        internal float NewPitchCutoutWallLocalCenterOffsetMm;
        internal float NewPitchCutoutWallLocalLevelHeightMeters;

        private PositionIndicatorType _currentIndicatorType = PositionIndicatorType.None;
        
        internal (UnityWallFacade, Vector2) lastHoverWallMousePositionMm;
        
        // Input System
        private InputAction _mousePositionAction;
        private InputAction _mouseClickAction;
        
        internal SideViewInput sideViewInput;
        internal TopViewInput TopViewInput;
        
        private TextMeshPro[] _brickSizeTextPool;
        
        private Camera _mainCamera;
        
        private Vector3 _initialCamPos;
        
        private Vector3 _lastCurrentMouseWorldPosition;
        
        private float _initialCamOrthoSize;
        
        private bool _isMotionJointPreciseMode;
        private bool _isVisualizingBrickLengths;
        
        private void Awake()
        {
            Instance = this;
            
            _wallFacadeManager = GetComponent<BrickWallFacadeManager>();
            
            PrimeTweenConfig.warnEndValueEqualsCurrent = false;
            
            _mainCamera = Camera.main;

            sideViewInput = GetComponent<SideViewInput>();
            TopViewInput = GetComponent<TopViewInput>();
            
            // Create input actions
            _mousePositionAction = new InputAction("MousePosition", binding: "<Mouse>/position");
            _mouseClickAction = new InputAction("MouseClick", binding: "<Mouse>/leftButton");
        
            // Enable input actions
            _mousePositionAction.Enable();
            _mouseClickAction.Enable();
        }
        
        private void Start()
        {
            LocalizationData = LocalizationManager.LocalizationData;

            NewPitchCutoutDegrees = MainProgram.MainParameters.newPitchCutoutDefaultPitchAngleDegree;
            
            // Initialize UI
            _initialCamPos = _mainCamera.transform.position;
            _initialCamOrthoSize = _mainCamera.orthographicSize;
            
            InitializeUI();
            InitializeVisualIndicators();
        }
        
        private void OnDestroy()
        {
            // Clean up input actions
            _mousePositionAction.Dispose();
            _mouseClickAction.Dispose();
        }
        
        private void Update()
        {
            // Check for wall selection via mouse position.
            SetActiveWallControllerBasedOnMousePosition();
            
            var allowSnapIndication = HandleUpdateInput();
            UpdateVisualIndicators(allowSnapIndication);
        }
        
        public void ToggleFacadeView(bool isFacadeView)
            => _mainCamera.cullingMask = isFacadeView ? sideViewLayer : topViewLayer;

        public Vector3 CurrentMouseWorldPosition { get; private set; }
        
        public UnityTopViewWallSegment CurrentTopFloorPlanLineHoveredOver { get; private set; }

        private void InitializeUI()
        {
            if (uiDocument == null) return;
        
            var root = uiDocument.rootVisualElement;
        
            // Store references to UI elements
            string[] elementIds = {
                "wall-length", "wall-height", "brick-length", "brick-height", "mortar-thickness",
                "motion-joint-thickness", "brick-count",
                "btn-debug-brick-lengths", "btn-reset-camera", "btn-clear-all"
            };
        
            foreach (var id in elementIds)
            {
                var element = root.Q(id);
                if (element != null)
                {
                    _uiElements[id] = element;
                }
            }
        
            // Set up event handlers using RegisterCallback
            if (_uiElements.TryGetValue("CutoutModeButton", out var cutoutBtn2))
                cutoutBtn2.RegisterCallback<ClickEvent>(_ => SetInteractionMode(InteractionMode.PlaceRectangularCutout));
            
            if (_uiElements.TryGetValue("PitchCutoutModeButton", out var pitchCutoutBtn2))
                pitchCutoutBtn2.RegisterCallback<ClickEvent>(_ => SetInteractionMode(InteractionMode.PlacePitchCutout));
            
            if (_uiElements.TryGetValue("MotionJointModeButton", out var jointBtn2))
                jointBtn2.RegisterCallback<ClickEvent>(_ => SetInteractionMode(InteractionMode.PlaceMotionJoint));
            
            if (_uiElements.TryGetValue("btn-clear-all", out var clearAllBtn))
                clearAllBtn.RegisterCallback<ClickEvent>(_ => _wallFacadeManager.ClearAllCutoutsAndMotionJoints());
            
            if (_uiElements.TryGetValue("btn-reset-camera", out var resetCamBtn))
                resetCamBtn.RegisterCallback<ClickEvent>(_ => ResetCameraToInitial());
            
            if (_uiElements.TryGetValue("btn-debug-brick-lengths", out var debugBrickLengthsBtn))
                debugBrickLengthsBtn.RegisterCallback<ClickEvent>(_ =>
                {
                    _isVisualizingBrickLengths = !_isVisualizingBrickLengths;
                    foreach (var wallController in _wallFacadeManager.Walls)
                        wallController.VisualizeBrickLengths(_isVisualizingBrickLengths);
                });
        
            // Set up sliders/fields for wall properties
            // SetupNumericField("wall-length", UpdateWallLength, UpdateSnapPositionsForAllWalls);
            SetupNumericField("wall-height", _wallFacadeManager.UpdateWallHeight, _wallFacadeManager.UpdateMortarAndSnapPositionsForAllWalls);
            SetupNumericField("brick-length", _wallFacadeManager.UpdateBrickLength, _wallFacadeManager.UpdateMortarAndSnapPositionsForAllWalls);
            SetupNumericField("brick-height", _wallFacadeManager.UpdateBrickHeight, _wallFacadeManager.UpdateMortarAndSnapPositionsForAllWalls);
            SetupNumericField("mortar-thickness", _wallFacadeManager.UpdateMortarThickness, _wallFacadeManager.UpdateMortarAndSnapPositionsForAllWalls);
            SetupNumericField("motion-joint-thickness", _wallFacadeManager.UpdateDefaultMotionJointThickness, _wallFacadeManager.UpdateMortarAndSnapPositionsForAllWalls);
            
            // Initialize brick size label pool.
            if (_wallFacadeManager.debugTestsManager.showBrickLengthsForAll)
                brickLengthLabelPerWallPoolSize *= 10;
            
            _brickSizeTextPool = new TextMeshPro[brickLengthLabelPerWallPoolSize];
            for (var i = 0; i < _brickSizeTextPool.Length; i++)
                _brickSizeTextPool[i] = Instantiate(brickLengthLabelPrefab, transform).GetComponent<TextMeshPro>();
        }
        
        private void InitializeVisualIndicators()
        {
            var indicatorObj = new GameObject("SnapIndicator")
            {
                // indicatorObj.transform.SetParent(transform);
                layer = LayerMask.NameToLayer(StringConstants.SideViewLayerName)
            };
            _snapIndicator = indicatorObj.AddComponent<LineRenderer>();
            
            _snapIndicator.material = new Material(Shader.Find("Sprites/Default"));
            _snapIndicator.startColor = _snapIndicator.endColor = MainProgram.GlobalColors.objectSnapPlacementGuideIndicatorColor;
            _snapIndicator.startWidth = snapIndicatorWidthMeters;
            _snapIndicator.endWidth = snapIndicatorWidthMeters;
            _snapIndicator.positionCount = 0;
            _snapIndicator.enabled = false;
            
            CreateRectCutoutPlacementLines();
        }
    
        private void SetupNumericField(string id, Action<float> callback, Action callbackPointerOut = null)
        {
            if (!_uiElements.TryGetValue(id, out var element)) 
                return;

            if (element is Slider slider)
            {
                slider.RegisterValueChangedCallback(e => callback(e.newValue));

                if (callbackPointerOut != null)
                    slider.RegisterCallback<PointerOutEvent>(_ => callbackPointerOut());
            }
            else if (element is TextField textField)
            {
                textField.RegisterValueChangedCallback(e => 
                {
                    if (float.TryParse(e.newValue, out var value))
                        callback(value);
                });
            }
        }
        
        // UI Input handling.
        private bool HandleUpdateInput()
        {
            // _isShiftHeld = Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed;

            if (CurrentPlacementMode == InteractionMode.PlaceMotionJoint)
            {
                if (Keyboard.current.leftShiftKey.wasPressedThisFrame ||
                    Keyboard.current.rightShiftKey.wasPressedThisFrame)
                {
                    _isMotionJointPreciseMode = !_isMotionJointPreciseMode;
                    sideViewInput.SetMotionJointLooseInputMode(_isMotionJointPreciseMode);
                }
                
                if (_isMotionJointPreciseMode && sideViewInput.inputFieldInstance != null)
                    sideViewInput.inputFieldInstance.Q<FloatField>().value = (int)lastHoverWallMousePositionMm.Item2.x;
            }
            
            // _isMotionJointPreciseMode = CurrentPlacementMode == InteractionMode.PlaceMotionJoint;// && _isShiftHeld;

            var allowSnapIndication = HandleMouseInteraction();
            
            if (Keyboard.current.digit1Key.wasPressedThisFrame)
                SetInteractionMode(InteractionMode.PlaceMotionJoint);
            else if (Keyboard.current.digit2Key.wasPressedThisFrame)
                SetInteractionMode(InteractionMode.PlaceRectangularCutout);
            else if (Keyboard.current.digit3Key.wasPressedThisFrame)
                SetInteractionMode(InteractionMode.PlacePitchCutout);
            else if (Keyboard.current.digit4Key.wasPressedThisFrame)
                SetInteractionMode(InteractionMode.PlaceHorizontalGridLine);
            else if (Keyboard.current.digit5Key.wasPressedThisFrame)
                SetInteractionMode(InteractionMode.PlaceVerticalGridLine);
            else if (Keyboard.current.escapeKey.wasPressedThisFrame)
                SetInteractionMode(InteractionMode.None);

            if (Mouse.current.leftButton.wasPressedThisFrame)
                HandleMouseClick();
            
#if UNITY_EDITOR
            if (Keyboard.current.leftAltKey.isPressed && Keyboard.current.leftCtrlKey.isPressed && Keyboard.current.sKey.wasPressedThisFrame)
                ribbonView.OnSaveProjectClick(null);
#else
            if (Keyboard.current.leftCtrlKey.isPressed && Keyboard.current.sKey.wasPressedThisFrame)
                ribbonView.OnSaveProjectClick(null);
#endif

            return allowSnapIndication;
        }

        #region Wall Element Checks for parameters validity on creation or updation.
        
        /// <summary>
        /// Validates if wall dimension changes are allowed based on existing motion joints and rect cutouts.
        /// </summary>
        /// <returns>Tuple of (isValid, conflictingMotionJointIndex, conflictingCutoutIndex). Indices are -1 if no conflict.</returns>
        internal static (bool isValid, int conflictingMotionJointIndex, int conflictingCutoutIndex) IsWallDimensionChangeValid(
            UnityWallFacade wall, 
            float newWallLengthMm, 
            float newWallHeightMm)
        {
            // Check wall length reduction
            if (newWallLengthMm < wall.WallData.lengthMm)
            {
                var minDistanceFromEnd = MainProgram.MainParameters.DoubleBrickLengthMm;
        
                // Check all motion joints are far enough from new end
                for (var i = 0; i < wall.WallData.motionJoints.Count; i++)
                {
                    // print($"11 Check motion joints x: joint {i} x pos: {wall.WallData.motionJoints[i].xPositionMm}, new wall length based max x: {newWallLengthMm - minDistanceFromEnd}");
                    if (wall.WallData.motionJoints[i].xPositionMm > newWallLengthMm - minDistanceFromEnd)
                        return (false, i, -1);
                }
        
                // Check all rect cutouts' bottom-right X are far enough from new end
                for (var i = 0; i < wall.WallData.rectCutouts.Count; i++)
                {
                    // print($"22 Check cutouts x: cutout {i} x pos: {wall.WallData.rectCutouts[i].finalBottomRightPosMm.x}, new wall length based max x: {newWallLengthMm - minDistanceFromEnd}");
                    if (wall.WallData.rectCutouts[i].finalBottomRightPosMm.x > newWallLengthMm - minDistanceFromEnd)
                        return (false, -1, i);
                }
            }
    
            // Check wall height reduction
            if (newWallHeightMm < MainProgram.MainParameters.wallHeightMm)
            {
                // Check all rect cutouts' top edges don't exceed new height
                for (var i = 0; i < wall.WallData.rectCutouts.Count; i++)
                {
                    // print($"22 Check cutouts y: cutout {i} y pos: {wall.WallData.rectCutouts[i].TopEdgeYMm}, new wall length based max y: {newWallHeightMm}");
                    if (wall.WallData.rectCutouts[i].TopEdgeYMm > newWallHeightMm)
                        return (false, -1, i);
                }
            }
    
            return (true, -1, -1);
        }
        
        internal static WallElementPlacementValidityState IsWallObjectPlacementInAnyIgnoreZone(UnityWallFacade wall,
            Vector2 checkWorldPosMm, MotionJoint updatingMotionJoint = default, RectCutout updatingRectCutout = default,
            InteractionMode placementMode = default)
        {
            var (validityState, checkPosWallRelativeMm, doubleBrickLength) 
                = IsWallObjectPlacementOutsideWallBounds(wall, checkWorldPosMm, placementMode);

            // Check with existing motion joints.
            if (wall.WallData.motionJoints.Any(m => IsMotionJointTooCloseToAnother(m, updatingMotionJoint, checkPosWallRelativeMm, doubleBrickLength)))
            {
                validityState.IsTooCloseToMotionJointWithIndex = new WallElementPlacementValidityAndData(true,
                    wall.WallData.motionJoints.IndexOf(wall.WallData.motionJoints
                        .First(m => IsMotionJointTooCloseToAnother(m, updatingMotionJoint, checkPosWallRelativeMm, doubleBrickLength))));
                
                // if (updatingMotionJoint.thicknessMm > 1)
                // {
                //     var firstClosestMotionJoint = wall.WallData.motionJoints
                //         .First(m => IsMotionJointTooCloseToAnother(m, updatingMotionJoint, checkPosWallRelativeMm,
                //             doubleBrickLength));
                //     
                //     print($"updatingMotionJoint req size: {updatingMotionJoint.xPositionMm}," +
                //           $" firstClosestMotionJoint req size: {firstClosestMotionJoint.xPositionMm}");
                // }
            }
            
            // Check with existing rectangular cutouts but only for horizontal positions.
            if (placementMode == InteractionMode.PlaceMotionJoint)
            {
                // For motion joints: only check horizontal distance, ignore vertical position
                foreach (var cutout in wall.WallData.rectCutouts)
                {
                    var distanceToLeftEdge = Mathf.Abs(checkPosWallRelativeMm.x - cutout.LeftEdgeXMm);
                    var distanceToRightEdge = Mathf.Abs(checkPosWallRelativeMm.x - cutout.finalBottomRightPosMm.x);
            
                    if (distanceToLeftEdge < doubleBrickLength || distanceToRightEdge < doubleBrickLength)
                    {
                        var direction = distanceToLeftEdge < distanceToRightEdge ? GeneralDirection.Left : GeneralDirection.Right;
                        validityState.IsTooCloseToRectCutoutEdgeWithIndex = new WallElementPlacementValidityAndData(true,
                            wall.WallData.rectCutouts.IndexOf(cutout), direction);
                        break;
                    }
                }
            }
            // Check with existing rectangular cutouts for both horizontal and vertical ranges.
            else if (placementMode == InteractionMode.PlaceRectangularCutout)
            {
                if (wall.WallData.rectCutouts.Any(c => IsRectCutoutTooCloseToAnother(c, updatingRectCutout, checkPosWallRelativeMm, doubleBrickLength).Item1))
                {
                    GeneralDirection firstClosestRectCutoutClosestEdgeDirection = default;
                
                    var firstClosestRectCutout = wall.WallData.rectCutouts.First(c =>
                    {
                        var result = IsRectCutoutTooCloseToAnother(c, updatingRectCutout, checkPosWallRelativeMm, doubleBrickLength);
                        firstClosestRectCutoutClosestEdgeDirection = result.Item2;
                        return result.Item1;
                    });
                
                    validityState.IsTooCloseToRectCutoutEdgeWithIndex = new WallElementPlacementValidityAndData(true,
                        wall.WallData.rectCutouts.IndexOf(firstClosestRectCutout), firstClosestRectCutoutClosestEdgeDirection);

                    // if (updatingRectCutout.userReqSizeMm.x > 10)
                    // {
                    //     print($"updatingRectCutout req size: {updatingRectCutout.userReqSizeMm}, updatingRectCutout req pos: {updatingRectCutout.userReqBottomRightPosMm}," +
                    //           $" firstClosestRectCutout req size: {firstClosestRectCutout.userReqSizeMm}, firstClosestRectCutout req pos: {firstClosestRectCutout.userReqBottomRightPosMm}");
                    // }
                }
            }
            
            // print($"isOutsideWallBoundsCheck: {isOutsideWallBoundsCheck}, checkPosWallRelativeMm: {checkPosWallRelativeMm}, doubleBrickLength: {doubleBrickLength}" +
            //       $", checkPosMm: {checkWorldPosMm}, motion joints fighting: {wall.WallData.motionJoints.Any(m => !m.Equals(updatingMotionJoint) && Math.Abs(checkPosWallRelativeMm.x - m.xPositionMm) < doubleBrickLength)}," +
            //       $"cutouts fighting: {wall.WallData.rectCutouts.Any(c => !c.Equals(updatingRectCutout) && checkPosWallRelativeMm.x > c.finalBottomRightPosMm.x - c.finalClampedSizeMm.x - doubleBrickLength && checkPosWallRelativeMm.x < c.finalBottomRightPosMm.x + doubleBrickLength && checkPosWallRelativeMm.y > c.finalBottomRightPosMm.y - MainProgram.MainParameters.brickHeightMm && checkPosWallRelativeMm.y < c.finalBottomRightPosMm.y + c.finalClampedSizeMm.y + doubleBrickLength)}");

            return validityState;
        }

        private static bool IsMotionJointTooCloseToAnother(MotionJoint inputJoint, MotionJoint updatingMotionJoint, Vector2 checkPosWallRelativeMm, float doubleBrickLength) =>
            !inputJoint.Equals(updatingMotionJoint) && Math.Abs(checkPosWallRelativeMm.x - inputJoint.xPositionMm) < doubleBrickLength;

        private static (bool, GeneralDirection) IsRectCutoutTooCloseToAnother(RectCutout inputRectCutout, RectCutout updatingRectCutout,
            Vector2 checkPosWallRelativeMm, float doubleBrickLength)
        {
            var isNotTheSameRectCutout = !inputRectCutout.Equals(updatingRectCutout);
            
            var isPointInsideOtherCutoutsHorizontalRange =
                checkPosWallRelativeMm.x > inputRectCutout.LeftEdgeXMm - doubleBrickLength
                && checkPosWallRelativeMm.x < inputRectCutout.finalBottomRightPosMm.x + doubleBrickLength;

            var isPointInsideOtherCutoutsVerticalRange =
                checkPosWallRelativeMm.y > inputRectCutout.finalBottomRightPosMm.y - MainProgram.MainParameters.brickHeightMm
                && checkPosWallRelativeMm.y < inputRectCutout.TopEdgeYMm + MainProgram.MainParameters.brickHeightMm + MainProgram.MainParameters.mortarThicknessMm;
            

            // Check whether the input check point x pos is closer than two stretches from the left (west) edge of the other rect cutout,
            // and y position is within the rect cutout's height range + 1 brick height on both top and bottom.
            var isTooCloseToLeftEdge = isNotTheSameRectCutout && Mathf.Abs(checkPosWallRelativeMm.x - inputRectCutout.LeftEdgeXMm) < doubleBrickLength
                                       && isPointInsideOtherCutoutsVerticalRange;
            
            // Check whether the input check point x pos is closer than two stretches from the right (east) edge of the other rect cutout,
            // and y position is within the rect cutout's height range + 1 brick height on both top and bottom.
            var isTooCloseToRightEdge = isNotTheSameRectCutout && Mathf.Abs(checkPosWallRelativeMm.x - inputRectCutout.finalBottomRightPosMm.x) < doubleBrickLength
                                                              && isPointInsideOtherCutoutsVerticalRange;
            
            // Check whether the input check point y pos is closer than a single row brick height from top (north) edge of the other rect cutout,
            // and x position is within the rect cutout's width range + 2 stretches on both left and right sides.
            var isTooCloseToTopEdge = isNotTheSameRectCutout && Mathf.Abs(checkPosWallRelativeMm.y - inputRectCutout.TopEdgeYMm) < MainProgram.MainParameters.brickHeightMm
                                                              && isPointInsideOtherCutoutsHorizontalRange;
            
            // Check whether the input check point y pos is closer than a single row brick height from bottom (south) edge of the other rect cutout,
            // and x position is within the rect cutout's width range + 2 stretches on both left and right sides.
            var isTooCloseToBottomEdge = isNotTheSameRectCutout && Mathf.Abs(checkPosWallRelativeMm.y - inputRectCutout.finalBottomRightPosMm.y) < MainProgram.MainParameters.brickHeightMm
                                                             && isPointInsideOtherCutoutsHorizontalRange;

            if (isTooCloseToLeftEdge)
                return (true, GeneralDirection.Left);
            if (isTooCloseToRightEdge)
                return (true, GeneralDirection.Right);
            if (isTooCloseToTopEdge)
                return (true, GeneralDirection.Top);
            if (isTooCloseToBottomEdge)
                return (true, GeneralDirection.Bottom);
            
            return (false, default);
        }

        internal static (WallElementPlacementValidityState, Vector2, float)
            IsWallObjectPlacementOutsideWallBounds(UnityWallFacade wall,
                Vector2 checkWorldPosMm, InteractionMode placementMode = InteractionMode.None)
        {
            WallElementPlacementValidityState validityState = default;
            
            var wallLengthClosestGridLengthMm = BrickWallFacadeManager.GetWallClosestGridLength(wall, checkWorldPosMm,
                out var checkPosWallRelativeMm, out var doubleBrickLength);
            
            var wallDifferenceFromClosestGridLengthMm = wall.WallData.lengthMm - wallLengthClosestGridLengthMm;

            validityState.WallIndex = Instance._wallFacadeManager.Walls.IndexOf(wall);
            
            // Different bounds checking for motion joints vs rect cutouts
            if (placementMode == InteractionMode.PlaceRectangularCutout)
            {
                // Rect cutouts: can be placed from x=0 to x=wallLength with no buffer
                validityState.IsOutsideWallStartZoneForWallIndex = new WallElementPlacementValidityAndData(
                    checkPosWallRelativeMm.x < doubleBrickLength, validityState.WallIndex);
        
                validityState.IsOutsideWallEndZoneForWallIndex = new WallElementPlacementValidityAndData(
                    checkPosWallRelativeMm.x > wall.WallData.lengthMm
                    + wallDifferenceFromClosestGridLengthMm - doubleBrickLength, validityState.WallIndex);
        
                // Vertical bounds: minimum one brick row height, maximum wall height
                var minHeightMm = MainProgram.MainParameters.brickHeightMm + MainProgram.MainParameters.mortarThicknessMm;
                validityState.IsOutsideWallStartZoneForWallIndex = new WallElementPlacementValidityAndData(
                    validityState.IsOutsideWallStartZoneForWallIndex.IsInvalid || checkPosWallRelativeMm.y < minHeightMm, 
                    validityState.WallIndex);
            }
            else if (placementMode == InteractionMode.PlaceMotionJoint)
            {
                // Motion joints and other elements: use standard buffer (doubleBrickLength)
                validityState.IsOutsideWallStartZoneForWallIndex = new WallElementPlacementValidityAndData(
                    checkPosWallRelativeMm.x < doubleBrickLength, validityState.WallIndex);
        
                validityState.IsOutsideWallEndZoneForWallIndex = new WallElementPlacementValidityAndData(
                    checkPosWallRelativeMm.x >
                    wall.WallData.lengthMm + wallDifferenceFromClosestGridLengthMm - doubleBrickLength, validityState.WallIndex);
            }
            else if (placementMode == InteractionMode.PlaceHorizontalGridLine)
            {
                // For horizontal grid lines, check only the Y position to be between wall Y 0 and height.
                validityState.IsOutsideWallStartZoneForWallIndex = new WallElementPlacementValidityAndData(
                    checkPosWallRelativeMm.y < 0, validityState.WallIndex);
        
                validityState.IsOutsideWallEndZoneForWallIndex = new WallElementPlacementValidityAndData(
                    checkPosWallRelativeMm.y > MainProgram.MainParameters.wallHeightMm, validityState.WallIndex);
            }
            else if (placementMode == InteractionMode.PlaceVerticalGridLine)
            {
                // For vertical grid lines, check only the X position to be between wall start X 0 and length.
                validityState.IsOutsideWallStartZoneForWallIndex = new WallElementPlacementValidityAndData(
                    checkPosWallRelativeMm.x < 0, validityState.WallIndex);
        
                validityState.IsOutsideWallEndZoneForWallIndex = new WallElementPlacementValidityAndData(
                    checkPosWallRelativeMm.x > wall.WallData.lengthMm, validityState.WallIndex);
            }
            
            return (validityState, checkPosWallRelativeMm, doubleBrickLength);
        }
        
        // Vertical clamping for cutouts
        internal static float ClampRectCutoutHeightToBrickRows(float requestedHeightMm)
        {
            var brickUnitHeightMm = MainProgram.MainParameters.brickHeightMm + MainProgram.MainParameters.mortarThicknessMm;
            var numberOfRows = Mathf.RoundToInt(requestedHeightMm / brickUnitHeightMm);

            if (numberOfRows < 1) numberOfRows = 1;

            var clampedHeightMm = numberOfRows * brickUnitHeightMm;// - _brickWallManager.mortarThicknessMm;

            // Debug.Log(
            //     $"Cutout height clamped: Requested {requestedHeight:F1}mm → Clamped {clampedHeight:F1}mm ({numberOfRows} rows)");

            return clampedHeightMm;
        }
        
        #endregion Wall Element Checks for parameters validity on creation or updation.

        internal bool HandleMouseInteraction()
        {
            if (ActiveHoveredWall) ClearNewPlacementHoveredData();
            else return false;
            
            _currentIndicatorType = PositionIndicatorType.None;

            if (ActiveHoveredWall && lastHoverWallMousePositionMm.Item1)
            {
                var mousePositionWallRelativeMm = new Vector2(
                    lastHoverWallMousePositionMm.Item2.x - ActiveHoveredWall.transform.position.x * 1000f,
                    lastHoverWallMousePositionMm.Item2.y
                );
                
                // print($"Next Closest Grid Length N Value: {nextClosestGridLengthNValue}," +
                //       $"Wall Length N Value Int Min: {wallLengthNValueInt}," +
                //       $"Wall Length N Value Float Mid: {wallLengthNValueFloatMid}," +
                //       $"Wall Length N Value Int Max: {wallLengthNValueIntMax}," +
                //       $"Closest Grid Length: {wallLengthClosestGridLength}," +
                //       $" Wall Difference From Closest Grid Length: {wallDifferenceFromClosestGridLength}");
                
                // Ignore zones check.
                var isInIgnoreZone = true;
                
                if (CurrentPlacementMode is InteractionMode.PlaceMotionJoint
                        or InteractionMode.PlaceHorizontalGridLine or InteractionMode.PlaceVerticalGridLine)
                {
                    isInIgnoreZone = IsWallObjectPlacementInAnyIgnoreZone(ActiveHoveredWall,
                        lastHoverWallMousePositionMm.Item2, 
                        default, default, CurrentPlacementMode)
                        .IsAnyInvalidState;
                }
                else if (CurrentPlacementMode is InteractionMode.PlaceRectangularCutout)
                {
                    var activeWallPosMm = new float2(ActiveHoveredWall.transform.position.x * 1000f, 0);
                    
                    var newCutoutSizeMm = MainProgram.MainParameters.newRectCutoutSizeMm;
                    
                    var testNewClampedBottomRightPosMm =
                        MortarPatternCalculator.GetRectCutoutNearestStartOrHalfBrickPosition(
                            new float2(lastHoverWallMousePositionMm.Item2.x - activeWallPosMm.x, lastHoverWallMousePositionMm.Item2.y),
                            ActiveHoveredWall.allRowBrickDataSets);

                    testNewClampedBottomRightPosMm += activeWallPosMm;
                    
                    // print($"_lastHoverWallMousePositionMm: {_lastHoverWallMousePositionMm.Item2}");
                    // print($"testNewClampedBottomRightPosMm: {testNewClampedBottomRightPosMm}");
                    // print($"ActiveHoveredWall index: {_wallFacadeManager.Walls.IndexOf(ActiveHoveredWall)}");

                    if (testNewClampedBottomRightPosMm.HasValue)
                    {
                        var testNewClampedYSizeMm = ClampRectCutoutHeightToBrickRows(newCutoutSizeMm.y);
                    
                        var validityStateBottomLeft = IsWallObjectPlacementInAnyIgnoreZone(ActiveHoveredWall,
                            new float2(testNewClampedBottomRightPosMm.Value.x - newCutoutSizeMm.x,
                                testNewClampedBottomRightPosMm.Value.y),
                            default, default, InteractionMode.PlaceRectangularCutout);
        
                        var validityStateBottomRight = IsWallObjectPlacementInAnyIgnoreZone(ActiveHoveredWall,
                            testNewClampedBottomRightPosMm.Value,
                            default, default, InteractionMode.PlaceRectangularCutout);
        
                        var validityStateTopLeft= IsWallObjectPlacementInAnyIgnoreZone(ActiveHoveredWall,
                            new float2(testNewClampedBottomRightPosMm.Value.x - newCutoutSizeMm.x,
                                testNewClampedBottomRightPosMm.Value.y + testNewClampedYSizeMm)
                            , default, default, InteractionMode.PlaceRectangularCutout);
        
                        var validityStateTopRight = IsWallObjectPlacementInAnyIgnoreZone(ActiveHoveredWall,
                            new float2(testNewClampedBottomRightPosMm.Value.x,
                                testNewClampedBottomRightPosMm.Value.y + testNewClampedYSizeMm),
                            default, default, InteractionMode.PlaceRectangularCutout);
                        
                        // print($"bl: {new float2(testNewClampedBottomRightPosMm.Value.x - newCutoutSizeMm.x, testNewClampedBottomRightPosMm.Value.y)}" +
                        //       $", br: {testNewClampedBottomRightPosMm.Value}," +
                        //       $" tl: {new float2(testNewClampedBottomRightPosMm.Value.x - newCutoutSizeMm.x, testNewClampedBottomRightPosMm.Value.y + testNewClampedYSizeMm)}," +
                        //       $"tr: {new float2(testNewClampedBottomRightPosMm.Value.x, testNewClampedBottomRightPosMm.Value.y + testNewClampedYSizeMm)}");

                        isInIgnoreZone = validityStateBottomLeft.IsAnyInvalidState
                                         || validityStateBottomRight.IsAnyInvalidState
                                         || validityStateTopLeft.IsAnyInvalidState
                                         || validityStateTopRight.IsAnyInvalidState;
                    }
                }
                
                // If we are clicking over the inspector or project settings dialog, return.
                if (ProjectSettingsView.IsVisible || HierarchyInspectorView.IsHoveringInspector || !sideView.enabled) 
                    isInIgnoreZone = true;
                
                // // If we are clicking over a cutout, select it.
                // if (_lastHoveredOnCutout != null)
                // {
                //     InspectorViewUI.SelectCutoutByUuidGlobal(_lastHoveredOnCutout.cutOut.uuid);
                //     isInIgnoreZone = true;
                // }
                //
                // // If we are clicking over a motion joint, select it.
                // if (_lastHoveredOnMotionJoint != null)
                // {
                //     InspectorViewUI.SelectMotionJointByUuidGlobal(_lastHoveredOnMotionJoint.motionJoint.uuid);
                //     isInIgnoreZone = true;
                // }

                switch (CurrentPlacementMode)
                {
                    case InteractionMode.PlaceRectangularCutout:
                        if (!isInIgnoreZone)
                        {
                            HandleRectCutoutModeInteraction(mousePositionWallRelativeMm);
                            OnNewRectCutoutCrosshairVisibilityUpdate(true);
                            return true;
                        }
                        
                        OnNewRectCutoutCrosshairVisibilityUpdate(false);

                        ClearNewPlacementHoveredData();
                        return false;
                    
                    case InteractionMode.PlacePitchCutout:
                        HandlePitchCutoutModeInteraction(mousePositionWallRelativeMm);
                        OnNewPitchCutoutCrosshairVisibilityUpdate(true);
                        
                        ClearNewPlacementHoveredData();
                        return true;

                    case InteractionMode.PlaceMotionJoint:
                        if (!isInIgnoreZone)
                        {
                            HandleMotionJointModeInteraction(mousePositionWallRelativeMm);
                            return true;
                        }

                        ClearNewPlacementHoveredData();
                        return false;
                    
                    case InteractionMode.PlaceHorizontalGridLine:
                    case InteractionMode.PlaceVerticalGridLine:
                        HandleReferenceGridLineModeInteraction(mousePositionWallRelativeMm,
                            CurrentPlacementMode == InteractionMode.PlaceHorizontalGridLine);

                        ActiveHoveredWall.HoveredMotionJointSnapData = null;
                        ActiveHoveredWall.HoveredHalfBrickPosition = null;
                        return true;

                    case InteractionMode.None:
                    default:
                        ActiveHoveredWall.HighlightedBrickId = -1;

                        ClearNewPlacementHoveredData();
                        break;
                }
            }
            else if (ActiveHoveredWall && !lastHoverWallMousePositionMm.Item1)
                ActiveHoveredWall.HighlightedBrickId = -1;

            return false;
        }
        
        private void ClearNewPlacementHoveredData()
        {
            ActiveHoveredWall.HoveredReferenceGridLineData = null;
            ActiveHoveredWall.HoveredMotionJointSnapData = null;
            ActiveHoveredWall.HoveredHalfBrickPosition = null;
        }

        private void HandleRectCutoutModeInteraction(Vector2 mousePositionMm)
        {
            if (!ActiveHoveredWall) return;
            
            ActiveHoveredWall.HoveredHalfBrickPosition = MortarPatternCalculator.GetRectCutoutNearestStartOrHalfBrickPosition(mousePositionMm, ActiveHoveredWall.allRowBrickDataSets);

            if (ActiveHoveredWall.HoveredHalfBrickPosition.HasValue)
            {
                _currentIndicatorType = PositionIndicatorType.SnappedHalfBrick;
                ActiveHoveredWall.UpdateShaderBrickHighlight(ActiveHoveredWall.HoveredHalfBrickPosition.Value);
            }
        }
        
        private void HandlePitchCutoutModeInteraction(Vector2 mousePositionMm)
        {
            if (!ActiveHoveredWall) return;

            _currentIndicatorType = PositionIndicatorType.PitchCutoutTriangle;
            
            ActiveHoveredWall.HoveredLoosePosition = mousePositionMm;
            ActiveHoveredWall.UpdateShaderBrickHighlight(ActiveHoveredWall.HoveredLoosePosition.Value);
        }

        private void HandleMotionJointModeInteraction(Vector2 mousePositionMm)
        {
            if (!ActiveHoveredWall) return;
            
            ActiveHoveredWall.HoveredMotionJointSnapData = ActiveHoveredWall.GetNearestMotionJointSnapData(mousePositionMm, _isMotionJointPreciseMode); // Use joint-specific snapping
            if (ActiveHoveredWall.HoveredMotionJointSnapData.HasValue)
            {
                var currentData = ActiveHoveredWall.HoveredMotionJointSnapData.Value;
                var widthOffset = ActiveHoveredWall.GetMotionJointSnapGuideLineWidthMm(mousePositionMm.x, _isMotionJointPreciseMode) / 2f;
                currentData.NearestXPositionMm += widthOffset; // Adjust to joint-specific width
                ActiveHoveredWall.HoveredMotionJointSnapData = currentData;
                    
                _currentIndicatorType = _isMotionJointPreciseMode ? PositionIndicatorType.PreciseJointLine : PositionIndicatorType.SnappedJointLine;
            }
        }
        
        private void HandleReferenceGridLineModeInteraction(Vector2 mousePositionMm, bool isHorizontal)
        {
            if (!ActiveHoveredWall) return;
            
            _currentIndicatorType = PositionIndicatorType.ReferenceGridLine;
            
            // Precise position remains unchanged - no snapping
            if (mousePositionMm.x >= 0 && mousePositionMm.x <= ActiveHoveredWall.WallData.lengthMm &&
                mousePositionMm.y >= 0 && mousePositionMm.y <= MainProgram.MainParameters.wallHeightMm)
            {
                // print($"wall:{gameObject.name}, pos: {position}");
                ActiveHoveredWall.HoveredReferenceGridLineData = new NewReferenceGridLineData
                {
                    IsHorizontal = isHorizontal,
                    PositionMm = new Vector2(mousePositionMm.x, mousePositionMm.y)
                };
            }
            else ActiveHoveredWall.HoveredReferenceGridLineData = null;
        }
        
        internal void HandleMouseClick()
        {
            if (!ActiveHoveredWall) return;
            
            Vector2? clickPosition = null;

            switch (CurrentPlacementMode)
            {
                case InteractionMode.PlaceRectangularCutout when ActiveHoveredWall.HoveredHalfBrickPosition.HasValue:
                    clickPosition = ActiveHoveredWall.HoveredHalfBrickPosition.Value;
                    break;
                case InteractionMode.PlacePitchCutout when ActiveHoveredWall.HoveredLoosePosition.HasValue:
                    clickPosition = ActiveHoveredWall.HoveredLoosePosition.Value;
                    break;
                case InteractionMode.PlaceMotionJoint when ActiveHoveredWall.HoveredMotionJointSnapData.HasValue:
                    clickPosition = new Vector2(Mathf.RoundToInt(ActiveHoveredWall.HoveredMotionJointSnapData.Value.NearestXPositionMm), MainProgram.MainParameters.wallHeightMm / 2f);
                    break;
                case InteractionMode.PlaceHorizontalGridLine when ActiveHoveredWall.HoveredReferenceGridLineData.HasValue:
                case InteractionMode.PlaceVerticalGridLine when ActiveHoveredWall.HoveredReferenceGridLineData.HasValue:
                    clickPosition = ActiveHoveredWall.HoveredReferenceGridLineData.Value.PositionMm;
                    break;
                default:
                {
                    if (ActiveHoveredWall.HoveredMotionJointSnapData.HasValue)
                        clickPosition = new Vector2(Mathf.RoundToInt(ActiveHoveredWall.HoveredMotionJointSnapData.Value.NearestXPositionMm), MainProgram.MainParameters.wallHeightMm / 2f);
                    break;
                }
            }

            if (!clickPosition.HasValue) 
                return;

            if (sideViewInput.IsMouseOverUI())
                return;

            if (CurrentPlacementMode == InteractionMode.PlaceRectangularCutout)
                ActiveHoveredWall.CreateRectCutout(clickPosition.Value, MainProgram.MainParameters.newRectCutoutSizeMm);
            else if (CurrentPlacementMode == InteractionMode.PlaceMotionJoint)
                ActiveHoveredWall.CreateMotionJoint(clickPosition.Value, _isMotionJointPreciseMode);
            else if (CurrentPlacementMode == InteractionMode.PlacePitchCutout)
            {
                var sideString = NewPitchCutoutIsLeftSideDirection ? LocalizationData.left : LocalizationData.right;
                
                if (NewPitchCutoutIsLeftSideDirection)
                {
                    if (!ActiveHoveredWall.WallData.leftPitchCutout.isPlaced)
                    {
                        CalculatePitchCutoutParametersFromPreview();
                        ActiveHoveredWall.CreatePitchCutout(true,
                            NewPitchCutoutDegrees, NewPitchCutoutLevelHeightMm,
                            NewPitchCutoutCenterOffsetMm);
                    }
                    else
                    {
                        User32.MessageBox(string.Format(LocalizationData.pitchCutoutAlreadyExistsOnThisSide, sideString),
                            LocalizationData.newPitchCutout);
                    }
                }
                else
                {
                    if (!ActiveHoveredWall.WallData.rightPitchCutout.isPlaced)
                    {
                        CalculatePitchCutoutParametersFromPreview();
                        ActiveHoveredWall.CreatePitchCutout(false,
                            NewPitchCutoutDegrees, NewPitchCutoutLevelHeightMm,
                            NewPitchCutoutCenterOffsetMm);
                    }
                    else
                    {
                        User32.MessageBox(string.Format(LocalizationData.pitchCutoutAlreadyExistsOnThisSide, sideString),
                            LocalizationData.newPitchCutout);
                    }
                }
            }
            else if (CurrentPlacementMode is InteractionMode.PlaceHorizontalGridLine or InteractionMode.PlaceVerticalGridLine)
                ActiveHoveredWall.CreateReferenceGridLine();
        }

        internal void SetInteractionMode(InteractionMode mode)
        {
            CurrentPlacementMode = mode;
            
            HierarchyInspectorView.ClearInspectorEmptyGlobal();
            
            sideViewInput.SetRectCutoutMode(mode == InteractionMode.PlaceRectangularCutout);
            sideViewInput.SetPitchCutoutMode(mode == InteractionMode.PlacePitchCutout);
            sideViewInput.SetMotionJointMode(mode == InteractionMode.PlaceMotionJoint);
            sideViewInput.SetHorizontalReferenceGridLineMode(mode == InteractionMode.PlaceHorizontalGridLine);
            sideViewInput.SetVerticalReferenceGridLineMode(mode == InteractionMode.PlaceVerticalGridLine);
            
            OnNewRectCutoutCrosshairVisibilityUpdate(mode == InteractionMode.PlaceRectangularCutout);
            OnNewPitchCutoutCrosshairVisibilityUpdate(mode == InteractionMode.PlacePitchCutout);

            switch (mode)
            {
                case InteractionMode.PlaceRectangularCutout:
                case InteractionMode.PlacePitchCutout:
                    HierarchyInspectorView.AddNewObjectInspectorGlobal(mode);
                    break;
                case InteractionMode.PlaceMotionJoint:
                case InteractionMode.PlaceHorizontalGridLine:
                case InteractionMode.PlaceVerticalGridLine:
                case InteractionMode.None:
                default:
                    break;
            }
            
            HierarchyInspectorView.RefreshInspectorGlobal();
            
            hierarchyInspectorView.UpdateHierarchyViewAndRefresh();

            sideViewInput.RemoveMotionJointLooseInputField();

            _isMotionJointPreciseMode = false;
        }

        private void UpdateVisualIndicators(bool allowSnapIndication)
        {
            if (!ActiveHoveredWall) return;
            
            if (!allowSnapIndication)
            {
                _snapIndicator.enabled = false;
                return;
            }

            switch (_currentIndicatorType)
            {
                case PositionIndicatorType.SnappedBrickCorner:
                case PositionIndicatorType.SnappedHalfBrick:
                    if (ActiveHoveredWall.HoveredHalfBrickPosition != null)
                        ShowRectCutoutIndicator(ActiveHoveredWall.HoveredHalfBrickPosition.Value);
                    break;

                case PositionIndicatorType.PreciseJointLine:
                case PositionIndicatorType.SnappedJointLine:
                    if (ActiveHoveredWall.HoveredMotionJointSnapData.HasValue)
                        ShowMotionJointLineIndicator(ActiveHoveredWall.HoveredMotionJointSnapData.Value.NearestXPositionMm);
                    break;
                case PositionIndicatorType.PitchCutoutTriangle:
                    if (ActiveHoveredWall.HoveredLoosePosition != null)
                        ShowPitchCutoutIndicator(ActiveHoveredWall.HoveredLoosePosition.Value);
                    break;
                case PositionIndicatorType.ReferenceGridLine:
                    if (ActiveHoveredWall.HoveredReferenceGridLineData.HasValue)
                        ShowReferenceGridLineIndicator(ActiveHoveredWall.HoveredReferenceGridLineData.Value);
                    break;

                default:
                    _snapIndicator.enabled = false;
                    break;
            }
        }

        private void ShowRectCutoutIndicator(Vector2 position)
        {
            var widthMeters = MainProgram.MainParameters.newRectCutoutSizeMm.x / 1000f;
            var heightRoundedMeters = ClampRectCutoutHeightToBrickRows(MainProgram.MainParameters.newRectCutoutSizeMm.y) / 1000f;
            
            _snapIndicator.enabled = true;
            _snapIndicator.startColor = _snapIndicator.endColor = MainProgram.GlobalColors.objectSnapPlacementGuideIndicatorColor;
            _snapIndicator.startWidth = _snapIndicator.endWidth = snapIndicatorWidthMeters;
            _snapIndicator.numCornerVertices = 0;
            _snapIndicator.positionCount = 4;
            _snapIndicator.loop = true;
            
            // const float size = 0.03f;
            var worldPos = new Vector3(position.x / 1000f, 0.01f, position.y / 1000f) + new Vector3(ActiveHoveredWall.transform.position.x, 0, 0);

            OnNewRectCutoutCrosshairPositionUpdate(worldPos);

            _snapIndicator.SetPosition(0, worldPos + Vector3.left * widthMeters);
            _snapIndicator.SetPosition(1, _snapIndicator.GetPosition(0) + Vector3.forward * heightRoundedMeters);
            _snapIndicator.SetPosition(2, _snapIndicator.GetPosition(1) + Vector3.right * widthMeters);
            _snapIndicator.SetPosition(3, _snapIndicator.GetPosition(2) + Vector3.back * heightRoundedMeters);
        }
        
        private void CreateRectCutoutPlacementLines()
        {
            // Create cutout box placement lines.
            for (var i = 0; i < 4; i++)
            {
                var cutoutBoxLine = DrawLines.CreateLine
                (
                    new Vector3(rectCutoutCrosshair.position.x, 1f, 500f),
                    Vector3.back * 1000f,
                    Color.white,
                    12
                );
                cutoutBoxLine.layer = LayerMask.NameToLayer(StringConstants.SideViewLayerName);
                cutoutBoxLine.SetActive(false);
            
                rectCutoutPlacementIndicatorLines.Add(cutoutBoxLine);
            }
        }
        
        private void OnNewRectCutoutCrosshairVisibilityUpdate(bool activate) 
            => rectCutoutCrosshair.gameObject.SetActive(activate);

        private void OnNewRectCutoutCrosshairPositionUpdate(Vector3 worldPosition)
        {
            if (!rectCutoutCrosshair.gameObject.activeSelf)
                return;
        
            rectCutoutCrosshair.position = worldPosition;
        }
        
        private void OnNewPitchCutoutCrosshairVisibilityUpdate(bool activate) 
            => pitchCutoutCrosshair.gameObject.SetActive(activate);
        
        private void OnNewPitchCutoutCrosshairPositionUpdate(Vector3 worldPosition)
        {
            if (!pitchCutoutCrosshair.gameObject.activeSelf)
                return;
        
            pitchCutoutCrosshair.position = worldPosition;
            pitchCutoutCrosshair.localScale = new Vector3(NewPitchCutoutIsLeftSideDirection ? 1 : -1,
                pitchCutoutCrosshair.localScale.y, pitchCutoutCrosshair.localScale.z);
        }
        
        private void SetActiveWallControllerBasedOnMousePosition()
        {
            CurrentMouseWorldPosition = _mainCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            
            // If mouse moved less than a threshold squared distance, consider no movement.
            if (Vector3.SqrMagnitude(_lastCurrentMouseWorldPosition - CurrentMouseWorldPosition) < mouseMoveUpdateSquaredThreshold)
                return;

            _lastCurrentMouseWorldPosition = CurrentMouseWorldPosition;
            
            var mousePositionMm = new Vector2(CurrentMouseWorldPosition.x * 1000f, CurrentMouseWorldPosition.z * 1000f);
            
            foreach (var wall in _wallFacadeManager.Walls)
            {
                if (sideView.enabled)
                {
                    var wallPositionMm = wall.transform.position * 1000f;

                    if (mousePositionMm.x > wallPositionMm.x
                        && mousePositionMm.x < wallPositionMm.x + wall.WallData.lengthMm
                        && mousePositionMm.y > 0 && mousePositionMm.y < MainProgram.MainParameters.wallHeightMm)
                    {
                        // print($"Set wall: {walls.IndexOf(wall)} as active");
                        SetActiveFacadeViewWall(wall);

                        lastHoverWallMousePositionMm = new ValueTuple<UnityWallFacade, Vector2>(wall, mousePositionMm);
                        // print($"Set wall: {_lastHoverWallMousePositionMm.Item2} pos");
                        return;
                    }
                
                    // print($"Testing wall: {_wallControllers.IndexOf(wall)}," +
                    //       $" of length: {wall.wallLength}, start x in mm: {wallPositionMm.x}," +
                    //       $"end x in mm: {wallPositionMm.x + wall.wallLength}," +
                    //       $"mouse pos x in mm: {mousePositionMm.x}");
                }
                else
                {
                    var topLineRenderer = wall.TopViewDrawingLine.rend;
                    if (topLineRenderer != null)
                    {
                        Vector3 mouseWorldPos3D = new Vector3(mousePositionMm.x / 1000f, 1, mousePositionMm.y / 1000f);
        
                        if (topLineRenderer.bounds.Contains(mouseWorldPos3D))
                        {
                            CurrentTopFloorPlanLineHoveredOver = wall.TopViewDrawingLine;
                            // print($"Testing wall top line: {walls.IndexOf(wall)}," +
                            //       $" of length: {wall.WallData.lengthMm}" +
                            //       $"topLineRenderer.bounds: center {topLineRenderer.bounds.center} with size {topLineRenderer.bounds.size}," +
                            //       $"mouseWorldPos3D: {mouseWorldPos3D}");
                            return;
                        }
                        
                        // print($"Testing wall top line: {walls.IndexOf(wall)}," +
                        //       $" of length: {wall.wallData.lengthMm}" +
                        //       $"topLineRenderer.bounds: center {topLineRenderer.bounds.center} with size {topLineRenderer.bounds.size}," +
                        //       $"mouseWorldPos3D: {mouseWorldPos3D}");
                    }
                }
            }
            
            CurrentTopFloorPlanLineHoveredOver = null;
            
            lastHoverWallMousePositionMm = new ValueTuple<UnityWallFacade, Vector2>(null, mousePositionMm);
        }
        
        internal void SetActiveFacadeViewWall(UnityWallFacade wall)
        {
            // Set the active wall and update UI to reflect its properties
            ActiveHoveredWall = wall;
            
            // inspectorView.UpdateHierarchyViewAndRefresh();
            
            // Highlight the active wall visually
            // foreach (var controller in _wallControllers)
            // {
            //     // Visual highlight for active wall - could be implemented as:
            //     // - Change material property
            //     // - Add outline
            //     // - Change tint color
            //
            //     // For now just log which wall is active
            //     // if (controller == _activeWall)
            //     // {
            //     //     Debug.Log($"Wall {_wallControllers.IndexOf(controller) + 1} is now active");
            //     // }
            // }
        }
        
        private void ShowPitchCutoutIndicator(Vector2 position)
        {
            if (!ActiveHoveredWall) return;
            
            _snapIndicator.enabled = true;
            _snapIndicator.startColor = _snapIndicator.endColor = MainProgram.GlobalColors.objectSnapPlacementGuideIndicatorColor;
            _snapIndicator.startWidth = _snapIndicator.endWidth = snapIndicatorWidthMeters * 4;
            _snapIndicator.numCornerVertices = 4;
            _snapIndicator.positionCount = 3;
            _snapIndicator.loop = true;
            
            var worldPos = new Vector3(position.x / 1000f, 0.01f, position.y / 1000f) + new Vector3(ActiveHoveredWall.transform.position.x, 0, 0);
            OnNewPitchCutoutCrosshairPositionUpdate(worldPos);

            var wallOriginPosMeters = new Vector2(ActiveHoveredWall.transform.position.x, ActiveHoveredWall.transform.position.z);

            var halfWallLengthMm = ActiveHoveredWall.WallData.lengthMm / 2;
            NewPitchCutoutIsLeftSideDirection = position.x < halfWallLengthMm;

            var cornerXPosMeters = NewPitchCutoutIsLeftSideDirection ? wallOriginPosMeters.x : wallOriginPosMeters.x + ActiveHoveredWall.WallData.lengthMeters;

            var wallTopCornerPosMeters = new Vector2(cornerXPosMeters, MainProgram.MainParameters.wallHeightMm / 1000f);
            var wallTopPlaneCenterAnchorPosMeters = new Vector2(wallOriginPosMeters.x + ActiveHoveredWall.WallData.lengthMeters / 2f, MainProgram.MainParameters.wallHeightMm / 1000f);

            NewPitchCutoutCenterOffsetMm = Mathf.Clamp(NewPitchCutoutCenterOffsetMm, 0,
                halfWallLengthMm - (MainProgram.MainParameters.wholeBrickLengthMm + MainProgram.MainParameters.mortarThicknessMm));
            
            // Account for horizontal center offset.
            wallTopPlaneCenterAnchorPosMeters += new Vector2(NewPitchCutoutIsLeftSideDirection ?
                -NewPitchCutoutCenterOffsetMm / 1000f : NewPitchCutoutCenterOffsetMm / 1000f, 0);
            
            NewPitchCutoutDegrees = Mathf.Clamp(NewPitchCutoutDegrees,
                MainProgram.MainParameters.newPitchCutoutPitchAngleDegreeMinValue, MainProgram.MainParameters.newPitchCutoutPitchAngleDegreeMaxValue);

            var topPlaneLengthMeters = wallTopPlaneCenterAnchorPosMeters.x - wallOriginPosMeters.x;
            var pitchCutoutHeightMeters = (float)(topPlaneLengthMeters * Math.Tan(Mathf.Deg2Rad * NewPitchCutoutDegrees));
            var levelHeightMeters = Math.Clamp(MainProgram.MainParameters.wallHeightMm / 1000f - pitchCutoutHeightMeters,
                (MainProgram.MainParameters.brickHeightMm + MainProgram.MainParameters.mortarThicknessMm) * MainProgram.MainParameters.newPitchCutoutLevelHeightMinBricks / 1000f,
                MainProgram.MainParameters.wallHeightMm / 1000f);

            NewPitchCutoutLevelHeightMm = levelHeightMeters * 1000f;
            
            var bottomCornerMeters = new Vector2(cornerXPosMeters, levelHeightMeters);

            NewPitchCutoutWallLocalTopCornerMeters = new Vector2(wallTopCornerPosMeters.x, wallTopCornerPosMeters.y) - new Vector2(wallOriginPosMeters.x, 0);
            NewPitchCutoutWallLocalCenterAnchorPosMm = (new Vector2(wallTopPlaneCenterAnchorPosMeters.x, wallTopPlaneCenterAnchorPosMeters.y) - new Vector2(wallOriginPosMeters.x, 0)) * 1000f;
            NewPitchCutoutWallLocalLevelHeightMeters = bottomCornerMeters.y;
            
            _snapIndicator.SetPosition(0, new Vector3(wallTopCornerPosMeters.x, 0, wallTopCornerPosMeters.y));
            _snapIndicator.SetPosition(1, new Vector3(wallTopPlaneCenterAnchorPosMeters.x, 0, wallTopPlaneCenterAnchorPosMeters.y));
            _snapIndicator.SetPosition(2, new Vector3(bottomCornerMeters.x, 0, bottomCornerMeters.y));
            
            // print($"1 New pitch cutout: {NewPitchCutoutDegrees}, NewPitchCutoutCenterOffsetMm: {NewPitchCutoutCenterOffsetMm}, NewPitchCutoutLevelHeightMm: {NewPitchCutoutLevelHeightMm}");
        }
        
        private void CalculatePitchCutoutParametersFromPreview()
        {
            if (!ActiveHoveredWall) return;
            
            var wallOriginPosMeters = new Vector2(ActiveHoveredWall.transform.position.x, ActiveHoveredWall.transform.position.z);
            
            // 1. Level height is straightforward conversion
            NewPitchCutoutLevelHeightMm = NewPitchCutoutWallLocalLevelHeightMeters * 1000f;
            
            // 2. Calculate center offset from the local anchor position
            // Convert local position back to world space
            var wallTopPlaneCenterAnchorPosMeters = new Vector2(
                NewPitchCutoutWallLocalCenterAnchorPosMm.x / 1000f + wallOriginPosMeters.x,
                NewPitchCutoutWallLocalCenterAnchorPosMm.y / 1000f
            );
            
            // Get wall center position
            var wallCenterXMeters = wallOriginPosMeters.x + ActiveHoveredWall.WallData.lengthMeters / 2f;
            
            // Calculate offset from center (this will be negative for left, positive for right)
            var offsetFromCenterMeters = wallTopPlaneCenterAnchorPosMeters.x - wallCenterXMeters;
            
            // Store as absolute value (the direction flag determines usage)
            NewPitchCutoutCenterOffsetMm = Mathf.Abs(offsetFromCenterMeters) * 1000f;
            
            // 3. Calculate pitch angle from the triangle geometry
            // Measure horizontal distance from respective edge to anchor point
            var topPlaneLengthMeters = NewPitchCutoutIsLeftSideDirection ? 
                wallTopPlaneCenterAnchorPosMeters.x - wallOriginPosMeters.x :
                wallOriginPosMeters.x + ActiveHoveredWall.WallData.lengthMeters - wallTopPlaneCenterAnchorPosMeters.x;
            
            // Calculate vertical height of pitch cutout triangle
            var pitchCutoutHeightMeters = MainProgram.MainParameters.wallHeightMm / 1000f - NewPitchCutoutWallLocalLevelHeightMeters;
            
            // Calculate angle using arctangent (opposite/adjacent)
            NewPitchCutoutDegrees = Mathf.Rad2Deg * Mathf.Atan(pitchCutoutHeightMeters / topPlaneLengthMeters);
            
            // Clamp to valid range
            NewPitchCutoutDegrees = Mathf.Clamp(NewPitchCutoutDegrees,
                MainProgram.MainParameters.newPitchCutoutPitchAngleDegreeMinValue, 
                MainProgram.MainParameters.newPitchCutoutPitchAngleDegreeMaxValue);
            
            NewPitchCutoutCenterOffsetMm = Mathf.Clamp(NewPitchCutoutCenterOffsetMm, 0,
                ActiveHoveredWall.WallData.lengthMm / 2f - (MainProgram.MainParameters.wholeBrickLengthMm + MainProgram.MainParameters.mortarThicknessMm));
        }

        private void ShowMotionJointLineIndicator(float positionX)
        {
            if (!ActiveHoveredWall) return;
            
            _snapIndicator.enabled = true;
            _snapIndicator.loop = false;
            _snapIndicator.numCornerVertices = 0;
            
            _snapIndicator.startColor = _snapIndicator.endColor = _isMotionJointPreciseMode ?
                MainProgram.GlobalColors.motionJointPreciseLineIndicatorColor : MainProgram.GlobalColors.objectSnapPlacementGuideIndicatorColor;
            
            _snapIndicator.startWidth = _snapIndicator.endWidth = ActiveHoveredWall.GetMotionJointSnapGuideLineWidthMm(positionX, _isMotionJointPreciseMode) / 1000f;
            
            _snapIndicator.positionCount = 2;
            
            Vector3 worldPos = new Vector3(positionX / 1000f, 0.01f, MainProgram.MainParameters.wallHeightMm / 2f) + new Vector3(ActiveHoveredWall.transform.position.x, 0, 0);
            float lineHeight = MainProgram.MainParameters.wallHeightMm / 1000f;
            
            _snapIndicator.SetPosition(0, new Vector3(worldPos.x, 0.01f, 0f));
            _snapIndicator.SetPosition(1, new Vector3(worldPos.x, 0.01f, lineHeight));
        }
        
        private void ShowReferenceGridLineIndicator(NewReferenceGridLineData newData)
        {
            if (!ActiveHoveredWall) return;
            
            _snapIndicator.enabled = true;
            _snapIndicator.loop = false;
            _snapIndicator.numCornerVertices = 0;
            
            _snapIndicator.startColor = _snapIndicator.endColor = MainProgram.GlobalColors.referenceGridLineVisualHighlightedColor;
            
            _snapIndicator.startWidth = _snapIndicator.endWidth = snapIndicatorWidthMeters;
            
            _snapIndicator.positionCount = 2;

            var basePosMeters = newData.IsHorizontal
                ? new Vector3(ActiveHoveredWall.WallData.lengthMm / 1000f, newData.PositionMm.y / 1000f, 0.01f)
                : new Vector3(newData.PositionMm.x / 1000f, MainProgram.MainParameters.wallHeightMm / 1000f, 0.01f);
            
            var worldPos = basePosMeters + new Vector3(ActiveHoveredWall.transform.position.x, 0, 0);
            var lineHeight = newData.IsHorizontal ? ActiveHoveredWall.WallData.lengthMm / 1000f : MainProgram.MainParameters.wallHeightMm / 1000f;

            var endPos = new Vector3(worldPos.x, 0.01f, worldPos.y);
            
            _snapIndicator.SetPosition(0, endPos);
            _snapIndicator.SetPosition(1,
                endPos - (newData.IsHorizontal ? new Vector3(lineHeight + referenceGridLinesProtrudeOffset, 0.01f, 0)
                : new Vector3(0, 0.01f, lineHeight + referenceGridLinesProtrudeOffset)));
        }
        
        private void ResetCameraToInitial()
        {
            Tween.Position(_mainCamera.transform, _initialCamPos, 0.3f, Ease.InOutQuad);
            Tween.CameraOrthographicSize(_mainCamera, _initialCamOrthoSize, 0.3f, Ease.InOutQuad);
        }
        
        internal void UpdateFacadeBrickLengthLabels()
        {
            var labelCount = 0;
            
            // Disable all labels ONCE before processing any walls
            foreach (var labelPoolObj in _brickSizeTextPool)//.Where(l => l.transform.position.x > wall.transform.position.x - 0.01f).ToArray())
                labelPoolObj.enabled = false;
            
            foreach (var wall in _wallFacadeManager.Walls)
            {
                var wholeLengthMm = MainProgram.MainParameters.wholeBrickLengthMm;
                var halfLengthMm = MainProgram.MainParameters.HalfBrickLengthMm;
            
                var eligibleBricks = !_wallFacadeManager.debugTestsManager.showBrickLengthsForAll
                    ? wall.allRowBrickDataSets
                        .SelectMany(r => r.RowBricks
                            .Where(b => (int)b.LengthMm != (int)wholeLengthMm && (int)b.LengthMm != (int)halfLengthMm))
                
                    : wall.allRowBrickDataSets
                        .SelectMany(r => r.RowBricks);
            
                // Group by length and take only the first occurrence (lowest row)
                var bricksToLabel = !_wallFacadeManager.debugTestsManager.showBrickLengthsForAll
                    ? eligibleBricks
                    .GroupBy(b => (int)b.LengthMm)
                    .Select(group => group.OrderBy(b => b.RowIndex).First()) // Lowest row for each unique length
                    .ToList()
                    : eligibleBricks.ToList();
            
                // Show label for each unique cut brick at its first occurrence
                foreach (var brick in bricksToLabel)
                {
                    if (labelCount >= _brickSizeTextPool.Length)
                    {
                        // Debug.LogWarning($"Not enough labels in pool. Need {uniqueCutBricks.Count}, have {_brickSizeTextPool.Length}");
                        return;
                    }
                
                    // print($"Create brick for: wall {wall} brick {brick.PositionsXMm.x}");
                    CreateBrickLengthLabel(wall.transform.position, _brickSizeTextPool[labelCount], brick);
                    labelCount++;
                }
        
                // Debug.Log($"Created {labelCount} unique cut brick labels");
            }
        }
        
        private static void CreateBrickLengthLabel(Vector3 wallPos, TextMeshPro label, BrickData brick)
        {
            var rowYMm = brick.RowIndex * (MainProgram.MainParameters.brickHeightMm
                                           + MainProgram.MainParameters.mortarThicknessMm);
            
            var worldPos = wallPos + new Vector3(
                (brick.PositionsXMm[0] + 10) / 1000f, 
                1f,
                (rowYMm + MainProgram.MainParameters.mortarThicknessMm + 10) / 1000f
            );
            label.transform.position = worldPos;
            label.text = $"{(int)brick.LengthMm}";//mm (×{count})";
            
            label.color = brick.IsFaulty ? MainProgram.GlobalColors.brickLabelFaultyColor
                : MainProgram.GlobalColors.brickLabelRegularColor;
            
            label.enabled = true;
        }
        
        internal static void DebugShowMortarSnapPositions(UnityWallFacade wallFacade)
        {
            // Debug
            var tempCubes = GameObject.FindGameObjectsWithTag("Respawn").Where(g => g.transform.position.x > wallFacade.transform.position.x - 0.01f).ToArray();
            for (var i = tempCubes.Length - 1; i >= 0; i--)
                Destroy(tempCubes[i]);
            
            const float zScale = 0.02f;
            const float xScale = 0.004f;
            
            foreach (var rowData in wallFacade.allRowBrickDataSets)
            {
                foreach (var brickData in rowData.RowBricks)
                {
                    var totalBrickHeight = MainProgram.MainParameters.brickHeightMm + MainProgram.MainParameters.mortarThicknessMm;
            
                    for (var i = 0; i < 2; i++)
                    {
                        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        cube.tag = "Respawn";
                        cube.layer = LayerMask.NameToLayer(StringConstants.SideViewLayerName);
                        cube.transform.position = wallFacade.transform.position + new Vector3(brickData.PositionsXMm[i] / 1000f + xScale / 2f, 1.5f, rowData.RowIndex * (totalBrickHeight / 1000f) + zScale);
                        cube.transform.localScale = new Vector3(xScale, 0.02f, zScale);
                        cube.transform.SetParent(wallFacade.transform, true);
                    }
                }
            }
        }
    }
}