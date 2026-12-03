using System;
using System.Collections.Generic;
using System.Linq;
using ShaderRevamp.Scripts.Localization;
using UIInputExtentions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using WindowsImport.User32;
using Position = UnityEngine.UIElements.Position;

using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts.Frontend.TopView
{
    public static class TopViewInputUtils
    {
        public static void SetFormattedValue(this FloatField floatField, float value)
        {
            // Set the actual value
            floatField.value = value;
        
            // Format the display with thousands separators
            if (floatField.Q(null, "unity-text-input") is TextElement textInput)
                textInput.text = $"{value:N0}";
        }
    }
    
    /// <summary>
    /// Frontend class handling inputs and limits (Zoom, pan, etc.) for top (Floor plan) view.
    /// </summary>
    public class TopViewInput : MonoBehaviour
    {
        [SerializeField] private TopView topView;
        
        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private VisualTreeAsset inputFieldAsset;
        [SerializeField] private GameObject selector;
    
        [SerializeField] private Vector2 wallLengthInputLimitsMm = new(1000, 100000);
        
        private BrickWallFacadeManager _wallFacadeManager;
        private InterfaceManager _interfaceManager;
        private TopViewManager _topViewManager;

        private TemplateContainer _inputFieldInstance;
    
        private bool _isDragging;

        private Vector3 _initialInputPosition;
        private RectInt _basicUIArea;
    
        private WallData _hoveredWallData;
        private int _hoveredWallIndex;
    
        private Direction _newSegmentDirection;
        private bool _newWallIsAtPreviousWallStartSide;

        private bool _shiftIsActive;
        private bool _controlIsActive;
    
        private bool _isSnappingToCloseDesign;
        // private int _snapTargetSegmentIndex = -1;
        private Vector3 _snapPosition;
        
        private VisualElement _root;
        private LocalizationData _localizationData;
    
        private const float SnapThreshold = 0.2f; // Adjust this value (in meters) for snap sensitivity

        private void Awake()
        {
            _wallFacadeManager = GetComponent<BrickWallFacadeManager>();
            _interfaceManager = GetComponent<InterfaceManager>();
            _topViewManager = GetComponent<TopViewManager>();
        }

        private void Start()
        {
            _localizationData = LocalizationManager.LocalizationData;
            _root = uiDocument.rootVisualElement;
            
            if (TopViewManager.IsReady)
                OnBasicSketchManagerReady(null, EventArgs.Empty);
            else
                TopViewManager.TopViewManagerReady += OnBasicSketchManagerReady;
        }

        private void OnBasicSketchManagerReady(object sender, EventArgs eventArgs)
        {
            UIInput.MouseClickPressed += OnMouseClickPressed;
            UIInput.MouseClickReleased += OnMouseClickReleased;
            UIInput.MouseMove += OnMouseMove;
            UIInput.MouseScrolled += OnMouseScrolled;

            UIInput.InputActions["Shift"].Enable();
            UIInput.InputActions["Control"].Enable();

            UIInput.InputActions["Shift"].performed += OnShift;
            UIInput.InputActions["Shift"].canceled += OnShiftCanceled;

            UIInput.InputActions["Control"].performed += OnControl;
            UIInput.InputActions["Control"].canceled += OnControlCanceled;
            
            selector.transform.localScale = new Vector3(MainProgram.MainParameters.BrickThicknessMm / 1000f, selector.transform.localScale.y, selector.transform.localScale.z);
        }
    
        private void OnDestroy()
        {
            UIInput.MouseClickPressed -= OnMouseClickPressed;
            UIInput.MouseClickReleased -= OnMouseClickReleased;
            UIInput.MouseMove -= OnMouseMove;
            UIInput.MouseScrolled -= OnMouseScrolled;
        
            TopViewManager.TopViewManagerReady -= OnBasicSketchManagerReady;
        }

        /// <summary>
        /// Update the minimum wall length as a factor of current main parameters.
        /// </summary>
        /// <returns>An update success indicator boolean showing whether any existing wall segments length is below new minimum set value or not.</returns>
        internal bool UpdateMinimumWallLengthInputMm()
        {
            wallLengthInputLimitsMm = new Vector2(MainProgram.MainParameters.wholeBrickLengthMm * 4f
                                                  + MainProgram.MainParameters.mortarThicknessMm * 2f, wallLengthInputLimitsMm.y);
            if (_wallFacadeManager.Walls is {Count: > 0})
                return _wallFacadeManager.Walls.All(w => w.WallData.lengthMeters * 1000f >= wallLengthInputLimitsMm.x);
            return true;
        }

        private static Direction DetermineDirectionToSnapPoint(Vector3 from, Vector3 to)
        {
            var direction = (to - from).normalized;
            var dotNorth = Vector3.Dot(direction, Vector3.forward);
            var dotEast = Vector3.Dot(direction, Vector3.right);
    
            if (Mathf.Abs(dotNorth) > Mathf.Abs(dotEast))
                return dotNorth > 0 ? Direction.North : Direction.South;

            return dotEast > 0 ? Direction.East : Direction.West;
        }
    
        private void OnMouseMove(object sender, UIInput.MouseMoveEventArguments mouseMoveEventArguments)
        {
            if (ProjectSettingsView.IsVisible) 
                return;

            if (_isDragging)
            {
                var worldStartPoint = _initialInputPosition;
                var worldEndPoint = new Vector3(_interfaceManager.CurrentMouseWorldPosition.x, 0, _interfaceManager.CurrentMouseWorldPosition.z);

                var distance3D = worldEndPoint - worldStartPoint;

                bool isHorizontal = Mathf.Abs(distance3D.x) >= Mathf.Abs(distance3D.z);
                bool isPositive = isHorizontal ? distance3D.x >= 0 : distance3D.z >= 0;

                float distance = Mathf.Abs(isHorizontal ? distance3D.x : distance3D.z) + MainProgram.MainParameters.HalfBrickLengthMm / 1000f / 2f;

                // Loose input
                if (_controlIsActive)
                    distance = (float)Math.Round(distance, 3);
                // Half increment input
                else if (_shiftIsActive)
                    distance = TopViewManager.BrickIncrementsToMeters(Mathf.RoundToInt(TopViewManager.MetersToBrickIncrements(distance)));
                // Whole increment input
                else
                {
                    float increment = TopViewManager.MetersToBrickIncrements(distance);
                    int roundIncrement = Mathf.RoundToInt(increment);

                    float above = TopViewManager.BrickIncrementsToMeters(roundIncrement - 1);
                    float under = TopViewManager.BrickIncrementsToMeters(roundIncrement + 1);

                    above = Mathf.Abs(distance - above);
                    under = Mathf.Abs(distance - under);

                    int nearestRounded = above < under ? roundIncrement - 1 : roundIncrement + 1;

                    distance = TopViewManager.NumberOfThreeQuarterLengthBricks(roundIncrement) > 0 ?
                        TopViewManager.BrickIncrementsToMeters(nearestRounded) :
                        TopViewManager.BrickIncrementsToMeters(roundIncrement);
                }

                // Selector parameters
                _newSegmentDirection = isHorizontal ?
                    isPositive ?
                        Direction.East
                        : Direction.West
                    : isPositive ?
                        Direction.North
                        : Direction.South;

                // If this is not the only wall segment, check if our new segment is overlapping existing raycasted wall segment neighbour while drawing.
                if (_wallFacadeManager.Walls.Count > 0 && !string.IsNullOrWhiteSpace(_hoveredWallData.uuid))
                {
                    var hoveredWallSegmentDirection = _hoveredWallData.floorPlanWallDirection;
                    var notAllowedDirection = hoveredWallSegmentDirection switch
                    {
                        Direction.North => Direction.South,
                        Direction.East => Direction.West,
                        Direction.South => Direction.North,
                        Direction.West => Direction.East,
                        _ => Direction.West
                    };
            
                    if (_newSegmentDirection == notAllowedDirection)
                        return;
                }
            
                // Snap logic
                // Before applying the final position to selector, check for snap points
                var newWallEndPoint = selector.transform.position + selector.transform.forward * distance;
        
                // Reset snap state
                _isSnappingToCloseDesign = false;
                float closestDistance = float.MaxValue;
        
                // Check all segments for potential snap points
                for(var i = 0; i < _wallFacadeManager.Walls.Count; i++)
                {
                    var segment = _wallFacadeManager.Walls[i];
            
                    // Skip the segment we started from
                    if (_hoveredWallData.uuid == segment.WallData.uuid)
                        continue;
                
                    var segmentLineScaleHalf = MainProgram.MainParameters.BrickThicknessMm / 1000f / 2f;

                    var segmentStart = segment.TopViewDrawingLine.transform.position;
                    var segmentEnd = segmentStart;
                
                    var segmentLength = segment.WallData.lengthMeters + segmentLineScaleHalf;
            
                    switch (segment.WallData.floorPlanWallDirection)
                    {
                        case Direction.North:
                            segmentEnd += new Vector3(0, 0, segmentLength);
                            break;
                        case Direction.East:
                            segmentEnd += new Vector3(segmentLength, 0, 0);
                            break;
                        case Direction.South:
                            segmentEnd -= new Vector3(0, 0, segmentLength);
                            break;
                        case Direction.West:
                            segmentEnd -= new Vector3(segmentLength, 0, 0);
                            break;
                    }

                    // Check start point if left end is open
                    if (segment.IsLeftOpen)
                    {
                        float dist = Vector3.Distance(new Vector3(newWallEndPoint.x, 0, newWallEndPoint.z), segmentStart);
                        // print($"newWallEndPoint: {new Vector3(newWallEndPoint.x, 0, newWallEndPoint.z)}, segmentStart: {segmentStart}, dist: {dist}");
                        if (dist < SnapThreshold && dist < closestDistance)
                        {
                            closestDistance = dist;
                            _isSnappingToCloseDesign = true;
                            _snapPosition = segmentStart;
                        }
                    }

                    // Check end point if right end is open
                    if (segment.IsRightOpen)
                    {
                        float dist = Vector3.Distance(newWallEndPoint, segmentEnd);
                        if (dist < SnapThreshold && dist < closestDistance)
                        {
                            closestDistance = dist;
                            _isSnappingToCloseDesign = true;
                            _snapPosition = segmentEnd;
                        }
                    }
                }

                if (_isSnappingToCloseDesign)
                {
                    // Adjust the selector scale to reach snap point
                    var adjustedDistance = _snapPosition - selector.transform.position;
                    distance = adjustedDistance.magnitude;
            
                    // Update direction if needed based on snap point
                    _newSegmentDirection = DetermineDirectionToSnapPoint(selector.transform.position, _snapPosition);
                }
                
                _inputFieldInstance.Q<FloatField>().SetFormattedValue(distance * 1000f);

                var rotation = new Quaternion();
                var position = _initialInputPosition;

                var localScale = selector.transform.localScale;
                var scale = new Vector3(localScale.x, localScale.y, distance);

                switch (_newSegmentDirection)
                {
                    case Direction.East:
                        rotation = Quaternion.Euler(0, 90, 0);
                        position += new Vector3(-MainProgram.MainParameters.HalfBrickLengthMm / 1000 / 2, 0.5f, 0);
                        break;
                    case Direction.South:
                        rotation = Quaternion.Euler(0, 180, 0);
                        position += new Vector3(0, 0.5f, MainProgram.MainParameters.HalfBrickLengthMm / 1000 / 2);
                        break;
                    case Direction.West:
                        rotation = Quaternion.Euler(0, 270, 0);
                        position += new Vector3(MainProgram.MainParameters.HalfBrickLengthMm / 1000 / 2, 0.5f, 0);
                        break;
                    case Direction.North:
                        rotation = Quaternion.Euler(0, 0, 0);
                        position += new Vector3(0, 0.5f, -MainProgram.MainParameters.HalfBrickLengthMm / 1000 / 2);
                        break;
                }

                selector.transform.rotation = rotation;
                selector.transform.position = position;
                selector.transform.localScale = scale;

                // Show guidance line
                topView.OnPlacingNewSegmentGuidanceLinePositionUpdate(true, new GuidanceLineData
                {
                    LineStartPosition = worldEndPoint,
                    Direction = _newSegmentDirection
                });
            }
        }

        private void OnMouseClickPressed(object sender, UIInput.MouseClickPressedEventArguments mouseClickPressedEventArguments)
        {
            if (ProjectSettingsView.IsVisible) 
                return;

            var mousePosition = mouseClickPressedEventArguments.Position;
            _basicUIArea = UIInput.HardCodedLayout.BasicSketchResult.PanelDisplayArea();
            // RectInt outlineArea = UIInput.HardCodedLayout.BasicSketchResult;

            if
            (
                mousePosition.x >= _basicUIArea.x &&
                mousePosition.x < _basicUIArea.x + _basicUIArea.width &&
                mousePosition.y >= 23 &&
                mousePosition.y < _basicUIArea.y + _basicUIArea.height
            )
            {
                var mouseButton = mouseClickPressedEventArguments.MouseButton;

                if (mouseButton == UIInput.MouseButton.LeftMouseButton && topView.enabled)
                {
                    var worldPosition = new Vector3(_interfaceManager.CurrentMouseWorldPosition.x, 0, _interfaceManager.CurrentMouseWorldPosition.z);
                    
                    if (_wallFacadeManager.Walls.Count < 1)
                    {
                        selector.SetActive(true);
                    
                        CreateInputFieldInstance(mousePosition);

                        _isDragging = true;

                        UIInput.InputActions["Cancel"].performed += OnCancelPerformed;
                        UIInput.MouseClickPressed -= OnMouseClickPressed;
                        UIInput.MouseClickPressed += OnMouseClickRepressed;

                        selector.transform.position = worldPosition + new Vector3(0, 0.5f, 0);
                        _initialInputPosition = worldPosition;

                        OnMouseMove(this, new UIInput.MouseMoveEventArguments(mouseClickPressedEventArguments.Position, mouseClickPressedEventArguments.Position));
                    }
                    else
                    {
                        if (_interfaceManager.CurrentTopFloorPlanLineHoveredOver)
                        {
                            var hoverLine = _interfaceManager.CurrentTopFloorPlanLineHoveredOver;
                            
                            var hoverLineAnchorPos = hoverLine.rend.transform.position;      // lineAnchorPos starts from Bottom left anchor position of wall segment line.
                            var hoverLineMeshExtents = hoverLine.rend.bounds.extents;
                            _hoveredWallData = hoverLine.Wall.WallData;
                        
                            for (var i = 0; i < _wallFacadeManager.Walls.Count; i++)
                            {
                                if (_wallFacadeManager.Walls[i].WallData.uuid == _hoveredWallData.uuid)
                                {
                                    _hoveredWallIndex = i;
                                    break;
                                }
                            }
                        
                            var hoveredWall = _wallFacadeManager.Walls.First(w => w.WallData.uuid == _hoveredWallData.uuid);
                            var hoveredWallDirection = _hoveredWallData.floorPlanWallDirection;

                            var brickThicknessHalfMeters = MainProgram.MainParameters.BrickThicknessMm / 1000 / 2f;

                            var newLineStartSnapWorldPos = hoveredWallDirection switch
                            {
                                Direction.North => hoverLineAnchorPos - new Vector3(0, 0, hoverLineMeshExtents.z - brickThicknessHalfMeters),
                                Direction.East => hoverLineAnchorPos - new Vector3(hoverLineMeshExtents.x - brickThicknessHalfMeters, 0, 0),
                                Direction.South => hoverLineAnchorPos + new Vector3(0, 0, hoverLineMeshExtents.z - brickThicknessHalfMeters),
                                _ => hoverLineAnchorPos + new Vector3(hoverLineMeshExtents.x - brickThicknessHalfMeters, 0, 0)
                            };
                            var newLineEndSnapWorldPos = hoveredWallDirection switch
                            {
                                Direction.North => hoverLineAnchorPos + new Vector3(0, 0, hoverLineMeshExtents.z - brickThicknessHalfMeters),
                                Direction.East => hoverLineAnchorPos + new Vector3(hoverLineMeshExtents.x - brickThicknessHalfMeters, 0, 0),
                                Direction.South => hoverLineAnchorPos - new Vector3(0, 0, hoverLineMeshExtents.z - brickThicknessHalfMeters),
                                _ => hoverLineAnchorPos - new Vector3(hoverLineMeshExtents.x - brickThicknessHalfMeters, 0, 0)
                            };
                        
                            _newWallIsAtPreviousWallStartSide = Vector3.SqrMagnitude(worldPosition - newLineStartSnapWorldPos)
                                                                < Vector3.SqrMagnitude(worldPosition - newLineEndSnapWorldPos);
                        
                            // if ((_newWallIsAtPreviousWallStartSide && !hoveredWall.IsLeftOpen)
                            //     || (!_newWallIsAtPreviousWallStartSide && !hoveredWall.IsRightOpen))
                            //     return;
                            
                            // Disabling snap at start side of any wall, to keep clockwise-only top-view design.
                            if (_newWallIsAtPreviousWallStartSide
                                || (!_newWallIsAtPreviousWallStartSide && !hoveredWall.IsRightOpen))
                                return;
                        
                            // Ignore first wall's start side snap.
                            var selectedSnapWorldPos = newLineEndSnapWorldPos;// _newWallIsAtPreviousWallStartSide ? newLineStartSnapWorldPos : newLineEndSnapWorldPos;

                            selector.SetActive(true);

                            CreateInputFieldInstance(mousePosition);

                            _isDragging = true;

                            UIInput.InputActions["Cancel"].performed += OnCancelPerformed;
                            UIInput.MouseClickPressed -= OnMouseClickPressed;
                            UIInput.MouseClickPressed += OnMouseClickRepressed;
                            
                            worldPosition = new Vector3(selectedSnapWorldPos.x, 0, selectedSnapWorldPos.z);
                    
                            selector.transform.position = worldPosition + new Vector3(0, 0.5f, 0);
                            _initialInputPosition = worldPosition;
                            
                            OnMouseMove(this, new UIInput.MouseMoveEventArguments(mouseClickPressedEventArguments.Position, mouseClickPressedEventArguments.Position));
                        
                            // Re-create screen position from snapped world position and snap window mouse cursor to it.
                            var snappedScreenPosition = topView.cam.WorldToScreenPoint(selectedSnapWorldPos);
                        
                            // Snap actual system cursor to exact point.
                            Mouse.current.WarpCursorPosition(snappedScreenPosition);
                        }
                    }
                }
            }
        }

        private void OnMouseClickReleased(object sender, UIInput.MouseClickReleasedEventArguments mouseClickReleasedEventArguments)
        {
            if (ProjectSettingsView.IsVisible) 
                return;
        
            var mouseButton = mouseClickReleasedEventArguments.MouseButton;

            if (mouseButton == UIInput.MouseButton.LeftMouseButton && _isDragging)
            {
                _isDragging = false;
            
                topView.OnPlacingNewSegmentGuidanceLinePositionUpdate(false);

                if (_inputFieldInstance != null)
                {
                    UIInput.InputActions["Submit"].performed += OnSubmitPerformed;

                    var floatField = _inputFieldInstance.Q<FloatField>();

                    if (floatField.panel.focusController.focusedElement != floatField) floatField.Focus();
                    floatField.SelectAll();

                    floatField.RegisterValueChangedCallback(FloatFieldChanged);
                }
            }
        }
        
        private void CreateInputFieldInstance(Vector2Int mousePosition)
        {
            _inputFieldInstance = inputFieldAsset.Instantiate();

            _inputFieldInstance.style.position = Position.Absolute;
            _inputFieldInstance.style.left = mousePosition.x + 15;
            _inputFieldInstance.style.top = mousePosition.y - 17 - 10;

            _root.Add(_inputFieldInstance);

            var lengthField = _inputFieldInstance.Q<FloatField>();
            _inputFieldInstance.Q<FloatField>().Focus();
            lengthField.SetFormattedValue(0);
        }

        private void FloatFieldChanged(ChangeEvent<float> changeEvent)
        {
            var valueMm = changeEvent.newValue;
            var valueMeters = valueMm / 1000f;

            var localScale = selector.transform.localScale;
            var scale = new Vector3(localScale.x, localScale.y, valueMeters);

            selector.transform.localScale = scale;
            
            var floatField = _inputFieldInstance.Q<FloatField>();
            floatField.SetFormattedValue(valueMm); // Re-format after user input
        }

        private void OnSubmitPerformed(InputAction.CallbackContext callbackContext)
        {
            if (ProjectSettingsView.IsVisible) 
                return;
        
            selector.SetActive(false);
        
            topView.OnPlacingNewSegmentGuidanceLinePositionUpdate(false);

            UIInput.InputActions["Submit"].performed -= OnSubmitPerformed;
            UIInput.InputActions["Cancel"].performed -= OnCancelPerformed;
            UIInput.MouseClickPressed -= OnMouseClickRepressed;
            _inputFieldInstance.Q<FloatField>().UnregisterValueChangedCallback(FloatFieldChanged);

            UIInput.MouseClickPressed += OnMouseClickPressed;

            var brickThicknessHalfMeters = MainProgram.MainParameters.BrickThicknessMm / 1000f / 2f;
            var segmentPosition = _initialInputPosition;

            switch (_newSegmentDirection)
            {
                case Direction.East:
                    segmentPosition -= new Vector3(brickThicknessHalfMeters, 0, 0);
                    break;
                case Direction.West:
                    segmentPosition += new Vector3(brickThicknessHalfMeters, 0, 0);
                    break;
                case Direction.North:
                    segmentPosition -= new Vector3(0, 0, brickThicknessHalfMeters);
                    break;
                case Direction.South:
                    segmentPosition += new Vector3(0, 0, brickThicknessHalfMeters);
                    break;
            }

            var inputLengthMm = _inputFieldInstance.Q<FloatField>().value;
            var inputLengthMeters = (float)(inputLengthMm / 1000d);

            if (inputLengthMm > wallLengthInputLimitsMm.y)
            {
                User32.MessageBox
                (
                    string.Format(_localizationData.inputWallSegmentLengthTooLongErrorMessage, wallLengthInputLimitsMm.y),
                    _localizationData.inputWallSegment,
                    User32.MessageBoxType.WARNING
                );
                
                _root.Remove(_inputFieldInstance);
                _inputFieldInstance = null;
            }
            else if (inputLengthMm < wallLengthInputLimitsMm.x)
            {
                User32.MessageBox
                (
                    string.Format(_localizationData.inputWallSegmentLengthTooShortErrorMessage, wallLengthInputLimitsMm.x),
                    _localizationData.inputWallSegment,
                    User32.MessageBoxType.WARNING
                );
                
                _root.Remove(_inputFieldInstance);
                _inputFieldInstance = null;
            }
            else
            {
                var hoveredWall = _wallFacadeManager.Walls.Count > 0 ? _wallFacadeManager.Walls[_hoveredWallIndex] : null;
                
                var newWall = _topViewManager.GenerateWallSegment(segmentPosition, _newSegmentDirection,
                    _wallFacadeManager.Walls.Count == 0,
                    inputLengthMeters,
                    _isSnappingToCloseDesign
                );
                
                if (newWall)
                {
                    if (hoveredWall)
                    {
                        if (_newWallIsAtPreviousWallStartSide)
                            hoveredWall.ConnectedStartSideWall = newWall;
                        else
                            hoveredWall.ConnectedEndSideWall = newWall;
                        
                        newWall.ConnectedStartSideWall = hoveredWall;
                    }

                    newWall.TopViewDrawingLine.UpdatePositionRotationByConnected();
                }

                _root.Remove(_inputFieldInstance);
                _inputFieldInstance = null;
                
                UpdateGuidanceAndOpenEndLines();
                
                _wallFacadeManager.UpdateAllWallsAndSnapPositions();
            }

            if (_root.Contains(_inputFieldInstance))
                _root.Remove(_inputFieldInstance);
            _inputFieldInstance = null;
        }

        internal void UpdateGuidanceAndOpenEndLines()
        {
            var guidanceLinesAndEndCapsData = new List<GuidanceLineData>();
            
            var isDesignClosed = _wallFacadeManager.Walls.Any(w => w.WallData.isDesignClosingWall);
            if (isDesignClosed)
            {
                // If design is closed, that means there would be no open ends, hence, just pass the empty guidanceLinesAndEndCapsData list.
                topView.OnUpdateFloorPlanSegmentOpenEndsGuidanceLines(guidanceLinesAndEndCapsData);
                return;
            }

            for (var i = 0; i < _wallFacadeManager.Walls.Count; i++)
            {
                var topViewLineObjectTransform = _wallFacadeManager.Walls[i].TopViewDrawingLine.transform;

                var segmentAnchorPosition =
                    topViewLineObjectTransform
                        .position; // segmentAnchorPosition starts from Bottom left anchor position of wall segment line.

                var segmentLineScale = topViewLineObjectTransform.localScale;
                var segmentLineScaleHalf = segmentLineScale / 2f;

                var segmentLineStartSnapWorldPosition = _wallFacadeManager.Walls[i].WallData.floorPlanWallDirection switch
                {
                    Direction.North => segmentAnchorPosition + new Vector3(0, 0, segmentLineScaleHalf.x),
                    Direction.East => segmentAnchorPosition + new Vector3(segmentLineScaleHalf.x, 0, 0),
                    Direction.South => segmentAnchorPosition - new Vector3(0, 0, segmentLineScaleHalf.x),
                    Direction.West => segmentAnchorPosition - new Vector3(segmentLineScaleHalf.x, 0, 0),
                    _ => segmentAnchorPosition + new Vector3(segmentLineScaleHalf.x, 0, 0)
                };
                var segmentLineEndSnapWorldPosition = _wallFacadeManager.Walls[i].WallData.floorPlanWallDirection switch
                {
                    Direction.North => segmentAnchorPosition +
                                       new Vector3(0, 0, segmentLineScale.z - segmentLineScaleHalf.x),
                    Direction.East => segmentAnchorPosition +
                                      new Vector3(segmentLineScale.z - segmentLineScaleHalf.x, 0, 0),
                    Direction.South => segmentAnchorPosition -
                                       new Vector3(0, 0, segmentLineScale.z - segmentLineScaleHalf.x),
                    Direction.West => segmentAnchorPosition -
                                      new Vector3(segmentLineScale.z - segmentLineScaleHalf.x, 0, 0),
                    _ => segmentAnchorPosition + new Vector3(segmentLineScale.z - segmentLineScaleHalf.x, 0, 0)
                };

                if (_wallFacadeManager.Walls[i].IsLeftOpen)
                {
                    guidanceLinesAndEndCapsData.Add(new GuidanceLineData
                    {
                        IsFirstWallStartLine = i == 0,
                        IsEndSide = false,
                        TopViewLineObject = topViewLineObjectTransform,
                        LineStartPosition = segmentLineStartSnapWorldPosition,
                        Direction = _wallFacadeManager.Walls[i].WallData.floorPlanWallDirection
                    });
                }

                if (_wallFacadeManager.Walls[i].IsRightOpen)
                {
                    guidanceLinesAndEndCapsData.Add(new GuidanceLineData
                    {
                        IsEndSide = true,
                        TopViewLineObject = topViewLineObjectTransform,
                        LineStartPosition = segmentLineEndSnapWorldPosition,
                        Direction = _wallFacadeManager.Walls[i].WallData.floorPlanWallDirection
                    });
                }
            }

            topView.OnUpdateFloorPlanSegmentOpenEndsGuidanceLines(guidanceLinesAndEndCapsData);
        }

        private void OnCancelPerformed(InputAction.CallbackContext callbackContext)
        {
            if (ProjectSettingsView.IsVisible)
                return;
        
            selector.SetActive(false);
        
            topView.OnPlacingNewSegmentGuidanceLinePositionUpdate(false);

            UIInput.InputActions["Submit"].performed -= OnSubmitPerformed;
            UIInput.InputActions["Cancel"].performed -= OnCancelPerformed;
            UIInput.MouseClickPressed -= OnMouseClickRepressed;
            _inputFieldInstance.Q<FloatField>().UnregisterValueChangedCallback(FloatFieldChanged);

            UIInput.MouseClickPressed += OnMouseClickPressed;

            _root.Remove(_inputFieldInstance);
            _inputFieldInstance = null;
        }

        private void OnMouseClickRepressed(object sender, UIInput.MouseClickPressedEventArguments mouseMoveEventArgs)
        {
            if (ProjectSettingsView.IsVisible || !topView.enabled) 
                return;
        
            if (mouseMoveEventArgs.MouseButton != UIInput.MouseButton.RightMouseButton) OnCancelPerformed(new InputAction.CallbackContext());
        }

        private void OnShift(InputAction.CallbackContext context)
        {
            if (ProjectSettingsView.IsVisible || !topView.enabled) 
                return;
        
            _shiftIsActive = true;
            OnMouseMove(null, new UIInput.MouseMoveEventArguments(UIInput.MousePosition, UIInput.MousePosition));
        }

        private void OnShiftCanceled(InputAction.CallbackContext context)
        {
            if (ProjectSettingsView.IsVisible) 
                return;
        
            _shiftIsActive = false;
            OnMouseMove(null, new UIInput.MouseMoveEventArguments(UIInput.MousePosition, UIInput.MousePosition));
        }
    
        private void OnControl(InputAction.CallbackContext context)
        {
            if (ProjectSettingsView.IsVisible || !topView.enabled) 
                return;
        
            _controlIsActive = true;
            OnMouseMove(null, new UIInput.MouseMoveEventArguments(UIInput.MousePosition, UIInput.MousePosition));
        }

        private void OnControlCanceled(InputAction.CallbackContext context)
        {
            if (ProjectSettingsView.IsVisible) 
                return;
        
            _controlIsActive = false;
            OnMouseMove(null, new UIInput.MouseMoveEventArguments(UIInput.MousePosition, UIInput.MousePosition));
        }

        private void OnMouseScrolled(object sender, UIInput.MouseScrolledEventArguments mouseScrolledEventArguments)
        {
            if (ProjectSettingsView.IsVisible || !topView.enabled) 
                return;
        
            OnMouseMove(sender, new UIInput.MouseMoveEventArguments(UIInput.MousePosition, UIInput.MousePosition));
        }
    }
}