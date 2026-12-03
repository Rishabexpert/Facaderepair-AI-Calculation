using System;
using PrimeTween;
using ShaderRevamp.Scripts.Localization;
using UIInputExtentions;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShaderRevamp.Scripts.Frontend.SideView
{
    /// <summary>
    /// Frontend class handling the view (Zoom, pan, etc.) for side (Facade) view.
    /// </summary>
    public class SideView : MonoBehaviour
    {
        [SerializeField] public Camera cam;
        [SerializeField] private UIDocument uiDocument;
    
        [SerializeField] private HierarchyInspectorView hierarchyInspectorView;

        [SerializeField] private float initialZoomLevel = 100f;
        [SerializeField] public Vector2 minMaxCamOrthoSize = new(0.1f, 20);
        [SerializeField] internal Vector3 defaultCamWorldPos;
        
        private bool IsFocused {get; set;}
        
        private TopView.TopView _topView;

        private int _highlightedWallSegmentIndex;
        private int _highlightedRectCutoutIndex;

        private TemplateContainer _sideViewHeader;
        private TemplateContainer _topViewHeader;
    
        private VisualElement _compassRoseElement;
    
        private float _zoomLevel;

        private bool _isPanning;

        private bool _isInitialized;
        
        private void Awake() => _topView = GetComponent<TopView.TopView>();

        private void Start()
        {
            // Subscribe to the hover event
            hierarchyInspectorView.OnWallHover += OnWallHovered;
            hierarchyInspectorView.OnWallHoverExit += OnWallHoverExit;
        
            hierarchyInspectorView.OnRectCutoutHoverEnter += OnRectCutoutHovered;
            hierarchyInspectorView.OnRectCutoutHoverExit += OnRectCutoutHoverExit;
            
            hierarchyInspectorView.OnMotionJointHoverEnter += OnMotionJointHovered;
            hierarchyInspectorView.OnMotionJointHoverExit += OnMotionJointHoverExit;
            
            hierarchyInspectorView.OnRefGridLineHoverEnter += OnRefGridLineHovered;
            hierarchyInspectorView.OnRefGridLineHoverExit += OnRefGridLineHoverExit;
        }

        private void OnDestroy()
        {
            hierarchyInspectorView.OnWallHover -= OnWallHovered;
            hierarchyInspectorView.OnWallHoverExit -= OnWallHoverExit;
        
            hierarchyInspectorView.OnRectCutoutHoverEnter -= OnRectCutoutHovered;
            hierarchyInspectorView.OnRectCutoutHoverExit -= OnRectCutoutHoverExit;
            
            hierarchyInspectorView.OnMotionJointHoverEnter -= OnMotionJointHovered;
            hierarchyInspectorView.OnMotionJointHoverExit -= OnMotionJointHoverExit;
            
            hierarchyInspectorView.OnRefGridLineHoverEnter -= OnRefGridLineHovered;
            hierarchyInspectorView.OnRefGridLineHoverExit -= OnRefGridLineHoverExit;
        }

        private void OnEnable()
        {
            if (!UIInput.IsReady)
                UIInput.UIInputReady += OnUIInputReady;
            else
                OnUIInputReady(null, EventArgs.Empty);
        }

        public void SetObjectPlacementContextLabel(bool activate, string label = null)
        {
            uiDocument.rootVisualElement.Q<Label>(StringConstants.ViewportSideViewContextModeKey).style.display 
                = activate ? DisplayStyle.Flex : DisplayStyle.None;
        
            uiDocument.rootVisualElement.Q<Label>(StringConstants.ViewportSideViewContextModeKey).text = label;
        }
    
        public void SetMotionJointPlacementLooseModeContextLabel(bool activate) =>
            uiDocument.rootVisualElement.Q<Label>(StringConstants.ViewportSideViewMotionJointLooseModeLabelKey).style.display 
                = activate ? DisplayStyle.Flex : DisplayStyle.None;
    
        private void OnWallHovered(int wallIndex)
        {
            if (!IsFocused) return;
        
            _highlightedWallSegmentIndex = wallIndex;
        
            // var brickWalls = FindObjectsByType<UnityWallSegment>(FindObjectsSortMode.None)
            //     .OrderBy(t => t.transform.GetSiblingIndex()).ToList();

            // var allChildBricks = brickWalls[_highlightedWallSegmentIndex].GetComponentsInChildren<UnityBrick>();

            // foreach (var brick in allChildBricks)
            //     brick.SetHighlightState(true);
        }
    
        private void OnWallHoverExit()
        {
            if (!IsFocused) return;

            // var brickWalls = FindObjectsByType<UnityWallSegment>(FindObjectsSortMode.None)
            //     .OrderBy(t => t.transform.GetSiblingIndex()).ToList();

            // var allChildBricks = brickWalls[_highlightedWallSegmentIndex].GetComponentsInChildren<UnityBrick>();

            // foreach (var brick in allChildBricks)
            //     brick.SetHighlightState(false);
        }
    
        private static void OnRectCutoutHovered(UnityRectCutout rectCutout)
        {
            if (ProjectSettingsView.IsVisible)
                return;
            rectCutout.SetHighlighted(true);
        }
    
        private static void OnRectCutoutHoverExit(UnityRectCutout rectCutout)
        {
            rectCutout.SetHighlighted(false);
        }
        
        private static void OnMotionJointHovered(UnityMotionJoint motionJoint)
        {
            if (ProjectSettingsView.IsVisible)
                return;
            motionJoint.SetHighlighted(true);
        }
    
        private static void OnMotionJointHoverExit(UnityMotionJoint motionJoint)
        {
            motionJoint.SetHighlighted(false);
        }
        
        private static void OnRefGridLineHovered(UnityReferenceGridLine referenceGridLine)
        {
            if (ProjectSettingsView.IsVisible)
                return;
            referenceGridLine.SetHighlighted(true);
        }
    
        private static void OnRefGridLineHoverExit(UnityReferenceGridLine referenceGridLine)
        {
            referenceGridLine.SetHighlighted(false);
        }

        private void OnUIInputReady(object sender, EventArgs eventArgs)
        {
            var parent = UIInput.HardCodedLayout.TopView_SideViewElement.Q<VisualElement>(StringConstants.ViewportTabsHeadingContainerKey);
        
            _sideViewHeader = UIInput.ActivePanelHeaderAsset.Instantiate();
            _topViewHeader = UIInput.PanelHeaderAsset.Instantiate();

            _sideViewHeader.Q<Label>().text = LocalizationManager.LocalizationData.sideView;
            _topViewHeader.Q<Label>().text = LocalizationManager.LocalizationData.topView;

            parent.Insert(0, _sideViewHeader);
            parent.Insert(0, _topViewHeader);

            _topViewHeader.RegisterCallback<MouseDownEvent>(OnGroundPlanClicked);
        
            _compassRoseElement = uiDocument.rootVisualElement.Q<VisualElement>(StringConstants.CompassRoseKey);

            UIInput.HardCodedLayout.TopView_SideViewElement.RegisterCallback<GeometryChangedEvent>(OnResultScreenChange);

            UIInput.MouseClickPressed += OnMouseClickPressed;
            UIInput.MouseClickReleased += OnMouseReleased;
            UIInput.MouseMove += OnMouseMoved;

            UIInput.MouseScrolled += OnMouseScrolled;

            SetFocused(true);

            if (!_isInitialized)
            {
                _zoomLevel = initialZoomLevel;

                OnMouseScrolled(null, new UIInput.MouseScrolledEventArguments(0));
            }

            OnResultScreenChange(new GeometryChangedEvent());
            _isInitialized = true;
        }

        private void OnGroundPlanClicked(MouseDownEvent mouseDownEvent)
        {
            var parent = UIInput.HardCodedLayout.TopView_SideViewElement.Q<VisualElement>(StringConstants.ViewportTabsHeadingContainerKey);

            _topViewHeader.UnregisterCallback<MouseDownEvent>(OnGroundPlanClicked);

            parent.Remove(_sideViewHeader);
            parent.Remove(_topViewHeader);

            UIInput.HardCodedLayout.TopView_SideViewElement.UnregisterCallback<GeometryChangedEvent>(OnResultScreenChange);

            UIInput.MouseClickPressed -= OnMouseClickPressed;
            UIInput.MouseClickReleased -= OnMouseReleased;
            UIInput.MouseMove -= OnMouseMoved;

            UIInput.MouseScrolled -= OnMouseScrolled;

            enabled = false;
            _topView.enabled = true;
            
            _ = Tween.Position(cam.transform, _topView.defaultCamWorldPos, 0.15f);
        
            HierarchyInspectorView.ClearInspectorEmptyGlobal();
            
            InterfaceManager.Instance.ToggleFacadeView(false);
        
            _compassRoseElement.style.display = DisplayStyle.Flex;
        }

        private void OnMouseScrolled(object sender, UIInput.MouseScrolledEventArguments mouseScrolledEventArguments)
        {
            if (!IsFocused || !enabled || BomView.IsPointerOverScrollView) return;

            int scrollDirection = mouseScrolledEventArguments.AmountScrolled;

            if (scrollDirection > 0 && _zoomLevel < 100000) _zoomLevel *= 1.1f;
            if (scrollDirection < 0 && _zoomLevel > 1f) _zoomLevel /= 1.1f;

            OnResultScreenChange(new GeometryChangedEvent());
        }

        private void OnMouseMoved(object sender, UIInput.MouseMoveEventArguments mouseMoveEventArguments)
        {
            if (!_isPanning) return;

            var lastWorldPosition = cam.ScreenToWorldPoint((Vector2)mouseMoveEventArguments.LastPosition);
            var newWorldPosition = cam.ScreenToWorldPoint((Vector2)mouseMoveEventArguments.NewPosition);

            var deltaWorldMouse = newWorldPosition - lastWorldPosition;

            var newGroundSketchCameraPosition = cam.transform.position + new Vector3(-deltaWorldMouse.x, 0, deltaWorldMouse.z) * 2;

            // if (newGroundSketchCameraPosition.x > 1000) newGroundSketchCameraPosition.x = 1000;
            // if (newGroundSketchCameraPosition.x < -1000) newGroundSketchCameraPosition.x = -1000;
            // if (newGroundSketchCameraPosition.z > 1000) newGroundSketchCameraPosition.z = 1000;
            // if (newGroundSketchCameraPosition.z < -1000) newGroundSketchCameraPosition.z = -1000;

            cam.transform.position = newGroundSketchCameraPosition;
        }

        private void SetFocused(bool isFocused)
        {
            IsFocused = isFocused;

            _sideViewHeader.Q<VisualElement>(StringConstants.ViewportTopViewActiveIndicatorKey).style.visibility = isFocused ? Visibility.Visible : Visibility.Hidden;
        }
    
        private void OnMouseClickPressed(object sender, UIInput.MouseClickPressedEventArguments mouseClickPressedEventArguments)
        {
            Vector2Int mousePosition = mouseClickPressedEventArguments.Position;
            RectInt groundPlanUIArea = UIInput.HardCodedLayout.BasicSketchResult.PanelDisplayArea();
            RectInt groundSketchArea = UIInput.HardCodedLayout.BasicSketchResult;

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
                mousePosition.x >= groundSketchArea.x &&
                mousePosition.x < groundSketchArea.x + groundSketchArea.width &&
                mousePosition.y >= groundSketchArea.y &&
                mousePosition.y < groundSketchArea.y + groundSketchArea.height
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
        }

        private void OnResultScreenChange(GeometryChangedEvent geometryChangedEvent)
        {
            var outlineScreen = UIInput.HardCodedLayout.BasicSketchResult.PanelDisplayArea();

            // Window size independent camera scaling
            var widthFactor = outlineScreen.width > 0 ? (float)outlineScreen.width / outlineScreen.width * _zoomLevel * 2 : 0;

            cam.orthographicSize = Mathf.Clamp(outlineScreen.height / widthFactor, minMaxCamOrthoSize.x, minMaxCamOrthoSize.y);
        }
    }
}