using System;
using System.Collections.Generic;
using Plugins.Line_Renderer;
using PrimeTween;
using ShaderRevamp.Scripts.Frontend.SideView;
using ShaderRevamp.Scripts.Localization;
using UIInputExtentions;
using UnityEngine;
using UnityEngine.UIElements;
using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts.Frontend.TopView
{
    /// <summary>
    /// Frontend class handling the view (Zoom, pan, etc.) for top (Floor plan) view.
    /// </summary>
    public class TopView : MonoBehaviour
    {
        public bool isFocused;
    
        [SerializeField] internal Camera cam;
        
        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private HierarchyInspectorView hierarchyInspectorView;
        [SerializeField] private TopViewInput topViewInput;
        [SerializeField] private SideViewInput sideViewInput;
    
        [SerializeField] private Color highlightLineColor;
        [SerializeField] private Color normalLineColor;

        [SerializeField] private SideView.SideView sideView;
        [SerializeField] private Transform grid;
    
        [SerializeField] public GameObject wallSegmentPlacementIndicator;
        
        [SerializeField] private float initialZoomLevel = 100f;
        [SerializeField] public Vector2 minMaxZoomLevel = new(23.93919f, 1586.311f);
        [SerializeField] public Vector2 minMaxCamOrthoSize = new(0.3133056f, 20);
        [SerializeField] internal Vector3 defaultCamWorldPos;

        private BrickWallFacadeManager _wallFacadeManager;
        private TopViewManager _topViewManager;

        private readonly List<Tuple<GameObject, GameObject>> _wallSegmentFloorPlanOpenEndIndicators = new();
        
        private Renderer _gridRenderer;
        private LineMesh _wallSegmentPlacementIndicatorLineMesh;

        private float _zoomLevel;

        private bool _isPanning;

        private bool _isInitialized;

        private int _zoomTick;
        private float _inverseZoomLevel;

        public TemplateContainer SideViewHeader { get; private set; }
        private TemplateContainer _topViewHeader;
    
        private VisualElement _compassRoseElement;
    
        private static readonly int Scale1 = Shader.PropertyToID("_Scale");

        private void Awake() => _gridRenderer = grid.GetComponent<Renderer>();

        private void OnEnable()
        {
            if (!UIInput.IsReady)
                UIInput.UIInputReady += OnUIInputReady;
            else
                OnUIInputReady(null, EventArgs.Empty);
        }

        private void Start()
        {
            _gridRenderer.sharedMaterial = Instantiate(_gridRenderer.sharedMaterial);
            
            // Subscribe to the hover event
            hierarchyInspectorView.OnWallHover += OnWallHoverEnter;
            hierarchyInspectorView.OnWallHoverExit += OnWallHoverExit;
            
            _wallFacadeManager = BrickWallFacadeManager.Instance;
            _topViewManager = TopViewManager.Instance;
        }

        private void OnDestroy()
        {
            UIInput.UIInputReady -= OnUIInputReady;
            hierarchyInspectorView.OnWallHover -= OnWallHoverEnter;
            hierarchyInspectorView.OnWallHoverExit -= OnWallHoverExit;
        }
    
        private void OnWallHoverEnter(int highlightIndex)
        {
            if (!isFocused || !_wallFacadeManager || highlightIndex >= _wallFacadeManager.Walls.Count) return;

            for (var i = 0; i < _wallFacadeManager.Walls.Count; i++)
            {
                var wall = _wallFacadeManager.Walls[i];
                wall.TopViewDrawingLine.SetHighlight(i == highlightIndex);
            }
        }
    
        private void OnWallHoverExit()
        {
            if (!isFocused) return;

            foreach (var wall in _wallFacadeManager.Walls)
                wall.TopViewDrawingLine.SetHighlight(false);
        }

        private void OnUIInputReady(object sender, EventArgs eventArgs)
        {
            var parent = UIInput.HardCodedLayout
                .TopView_SideViewElement.Q<VisualElement>(StringConstants.ViewportTabsHeadingContainerKey);

            SideViewHeader = UIInput.PanelHeaderAsset.Instantiate();
            _topViewHeader = UIInput.ActivePanelHeaderAsset.Instantiate();

            SideViewHeader.Q<Label>().text = LocalizationManager.LocalizationData.sideView;
            _topViewHeader.Q<Label>().text = LocalizationManager.LocalizationData.topView;
        
            _compassRoseElement = uiDocument.rootVisualElement.Q<VisualElement>(StringConstants.CompassRoseKey);

            parent.Insert(0, SideViewHeader);
            parent.Insert(0, _topViewHeader);

            SideViewHeader.RegisterCallback<MouseDownEvent>(ResultClicked);

            // UIInput.HardCodedLayout.TopView_SideViewElement
            //         .Q<VisualElement>(StringConstants.ViewportDisplayAreaKey).style.backgroundImage
            //     = new StyleBackground(Background.FromRenderTexture(topViewRenderTexture));

            UIInput.HardCodedLayout.TopView_SideViewElement.RegisterCallback<GeometryChangedEvent>(OnSketchScreenChange);

            UIInput.MouseClickPressed += OnMouseClickPressed;
            UIInput.MouseClickReleased += OnMouseReleased;
            UIInput.MouseMove += OnMouseMoved;

            UIInput.MouseScrolled += OnMouseScrolled;
            
            isFocused = true;

            _topViewHeader.Q<VisualElement>(StringConstants.ViewportTopViewActiveIndicatorKey)
                .style.visibility = isFocused ? Visibility.Visible : Visibility.Hidden;
        
            if (!isFocused) return;

            if (!_isInitialized)
            {
                _zoomLevel = initialZoomLevel;
                _inverseZoomLevel = initialZoomLevel;

                OnMouseScrolled(null, new UIInput.MouseScrolledEventArguments(0));
            }

            OnSketchScreenChange(new GeometryChangedEvent());
            _isInitialized = true;
        }
    
        /// <summary>
        /// Creates or updates the new wall segment guidance line in top view.
        /// </summary>
        /// <param name="activate">Should the guidance line be visible?</param>
        /// <param name="lineDataData">Line data containing updated world position and direction of guidance line</param>
        public void OnPlacingNewSegmentGuidanceLinePositionUpdate(bool activate, GuidanceLineData lineDataData = default)
        {
            if (activate)
            {
                Vector3 startPosition;
                Vector3 directionVector;
            
                switch (lineDataData.Direction)
                {
                    case Direction.North:
                    case Direction.South:
                        startPosition = new Vector3(500f, 1f, lineDataData.LineStartPosition.z);
                        directionVector = Vector3.left * 1000f;
                        break;
                    default:
                    case Direction.East:
                    case Direction.West:
                        startPosition = new Vector3(lineDataData.LineStartPosition.x, 1f, 500f);
                        directionVector = Vector3.back * 1000f;
                        break;
                }
        
                if (wallSegmentPlacementIndicator)
                {
                    DrawLines.ChangeLine(
                        _wallSegmentPlacementIndicatorLineMesh,
                        startPosition,
                        directionVector
                    );
                }
                else
                {
                    wallSegmentPlacementIndicator = DrawLines.CreateLine
                    (
                        startPosition,
                        directionVector,
                        MainProgram.GlobalColors.topViewWallSegmentPlacementIndicatorColor
                    );

                    _wallSegmentPlacementIndicatorLineMesh = wallSegmentPlacementIndicator.GetComponent<LineMesh>();
                    
                    wallSegmentPlacementIndicator.layer = LayerMask.NameToLayer(StringConstants.TopViewLayerName);
                }
            }
            else
            {
                if (wallSegmentPlacementIndicator)
                    Destroy(wallSegmentPlacementIndicator);
            }
        }
    
        public void OnUpdateFloorPlanSegmentOpenEndsGuidanceLines(List<GuidanceLineData> guidanceData)
        {
            for (var i = _wallSegmentFloorPlanOpenEndIndicators.Count - 1; i >= 0; i--)
            {
                Destroy(_wallSegmentFloorPlanOpenEndIndicators[i].Item1);
                Destroy(_wallSegmentFloorPlanOpenEndIndicators[i].Item2);
            }
        
            foreach (var data in guidanceData)
            {
                Vector3 startPoint;
                Vector3 directionVector;

                int endCapZRotation;
            
                switch (data.Direction)
                {
                    case Direction.North:
                    case Direction.South:
                        startPoint = new Vector3(500f, 1f, data.LineStartPosition.z);
                        directionVector = Vector3.left * 1000f;
                        break;
                    default:
                    case Direction.East:
                    case Direction.West:
                        startPoint = new Vector3(data.LineStartPosition.x, 1f, 500f);
                        directionVector = Vector3.back * 1000f;
                        break;
                }
            
                switch (data.Direction)
                {
                    case Direction.North:
                        endCapZRotation = data.IsEndSide ? 0 : 180;
                        break;
                    case Direction.South:
                        endCapZRotation = data.IsEndSide ? 180 : 0;
                        break;
                    default:
                    case Direction.East:
                        endCapZRotation = data.IsEndSide ? 90 : -90;
                        break;
                    case Direction.West:
                        endCapZRotation = data.IsEndSide ? -90 : 90;
                        break;
                }
        
                var newLineObject = DrawLines.CreateLine
                (
                    startPoint,
                    directionVector,
                    MainProgram.GlobalColors.topViewWallSegmentFloorPlanOpenEndIndicatorColor
                    * (data.IsFirstWallStartLine ? Color.chocolate : Color.white)
                );
                newLineObject.layer = LayerMask.NameToLayer(StringConstants.TopViewLayerName);
            
                // Create top view line end caps.
                var newWallSegmentEndCap = Instantiate(data.IsEndSide ? _topViewManager.unityWallSegmentEndCap : _topViewManager.firstWallDesignCloseEndCap).transform;

                newWallSegmentEndCap.position = new Vector3(data.LineStartPosition.x, 1.1f, data.LineStartPosition.z);
                newWallSegmentEndCap.localEulerAngles = new Vector3(-90, 0, endCapZRotation);
                newWallSegmentEndCap.localScale = new Vector3(9.5f, 9.5f, 1);

                newWallSegmentEndCap.SetParent(data.TopViewLineObject.GetChild(0), true);
                
                newWallSegmentEndCap.localScale = new Vector3(1f, newWallSegmentEndCap.localScale.y * 0.01f, newWallSegmentEndCap.localScale.z);
            
                _wallSegmentFloorPlanOpenEndIndicators.Add(new Tuple<GameObject, GameObject>(newLineObject, newWallSegmentEndCap.gameObject));
            }
        }

        internal void ResultClicked(MouseDownEvent mouseDownEvent)
        {
            sideViewInput.ClearLastHoveredCutoutAndMotionJoint();
        
            var parent = UIInput.HardCodedLayout.TopView_SideViewElement
                .Q<VisualElement>(StringConstants.ViewportTabsHeadingContainerKey);

            SideViewHeader.UnregisterCallback<MouseDownEvent>(ResultClicked);

            parent.Remove(SideViewHeader);
            parent.Remove(_topViewHeader);

            UIInput.HardCodedLayout.TopView_SideViewElement.UnregisterCallback<GeometryChangedEvent>(OnSketchScreenChange);

            UIInput.MouseClickPressed -= OnMouseClickPressed;
            UIInput.MouseClickReleased -= OnMouseReleased;
            UIInput.MouseMove -= OnMouseMoved;

            UIInput.MouseScrolled -= OnMouseScrolled;

            enabled = false;
            sideView.enabled = true;

            _ = Tween.Position(cam.transform, sideView.defaultCamWorldPos, 0.15f);
            
            InterfaceManager.Instance.ToggleFacadeView(true);
        
            HierarchyInspectorView.ClearInspectorEmptyGlobal();
        
            _compassRoseElement.style.display = DisplayStyle.None;
        }

        private void OnMouseScrolled(object sender, UIInput.MouseScrolledEventArguments mouseScrolledEventArguments)
        {
            if (!isFocused || !enabled || BomView.IsPointerOverScrollView) return;

            grid.localScale = new Vector3(_inverseZoomLevel / initialZoomLevel * 20, _inverseZoomLevel / initialZoomLevel * 20, 1);
            _gridRenderer.sharedMaterial.SetFloat(Scale1, Mathf.Pow(10, -Mathf.Log(_inverseZoomLevel / initialZoomLevel / 1.2f, 10)));

            int scrollDirection = mouseScrolledEventArguments.AmountScrolled;

            if (scrollDirection > 0 && _zoomLevel < minMaxZoomLevel.y)
                _zoomTick++;
            if (scrollDirection < 0 && _zoomLevel > minMaxZoomLevel.x)
                _zoomTick--;
            
            var zoomLevelConstructor = initialZoomLevel;
            var inverseZoomLevelConstructor = initialZoomLevel;

            if (_zoomTick > 0)
                for (int i = 0; i < _zoomTick; i++)
                    zoomLevelConstructor *= 1.1f;
            else if (_zoomTick < 0)
                for (int i = 0; i < -_zoomTick; i++)
                    zoomLevelConstructor /= 1.1f;

            if (_zoomTick > 0)
                for (int i = 0; i < _zoomTick; i++)
                    inverseZoomLevelConstructor /= 1.1f;
            else if (_zoomTick < 0)
                for (int i = 0; i < -_zoomTick; i++)
                    inverseZoomLevelConstructor *= 1.1f;
            
            var clampedZoomLevel = Mathf.Clamp(zoomLevelConstructor, minMaxZoomLevel.x, minMaxZoomLevel.y);

            _zoomLevel = clampedZoomLevel;
            _inverseZoomLevel = inverseZoomLevelConstructor;

            //if (scrollDirection > 0 && _zoomLevel < 100000) _inverseZoomLevel /= 1.1f;
            //if (scrollDirection < 0 && _zoomLevel > 1f) _inverseZoomLevel *= 1.1f;

            OnSketchScreenChange(new GeometryChangedEvent());

            UpdateSketchScreenPosition();
        }

        private void OnMouseMoved(object sender, UIInput.MouseMoveEventArguments mouseMoveEventArguments)
        {
            if (_isPanning)
            {
                Vector3 lastWorldPosition = cam.ScreenToWorldPoint((Vector2)mouseMoveEventArguments.LastPosition);
                Vector3 newWorldPosition = cam.ScreenToWorldPoint((Vector2)mouseMoveEventArguments.NewPosition);

                Vector3 deltaWorldMouse = newWorldPosition - lastWorldPosition;

                Vector3 newGroundSketchCameraPosition = cam.transform.position + new Vector3(-deltaWorldMouse.x, 0, deltaWorldMouse.z) * 2;

                // if (newGroundSketchCameraPosition.x > 1000) newGroundSketchCameraPosition.x = 1000;
                // if (newGroundSketchCameraPosition.x < -1000) newGroundSketchCameraPosition.x = -1000;
                // if (newGroundSketchCameraPosition.z > 1000) newGroundSketchCameraPosition.z = 1000;
                // if (newGroundSketchCameraPosition.z < -1000) newGroundSketchCameraPosition.z = -1000;

                cam.transform.position = newGroundSketchCameraPosition;

                UpdateSketchScreenPosition();
            }
        }

        private void SetFocused(bool isFocusedOn)
        {
            isFocused = isFocusedOn;

            _topViewHeader.Q<VisualElement>(StringConstants.ViewportTopViewActiveIndicatorKey)
                .style.visibility = isFocused ? Visibility.Visible : Visibility.Hidden;
        
            if (!isFocused) return;
        
            sideViewInput.DisableAnyNewObjectPlacement();
        }

        private void OnMouseClickPressed(object sender, UIInput.MouseClickPressedEventArguments mouseClickPressedEventArguments)
        {
            var mousePosition = mouseClickPressedEventArguments.Position;
            var groundPlanUIArea = UIInput.HardCodedLayout.BasicSketchResult.PanelDisplayArea();
            var outlineArea = UIInput.HardCodedLayout.BasicSketchResult;

            if
            (
                mousePosition.x >= groundPlanUIArea.x &&
                mousePosition.x < groundPlanUIArea.x + groundPlanUIArea.width &&
                mousePosition.y >= groundPlanUIArea.y &&
                mousePosition.y < groundPlanUIArea.y + groundPlanUIArea.height
            )
            {
                var mouseButton = mouseClickPressedEventArguments.MouseButton;

                if (mouseButton is UIInput.MouseButton.RightMouseButton or UIInput.MouseButton.MiddleMouseButton)
                    _isPanning = true;
            }

            if
            (
                mousePosition.x >= outlineArea.x &&
                mousePosition.x < outlineArea.x + outlineArea.width &&
                mousePosition.y >= outlineArea.y &&
                mousePosition.y < outlineArea.y + outlineArea.height
            )
            {
                SetFocused(true);
            }
            else
            {
                SetFocused(false);
            }
        }

        private void OnMouseReleased(object sender, UIInput.MouseClickReleasedEventArguments mouseClickReleasedEventArguments)
        {
            var mouseButton = mouseClickReleasedEventArguments.MouseButton;

            if (mouseButton is UIInput.MouseButton.RightMouseButton or UIInput.MouseButton.MiddleMouseButton)
                _isPanning = false;

            UpdateSketchScreenPosition();
        }

        private void UpdateSketchScreenPosition()
        {
            var cameraPosition = cam.transform.position;

            var gridSizeConstructor = Mathf.Log(_inverseZoomLevel, 10);
            var scalar = Mathf.CeilToInt(gridSizeConstructor) - 2;
            var exponent = Mathf.Pow(10, scalar);

            var newPosition = new Vector3
            (
                Mathf.Round(cameraPosition.x / exponent) * exponent,
                0,
                Mathf.Round(cameraPosition.z / exponent) * exponent
            );

            grid.position = newPosition;
        }

        private void OnSketchScreenChange(GeometryChangedEvent geometryChangedEvent)
        {
            var outlineScreen = UIInput.HardCodedLayout.BasicSketchResult.PanelDisplayArea();

            // Window size independent camera scaling
            var widthFactor = outlineScreen.width > 0 ? (float)outlineScreen.width / outlineScreen.width * _zoomLevel * 2 : 0;

            cam.orthographicSize = Mathf.Clamp(outlineScreen.height / widthFactor, minMaxCamOrthoSize.x, minMaxCamOrthoSize.y);
        }
    }
}