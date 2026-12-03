using ShaderRevamp.Scripts.Localization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Position = UnityEngine.UIElements.Position;

using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts.Frontend.SideView
{
    /// <summary>
    /// Frontend class handling inputs and limits (Zoom, pan, etc.) for side (Facade) view.
    /// </summary>
    public class SideViewInput : MonoBehaviour
    {
        #region Fields & References

        [SerializeField] private SideView sideView;
        
        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private VisualTreeAsset inputFieldAsset;
        
        [SerializeField] private RibbonView ribbonView;
        
        private InterfaceManager _interfaceManager;
        
        internal TemplateContainer inputFieldInstance;
        
        private bool _controlIsActive;
        
        private VisualElement _root;
        private LocalizationData _localizationData;
        
        /// <summary>
        /// Last mouse hovered on cutout if exists.
        /// </summary>
        private UnityRectCutout _lastHoveredOnRectCutout;
        
        /// <summary>
        /// Last mouse hovered on motion joint if exists.
        /// </summary>
        private UnityMotionJoint _lastHoveredOnMotionJoint;
        
        /// <summary>
        /// Last mouse hovered on ref grid line if exists.
        /// </summary>
        private UnityReferenceGridLine _lastHoveredOnRefGridLine;

        #endregion Fields & References

        private void Awake()
        {
            _interfaceManager = GetComponent<InterfaceManager>();
        }

        private void Start()
        {
            _root = uiDocument.rootVisualElement;
            _localizationData = LocalizationManager.LocalizationData;

            OnSideViewReady();
        }
        
        private void OnSideViewReady()
        {
            HierarchyInspectorView.OnSelectObject.AddListener(DisableAnyNewObjectPlacement);
            
            UIInput.InputActions["Shift"].Enable();
            UIInput.InputActions["Cancel"].Enable();
            UIInput.InputActions["Submit"].Enable();

            // UIInput.InputActions["Shift"].performed += OnShiftPressed;
            // UIInput.InputActions["Shift"].canceled += OnShiftCanceled;
            
            UIInput.InputActions["Cancel"].performed += OnObjectPlacementCanceled;
            UIInput.InputActions["Submit"].performed += OnSubmitPressed;
        }

        public void DisableAnyNewObjectPlacement()
        {
            SetRectCutoutMode(false);
            SetPitchCutoutMode(false);
            SetMotionJointMode(false);
            SetHorizontalReferenceGridLineMode(false);
            SetVerticalReferenceGridLineMode(false);
            RemoveMotionJointLooseInputField();
        }

        private void OnDestroy()
        {
            HierarchyInspectorView.OnSelectObject.RemoveListener(() => { SetRectCutoutMode(false);});
            HierarchyInspectorView.OnSelectObject.RemoveListener(() => { SetPitchCutoutMode(false);});
            HierarchyInspectorView.OnSelectObject.RemoveListener(() => { SetHorizontalReferenceGridLineMode(false);});
            HierarchyInspectorView.OnSelectObject.RemoveListener(() => { SetVerticalReferenceGridLineMode(false);});
            
            UIInput.InputActions["Shift"].Disable();
            UIInput.InputActions["Cancel"].Disable();
            UIInput.InputActions["Submit"].Disable();

            // UIInput.InputActions["Shift"].performed -= OnShiftPressed;
            // UIInput.InputActions["Shift"].canceled -= OnShiftCanceled;
            
            UIInput.InputActions["Cancel"].performed -= OnObjectPlacementCanceled;
            UIInput.InputActions["Submit"].performed -= OnSubmitPressed;
        }

        public void ClearLastHoveredCutoutAndMotionJoint()
        {
            if (_lastHoveredOnRectCutout != null)
            {
                _lastHoveredOnRectCutout.SetHighlighted(false);
                _lastHoveredOnRectCutout = null;
            }

            if (_lastHoveredOnMotionJoint != null)
            {
                _lastHoveredOnMotionJoint.SetHighlighted(false);
                _lastHoveredOnMotionJoint = null;
            }
            
            if (_lastHoveredOnRefGridLine != null)
            {
                _lastHoveredOnRefGridLine.SetHighlighted(false);
                _lastHoveredOnRefGridLine = null;
            }
        }

        public void SetRectCutoutMode(bool activate)
        {
            if (!sideView) return;
            
            if (!_localizationData)
                _localizationData = LocalizationManager.LocalizationData;

            sideView.SetObjectPlacementContextLabel(activate, _localizationData.rectCutoutMode);
            
            ribbonView.SetRectCutoutButtonVisualState(activate);
        }

        public void SetPitchCutoutMode(bool activate)
        {
            if (!sideView) return;

            sideView.SetObjectPlacementContextLabel(activate, _localizationData.rectCutoutMode);
            
            ribbonView.SetPitchCutoutButtonVisualState(activate);
        }
        
        public void SetHorizontalReferenceGridLineMode(bool activate)
        {
            if (!sideView) return;
            sideView.SetObjectPlacementContextLabel(activate,  $"{_localizationData.horizontal} {_localizationData.referenceGridLine}");
            ribbonView.SetHorizontalGridLineButtonVisualState(activate);
        }
        
        public void SetVerticalReferenceGridLineMode(bool activate)
        {
            if (!sideView) return;
            sideView.SetObjectPlacementContextLabel(activate,  $"{_localizationData.vertical} {_localizationData.referenceGridLine}");
            ribbonView.SetVerticalGridLineButtonVisualState(activate);
        }

        public void SetMotionJointMode(bool activate)
        {
            if (!sideView) return;
            
            sideView.SetObjectPlacementContextLabel(activate, _localizationData.motionJointMode);
            sideView.SetMotionJointPlacementLooseModeContextLabel(activate);
            
            if (activate)
                sideView.SetMotionJointPlacementLooseModeContextLabel(false);
            
            ribbonView.SetMotionJointButtonVisualState(activate);
        }
        
        internal bool IsMouseOverUI()
        {
            // If we are clicking over the inspector or project settings dialog, return.
            if (ProjectSettingsView.IsVisible
                || HierarchyInspectorView.IsHoveringInspector
                || HierarchyInspectorView.IsHoveringHierarchy
                || HierarchyInspectorView.IsHoveringRibbon
                || HierarchyInspectorView.IsHoveringBom
                || !sideView.enabled) 
                return true;

            // If we are clicking over a cutout, select it.
            if (_lastHoveredOnRectCutout != null)
            {
                HierarchyInspectorView.SelectRectCutoutByUuidGlobal(_lastHoveredOnRectCutout.Data);
                return true;
            }
            
            // If we are clicking over a motion joint, select it.
            if (_lastHoveredOnMotionJoint != null)
            {
                HierarchyInspectorView.SelectMotionJointByUuidGlobal(_lastHoveredOnMotionJoint.Data);
                return true;
            }
            
            if (_lastHoveredOnRefGridLine != null)
            {
                HierarchyInspectorView.SelectRefGridLineByUuidGlobal(_lastHoveredOnRefGridLine.Data);
                return true;
            }

            return false;
        }
        
        private void NewMotionJointLooseFloatFieldChanged(ChangeEvent<float> changeEvent)
        {
            if (ProjectSettingsView.IsVisible) 
                return;
            
            if (_interfaceManager.CurrentPlacementMode == InteractionMode.PlaceMotionJoint)
            {
                _interfaceManager.lastHoverWallMousePositionMm.Item2 = new Vector2(changeEvent.newValue,
                    _interfaceManager.lastHoverWallMousePositionMm.Item2.y);
                
                _interfaceManager.HandleMouseInteraction();
            }
        }

        internal void SetMotionJointLooseInputMode(bool activate)
        {
            if (activate)
            {
                if (ProjectSettingsView.IsVisible || _interfaceManager.CurrentPlacementMode != InteractionMode.PlaceMotionJoint || !sideView.enabled) 
                    return;
            
                inputFieldInstance ??= inputFieldAsset.Instantiate();

                inputFieldInstance.style.position = Position.Absolute;
                inputFieldInstance.style.left = Mouse.current.position.ReadValue().x + 15;
                inputFieldInstance.style.top = Mouse.current.position.ReadValue().y - 17 - 10;

                _root.Add(inputFieldInstance);

                inputFieldInstance.Q<FloatField>().Focus();
            
                var floatField = inputFieldInstance.Q<FloatField>();

                inputFieldInstance.Q<FloatField>().value = (int)_interfaceManager.lastHoverWallMousePositionMm.Item2.x;
            
                if (floatField.panel.focusController.focusedElement != floatField) floatField.Focus();
                floatField.SelectAll();

                floatField.RegisterValueChangedCallback(NewMotionJointLooseFloatFieldChanged);
            
                sideView.SetMotionJointPlacementLooseModeContextLabel(true);
            }
            else
            {
                if (_interfaceManager.CurrentPlacementMode != InteractionMode.None
                    && ProjectSettingsView.IsVisible) 
                    return;
            
                sideView.SetMotionJointPlacementLooseModeContextLabel(false);
                RemoveMotionJointLooseInputField();
            }
        }
        
        internal void RemoveMotionJointLooseInputField()
        {
            if (inputFieldInstance == null) return;
                
            inputFieldInstance.Q<FloatField>().UnregisterValueChangedCallback(NewMotionJointLooseFloatFieldChanged);
            _root.Remove(inputFieldInstance);
            inputFieldInstance = null;
        }

        private void OnSubmitPressed(InputAction.CallbackContext context)
        {
            if (_interfaceManager.CurrentPlacementMode != InteractionMode.None
                && ProjectSettingsView.IsVisible || HierarchyInspectorView.IsHoveringInspector || !sideView.enabled) 
                return;

            _interfaceManager.HandleMouseClick();
        }

        private void OnObjectPlacementCanceled(InputAction.CallbackContext context)
        {
            if (ProjectSettingsView.IsVisible) 
                return;
            
            HierarchyInspectorView.ClearInspectorGlobal();
            
            sideView.SetObjectPlacementContextLabel(false);
            sideView.SetMotionJointPlacementLooseModeContextLabel(false);

            DisableAnyNewObjectPlacement();
        }
    }
}