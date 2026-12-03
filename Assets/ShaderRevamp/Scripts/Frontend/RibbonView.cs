using System;
using System.Linq;
using ShaderRevamp.Scripts.Frontend.SideView;
using ShaderRevamp.Scripts.Localization;
using UnityEngine;
using UnityEngine.UIElements;
using WindowsImport.User32;
using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts.Frontend
{
    /// <summary>
    /// Handles input events for top ribbon view on UI.
    /// </summary>
    public class RibbonView : MonoBehaviour
    {
        #region Fields & References

        [SerializeField] private TopViewManager topViewManager;
        [SerializeField] private LocalizationManager localizationManager;
        
        [SerializeField] private UIDocument uIDocument;
        
        [SerializeField] private MainProgram mainProgram;
        [SerializeField] private SideViewInput sideViewInput;
        
        [SerializeField] private string websiteURL;

        [SerializeField] private Color normalButtonColor;
        [SerializeField] private Color highlightButtonColor;
        [SerializeField] private Color pressedButtonColor;
        
        private BrickWallFacadeManager _wallFacadeManager;
        private InterfaceManager _interfaceManager;

        private TopView.TopView _topView;
        private SideView.SideView _sideView;
        private ProjectSettingsView _projectSettingsPopup;
    
        private Button _newButton;
        private Button _loadButton;
        private Button _saveButton;
    
        private Button _projectConfigurationButton;

        private Button _motionJointButton;
        private Button _rectCutoutButton;
        private Button _pitchCutoutButton;
        
        private Button _horizontalGridLineButton;
        private Button _verticalGridLineButton;

        private Label _designFileNameLabel;
    
        private VisualElement _newButtonHoverIcon;
        private VisualElement _loadButtonHoverIcon;
        private VisualElement _saveButtonHoverIcon;
        private VisualElement _projectConfigurationButtonHoverIcon;
        private VisualElement _motionJointModeButtonHoverIcon;
        private VisualElement _rectCutoutModeButtonHoverIcon;
        private VisualElement _pitchCutoutModeButtonHoverIcon;
        private VisualElement _horizontalGridLineModeButtonHoverIcon;
        private VisualElement _verticalGridLineModeButtonHoverIcon;
        
        private VisualElement _clickableLogoIcon;

        private VisualElement _newButtonToolTip;
        private VisualElement _loadButtonToolTip;
        private VisualElement _saveButtonToolTip;
        private VisualElement _settingsButtonToolTip;
        private VisualElement _motionJointModeButtonToolTip;
        private VisualElement _rectCutoutModeButtonToolTip;
        private VisualElement _pitchCutoutModeButtonToolTip;
        private VisualElement _horizontalGridLineModeButtonToolTip;
        private VisualElement _verticalGridLineModeButtonToolTip;

        #endregion Fields & References
    
        #region Methods

        private void Awake()
        {
            _topView = GetComponent<TopView.TopView>();
            _sideView = GetComponent<SideView.SideView>();
            _projectSettingsPopup = GetComponent<ProjectSettingsView>();
        }

        private void Start()
        {
            _wallFacadeManager = BrickWallFacadeManager.Instance;
            _interfaceManager = InterfaceManager.Instance;
            
            var root = uIDocument.rootVisualElement;
        
            _newButtonHoverIcon = root.Q<VisualElement>(StringConstants.TopToolbarNewDesignButtonIconKey);
            _loadButtonHoverIcon = root.Q<VisualElement>(StringConstants.TopToolbarLoadDesignButtonIconKey);
            _saveButtonHoverIcon = root.Q<VisualElement>(StringConstants.TopToolbarSaveDesignButtonIconKey);
            _projectConfigurationButtonHoverIcon = root.Q<VisualElement>(StringConstants.TopToolbarProjectSettingsButtonIconKey);
            _motionJointModeButtonHoverIcon = root.Q<VisualElement>(StringConstants.TopToolbarMotionJointModeButtonIconKey);
            _rectCutoutModeButtonHoverIcon = root.Q<VisualElement>(StringConstants.TopToolbarCutoutModeButtonIconKey);
            _pitchCutoutModeButtonHoverIcon = root.Q<VisualElement>(StringConstants.TopToolbarPitchCutoutModeButtonIconKey);
            _horizontalGridLineModeButtonHoverIcon = root.Q<VisualElement>(StringConstants.TopToolbarHorizontalGridLineModeButtonIconKey);
            _verticalGridLineModeButtonHoverIcon = root.Q<VisualElement>(StringConstants.TopToolbarVerticalGridLineModeButtonIconKey);
            
            _clickableLogoIcon = root.Q<VisualElement>(StringConstants.TopToolbarClickableLogoKey);
        
            _newButtonToolTip = root.Q<VisualElement>(StringConstants.TopToolbarNewDesignTooltipKey);
            _loadButtonToolTip = root.Q<VisualElement>(StringConstants.TopToolbarLoadDesignTooltipKey);
            _saveButtonToolTip = root.Q<VisualElement>(StringConstants.TopToolbarSaveDesignTooltipKey);
            _settingsButtonToolTip = root.Q<VisualElement>(StringConstants.TopToolbarProjectSettingsTooltipKey);
            _motionJointModeButtonToolTip = root.Q<VisualElement>(StringConstants.TopToolbarMotionJointModeTooltipKey);
            _rectCutoutModeButtonToolTip = root.Q<VisualElement>(StringConstants.TopToolbarRectCutoutModeTooltipKey);
            _pitchCutoutModeButtonToolTip = root.Q<VisualElement>(StringConstants.TopToolbarPitchCutoutModeTooltipKey);
            _horizontalGridLineModeButtonToolTip = root.Q<VisualElement>(StringConstants.TopToolbarHorizontalGridLineModeTooltipKey);
            _verticalGridLineModeButtonToolTip = root.Q<VisualElement>(StringConstants.TopToolbarVerticalGridLineModeTooltipKey);
        
            // Load save section.
            _newButton = root.Q<Button>(StringConstants.TopToolbarNewDesignButtonKey);
            _newButton.RegisterCallback<ClickEvent>(OnNewProjectClick);
            _newButtonHoverIcon.RegisterCallback<MouseEnterEvent>(ShowNewDesignButtonTooltipVisibility);
            _newButtonHoverIcon.RegisterCallback<MouseOutEvent>(HideNewDesignButtonTooltipVisibility);
        
            _loadButton = root.Q<Button>(StringConstants.TopToolbarLoadDesignButtonKey);
            _loadButton.RegisterCallback<ClickEvent>(OnLoadProjectClick);
            _loadButtonHoverIcon.RegisterCallback<MouseEnterEvent>(ShowLoadDesignButtonTooltipVisibility);
            _loadButtonHoverIcon.RegisterCallback<MouseOutEvent>(HideLoadDesignButtonTooltipVisibility);
        
            _saveButton = root.Q<Button>(StringConstants.TopToolbarSaveDesignButtonKey);
            _saveButton.RegisterCallback<ClickEvent>(OnSaveProjectClick);
            _saveButtonHoverIcon.RegisterCallback<MouseEnterEvent>(ShowSaveDesignButtonTooltipVisibility);
            _saveButtonHoverIcon.RegisterCallback<MouseOutEvent>(HideSaveDesignButtonTooltipVisibility);
        
            // Project Configuration.
            _projectConfigurationButton = root.Q<Button>(StringConstants.TopToolbarProjectSettingsButtonKey);
            _projectConfigurationButton.RegisterCallback<ClickEvent>(OnProjectConfigurationClick);
            _projectConfigurationButtonHoverIcon.RegisterCallback<MouseEnterEvent>(ShowSettingsButtonTooltipVisibility);
            _projectConfigurationButtonHoverIcon.RegisterCallback<MouseOutEvent>(HideSettingsButtonTooltipVisibility);
        
            // Wall manipulation modes.
            _motionJointButton = root.Q<Button>(StringConstants.TopToolbarMotionJointModeButtonKey);
            _motionJointButton.RegisterCallback<ClickEvent>(OnMotionJointModeClick);
            _motionJointModeButtonHoverIcon.RegisterCallback<MouseEnterEvent>(ShowMotionJointModeButtonTooltipVisibility);
            _motionJointModeButtonHoverIcon.RegisterCallback<MouseOutEvent>(HideMotionJointModeButtonTooltipVisibility);
        
            _rectCutoutButton = root.Q<Button>(StringConstants.TopToolbarCutoutModeButtonKey);
            _rectCutoutButton.RegisterCallback<ClickEvent>(OnRectCutoutModeClick);
            _rectCutoutModeButtonHoverIcon.RegisterCallback<MouseEnterEvent>(ShowRectCutoutModeButtonTooltipVisibility);
            _rectCutoutModeButtonHoverIcon.RegisterCallback<MouseOutEvent>(HideRectCutoutModeButtonTooltipVisibility);
            
            _pitchCutoutButton = root.Q<Button>(StringConstants.TopToolbarPitchCutoutModeButtonKey);
            _pitchCutoutButton.RegisterCallback<ClickEvent>(OnPitchCutoutModeClick);
            _pitchCutoutModeButtonHoverIcon.RegisterCallback<MouseEnterEvent>(ShowPitchCutoutModeButtonTooltipVisibility);
            _pitchCutoutModeButtonHoverIcon.RegisterCallback<MouseOutEvent>(HidePitchCutoutModeButtonTooltipVisibility);
            
            _horizontalGridLineButton = root.Q<Button>(StringConstants.TopToolbarHorizontalGridLineModeButtonKey);
            _horizontalGridLineButton.RegisterCallback<ClickEvent>(OnHorizontalGridLineModeClick);
            _horizontalGridLineModeButtonHoverIcon.RegisterCallback<MouseEnterEvent>(ShowHorizontalGridLineButtonTooltipVisibility);
            _horizontalGridLineModeButtonHoverIcon.RegisterCallback<MouseOutEvent>(HideHorizontalGridLineButtonTooltipVisibility);
            
            _verticalGridLineButton = root.Q<Button>(StringConstants.TopToolbarVerticalGridLineModeButtonKey);
            _verticalGridLineButton.RegisterCallback<ClickEvent>(OnVerticalGridLineModeClick);
            _verticalGridLineModeButtonHoverIcon.RegisterCallback<MouseEnterEvent>(ShowVerticalGridLineButtonTooltipVisibility);
            _verticalGridLineModeButtonHoverIcon.RegisterCallback<MouseOutEvent>(HideVerticalGridLineButtonTooltipVisibility);
            
            // Make logo clickable.
            _clickableLogoIcon.RegisterCallback<ClickEvent>(OnLogoClick);
        
            _designFileNameLabel = root.Q<Label>(StringConstants.HierarchyDesignNameKey);
        }

        private void OnDisable()
        {
            _newButton.UnregisterCallback<ClickEvent>(OnNewProjectClick);
            _loadButton.UnregisterCallback<ClickEvent>(OnLoadProjectClick);
            _saveButton.UnregisterCallback<ClickEvent>(OnSaveProjectClick);
            _projectConfigurationButton.UnregisterCallback<ClickEvent>(OnProjectConfigurationClick);
            _motionJointButton.UnregisterCallback<ClickEvent>(OnMotionJointModeClick);
            _rectCutoutButton.UnregisterCallback<ClickEvent>(OnRectCutoutModeClick);
            _pitchCutoutButton.UnregisterCallback<ClickEvent>(OnPitchCutoutModeClick);
            _horizontalGridLineButton.UnregisterCallback<ClickEvent>(OnHorizontalGridLineModeClick);
            _verticalGridLineButton.UnregisterCallback<ClickEvent>(OnVerticalGridLineModeClick);
            _clickableLogoIcon.UnregisterCallback<ClickEvent>(OnLogoClick);
        }
    
        internal void OnNewProjectClick(ClickEvent evt)
        {
            TopViewManager.IsCreatingNewDesign = true;
            MainProgram.DeleteWallSegmentElements(BrickWallFacadeManager.Instance.Walls);
            TopViewManager.IsCreatingNewDesign = false;
            
            _designFileNameLabel.text = LocalizationManager.LocalizationData.hierarchyDesignUnsaved;
        }

        private void OnLoadProjectClick(ClickEvent evt)
        {
            try
            {
                _designFileNameLabel.text = mainProgram.LoadAndGenerateDesign();
            }
            catch (Exception e)
            {
                User32.MessageBox
                (
                    LocalizationManager.LocalizationData.loadDesignErrorCorruptDesignMessage,
                    LocalizationManager.LocalizationData.loadDesignError,
                    User32.MessageBoxType.WARNING
                );
                Debug.LogError($"Error while loading design: {e.Message}");
            }
        }

        public void OnSaveProjectClick(ClickEvent evt)
        {
            try
            {
                if (ProjectSettingsView.IsVisible) return;

                if (_wallFacadeManager.Walls.Count < 1)
                {
                    User32.MessageBox
                    (
                        LocalizationManager.LocalizationData.saveDesignErrorEmptyDesignMessage,
                        LocalizationManager.LocalizationData.saveDesignError,
                        User32.MessageBoxType.WARNING
                    );
                    return;
                }
        
                _designFileNameLabel.text = FileDataSerializer.SaveDesignToFile(
                    _wallFacadeManager.Walls.Select(w => w.WallData).ToList(),
                    LocalizationManager.LocalizationData.hierarchyDesignUnsaved,
                    LocalizationManager.LocalizationData.defaultDesignFileName,
                    LocalizationManager.LocalizationData.designConfiguration,
                    LocalizationManager.LocalizationData.saveDesign);
            }
            catch (Exception e)
            {
                User32.MessageBox
                (
                    LocalizationManager.LocalizationData.saveDesignInvalidStateMessage,
                    LocalizationManager.LocalizationData.saveDesignError,
                    User32.MessageBoxType.WARNING
                );
                Debug.LogError($"Error while saving current design: {e.Message}");
            }
        }

        private void OnProjectConfigurationClick(ClickEvent evt) =>
            _projectSettingsPopup.SetProjectSettingsVisibility(true);

        private void OnMotionJointModeClick(ClickEvent evt) => OnSideViewPlacementModeButtons(InteractionMode.PlaceMotionJoint);

        private void OnRectCutoutModeClick(ClickEvent evt) => OnSideViewPlacementModeButtons(InteractionMode.PlaceRectangularCutout);
        
        private void OnPitchCutoutModeClick(ClickEvent evt) => OnSideViewPlacementModeButtons(InteractionMode.PlacePitchCutout);
        
        private void OnHorizontalGridLineModeClick(ClickEvent evt) => OnSideViewPlacementModeButtons(InteractionMode.PlaceHorizontalGridLine);

        private void OnVerticalGridLineModeClick(ClickEvent evt) => OnSideViewPlacementModeButtons(InteractionMode.PlaceVerticalGridLine);

        private void OnSideViewPlacementModeButtons(InteractionMode mode)
        {
            sideViewInput.SetRectCutoutMode(mode == InteractionMode.PlaceRectangularCutout && _interfaceManager.CurrentPlacementMode != InteractionMode.PlaceRectangularCutout);
            sideViewInput.SetPitchCutoutMode(mode == InteractionMode.PlacePitchCutout && _interfaceManager.CurrentPlacementMode != InteractionMode.PlacePitchCutout);
            sideViewInput.SetMotionJointMode(mode == InteractionMode.PlaceMotionJoint && _interfaceManager.CurrentPlacementMode != InteractionMode.PlaceMotionJoint);
            sideViewInput.SetHorizontalReferenceGridLineMode(mode == InteractionMode.PlaceHorizontalGridLine && _interfaceManager.CurrentPlacementMode != InteractionMode.PlaceHorizontalGridLine);
            sideViewInput.SetVerticalReferenceGridLineMode(mode == InteractionMode.PlaceVerticalGridLine && _interfaceManager.CurrentPlacementMode != InteractionMode.PlaceVerticalGridLine);

            SetRectCutoutButtonVisualState(mode == InteractionMode.PlaceRectangularCutout);
            SetPitchCutoutButtonVisualState(mode == InteractionMode.PlacePitchCutout);
            SetMotionJointButtonVisualState(mode == InteractionMode.PlaceMotionJoint);
            SetHorizontalGridLineButtonVisualState(mode == InteractionMode.PlaceHorizontalGridLine);
            SetVerticalGridLineButtonVisualState(mode == InteractionMode.PlaceVerticalGridLine);
            
            SwitchToSideView();
            
            _interfaceManager.SetInteractionMode(mode);
            
            // InspectorViewUI.ClearInspectorGlobal();
        }

        private void OnLogoClick(ClickEvent evt)
        {
            Application.OpenURL(websiteURL);
            _interfaceManager.SetInteractionMode(InteractionMode.None);
        }

        
        
        public void SetMotionJointButtonVisualState(bool pressed) => 
            _motionJointButton.style.backgroundColor = pressed ? pressedButtonColor : normalButtonColor;
        
        public void SetRectCutoutButtonVisualState(bool pressed) => 
            _rectCutoutButton.style.backgroundColor = pressed ? pressedButtonColor : normalButtonColor;
    
        public void SetPitchCutoutButtonVisualState(bool pressed) => 
            _pitchCutoutButton.style.backgroundColor = pressed ? pressedButtonColor : normalButtonColor;
        
        public void SetHorizontalGridLineButtonVisualState(bool pressed) => 
            _horizontalGridLineButton.style.backgroundColor = pressed ? pressedButtonColor : normalButtonColor;
        
        public void SetVerticalGridLineButtonVisualState(bool pressed) => 
            _verticalGridLineButton.style.backgroundColor = pressed ? pressedButtonColor : normalButtonColor;
    
        // Tooltips
        private void ShowNewDesignButtonTooltipVisibility(MouseEnterEvent enterEvent) =>
            _newButtonToolTip.style.display = DisplayStyle.Flex;
    
        private void ShowLoadDesignButtonTooltipVisibility(MouseEnterEvent enterEvent) =>
            _loadButtonToolTip.style.display = DisplayStyle.Flex;
    
        private void ShowSaveDesignButtonTooltipVisibility(MouseEnterEvent enterEvent) =>
            _saveButtonToolTip.style.display = DisplayStyle.Flex;
    
        private void ShowSettingsButtonTooltipVisibility(MouseEnterEvent enterEvent) =>
            _settingsButtonToolTip.style.display = DisplayStyle.Flex;
    
        private void ShowMotionJointModeButtonTooltipVisibility(MouseEnterEvent enterEvent) =>
            _motionJointModeButtonToolTip.style.display = DisplayStyle.Flex;
    
        private void ShowRectCutoutModeButtonTooltipVisibility(MouseEnterEvent enterEvent) =>
            _rectCutoutModeButtonToolTip.style.display = DisplayStyle.Flex;
        
        private void ShowPitchCutoutModeButtonTooltipVisibility(MouseEnterEvent enterEvent) =>
            _pitchCutoutModeButtonToolTip.style.display = DisplayStyle.Flex;
        
        private void ShowHorizontalGridLineButtonTooltipVisibility(MouseEnterEvent enterEvent) =>
            _horizontalGridLineModeButtonToolTip.style.display = DisplayStyle.Flex;
        
        private void ShowVerticalGridLineButtonTooltipVisibility(MouseEnterEvent enterEvent) =>
            _verticalGridLineModeButtonToolTip.style.display = DisplayStyle.Flex;
    
        private void HideNewDesignButtonTooltipVisibility(MouseOutEvent outEvent) =>
            _newButtonToolTip.style.display = DisplayStyle.None;
    
        private void HideLoadDesignButtonTooltipVisibility(MouseOutEvent outEvent) =>
            _loadButtonToolTip.style.display = DisplayStyle.None;
    
        private void HideSaveDesignButtonTooltipVisibility(MouseOutEvent outEvent) =>
            _saveButtonToolTip.style.display = DisplayStyle.None;
    
        private void HideSettingsButtonTooltipVisibility(MouseOutEvent outEvent) =>
            _settingsButtonToolTip.style.display = DisplayStyle.None;
    
        private void HideMotionJointModeButtonTooltipVisibility(MouseOutEvent outEvent) =>
            _motionJointModeButtonToolTip.style.display = DisplayStyle.None;
    
        private void HideRectCutoutModeButtonTooltipVisibility(MouseOutEvent outEvent) =>
            _rectCutoutModeButtonToolTip.style.display = DisplayStyle.None;
        
        private void HidePitchCutoutModeButtonTooltipVisibility(MouseOutEvent outEvent) =>
            _pitchCutoutModeButtonToolTip.style.display = DisplayStyle.None;
        
        private void HideHorizontalGridLineButtonTooltipVisibility(MouseOutEvent enterEvent) =>
            _horizontalGridLineModeButtonToolTip.style.display = DisplayStyle.None;
        
        private void HideVerticalGridLineButtonTooltipVisibility(MouseOutEvent enterEvent) =>
            _verticalGridLineModeButtonToolTip.style.display = DisplayStyle.None;
        
        private void SwitchToSideView()
        {
            if (_sideView.enabled) return;
            _topView.SideViewHeader.Click();

            _interfaceManager.ToggleFacadeView(true);
        }

        #endregion Methods
    }
}