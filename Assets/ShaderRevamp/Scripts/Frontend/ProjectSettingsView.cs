using System.Collections.Generic;
using System.Linq;
using ShaderRevamp.Scripts.Frontend.SideView;
using ShaderRevamp.Scripts.Frontend.TopView;
using ShaderRevamp.Scripts.Frontend.Utilities;
using ShaderRevamp.Scripts.Localization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using WindowsImport.User32;
using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts.Frontend
{
    /// <summary>
    /// Handles input events for project settings view on UI.
    /// </summary>
    public class ProjectSettingsView : MonoBehaviour
    {
        public static bool IsVisible;
    
        [SerializeField] private UIDocument uIDocument;
        [SerializeField] private TopViewInput topViewInput;
        [SerializeField] private SideViewInput sideViewInput;

        [SerializeField] private Vector2 brickLengthLimitsMm = new(160, 280);
        [SerializeField] private Vector2 brickWidthLimitsMm = new (75, 130);
        [SerializeField] private Vector2 brickHeightLimitsMm = new (40, 80);
        [SerializeField] private Vector2 buttJointWidthLimitsMm = new (5, 15);
        [SerializeField] private Vector2 buildingHeightLimitsMm = new (1000, 100000);
        [SerializeField] private Vector2 motionJointWidthLimitsMm = new (5, 15);
    
        private VisualElement _projectSettingsDialog;
    
        private Vector2Field _brickDimensionsMmField;
        private FloatField _brickThicknessMmField;
        private FloatField _buttJointWidthMmField;
        private FloatField _buildingHeightMmField;
        private FloatField _motionJointWidthMmField;  
        // private EnumField _lintelTypeField;
        private EnumField _revealTypeField;
        private EnumField _layerTypeField;
        private EnumField _standTypeField;

        private Button _applyButton;
        private readonly List<Button> _cancelButtons = new();
    
        private RevealType _revealTypeInitial;
        private LintelType _lintelTypeInitial;
        
        private VisualElement _root;
        private LocalizationData _localizationData;
        
        public void Start()
        {
            _localizationData = LocalizationManager.LocalizationData;
            _root = uIDocument.rootVisualElement;
            
            UIInput.InputActions["Cancel"].Enable();
            UIInput.InputActions["Cancel"].performed += OnObjectPlacementCanceled;
        
            // Cache field references
            _projectSettingsDialog = _root.Q<VisualElement>(StringConstants.ProjectSettingsDialogKey);
        
            VectorFieldCustomizer.CustomizeVector3Field(_root,
                StringConstants.ProjectSettingsBrickDimensionsKey, _localizationData.length,
                _localizationData.width,
                _localizationData.height,
                45);
        
            _brickDimensionsMmField = _root.Q<Vector2Field>(StringConstants.ProjectSettingsBrickDimensionsKey);
            _brickThicknessMmField = _root.Q<FloatField>(StringConstants.ProjectSettingsBrickThicknessKey);
            _buttJointWidthMmField = _root.Q<FloatField>(StringConstants.ProjectSettingsButtJointWidthKey);
            _buildingHeightMmField = _root.Q<FloatField>(StringConstants.ProjectSettingsBuildingHeightKey);
            _motionJointWidthMmField = _root.Q<FloatField>(StringConstants.ProjectSettingsMotionJointWidthKey);
            // _lintelTypeField = _root.Q<EnumField>(StringConstants.ProjectSettingsLintelTypeKey);
            _revealTypeField = _root.Q<EnumField>(StringConstants.ProjectSettingsRevealTypeKey);
            _layerTypeField = _root.Q<EnumField>(StringConstants.ProjectSettingsLayerTypeKey);
            _standTypeField = _root.Q<EnumField>(StringConstants.ProjectSettingsStandTypeKey);
        
            // Setup apply button
            _applyButton = _root.Q<Button>(StringConstants.ProjectSettingsApplyButtonKey);
            _applyButton.clicked += ApplySettings;
        
            _cancelButtons.Add(_root.Q<Button>(StringConstants.ProjectSettingsCloseButtonKey));
            _cancelButtons.Add(_root.Q<Button>(StringConstants.ProjectSettingsCancelButtonKey));
        
            foreach (var button in _cancelButtons)
                button.RegisterCallback<ClickEvent>(OnCloseClick);

            topViewInput.UpdateMinimumWallLengthInputMm();
        
            ApplyCurrentMainParametersToProjectSettings();
        }

        private void OnDestroy()
        {
            _applyButton.clicked -= ApplySettings;   
        
            foreach (var button in _cancelButtons)
                button.UnregisterCallback<ClickEvent>(OnCloseClick);
        }

        private void OnObjectPlacementCanceled(InputAction.CallbackContext context)
        {
            if (!IsVisible) 
                return;

            SetProjectSettingsVisibility(false);
        }
    
        public void SetProjectSettingsVisibility(bool activate)
        {
            if (activate)
                sideViewInput.DisableAnyNewObjectPlacement();
        
            IsVisible = activate;
            _projectSettingsDialog.style.display = activate ? DisplayStyle.Flex : DisplayStyle.None;
        }

        internal void ApplyCurrentMainParametersToProjectSettings()
        {
            _revealTypeInitial = MainProgram.MainParameters.defaultRectCutoutRevealType;
            _lintelTypeInitial = MainProgram.MainParameters.defaultRectCutoutLintelType;
        
            // Load current main parameters into the fields.
            var parameters = MainProgram.MainParameters;

            _brickDimensionsMmField.value = new Vector2(parameters.wholeBrickLengthMm, parameters.brickHeightMm);
            _brickThicknessMmField.value = parameters.BrickThicknessMm;
            _buttJointWidthMmField.value = parameters.mortarThicknessMm;
            _buildingHeightMmField.value = parameters.wallHeightMm;
            _motionJointWidthMmField.value = parameters.motionJointThicknessMm;
            // _lintelTypeField.value = parameters.rectCutoutLintelType;
            _revealTypeField.value = parameters.defaultRectCutoutRevealType;
            _layerTypeField.value = parameters.defaultLayerType;
            _standTypeField.value = parameters.defaultStandType;
            
            topViewInput.UpdateMinimumWallLengthInputMm();
        }
    
        private void ApplySettings()
        {
            var oldMortarThicknessMmValue = MainProgram.MainParameters.mortarThicknessMm;
            
            var defaultRevealChangedForAll = (RevealType) _revealTypeField.value != _revealTypeInitial;
        
            if (defaultRevealChangedForAll)
            {
                MainProgram.MainParameters.defaultRectCutoutRevealType = (RevealType)_revealTypeField.value;
                MainProgram.MainParameters.defaultRectCutoutLintelType = (LintelType)_revealTypeField.value;
                    
                // Update all lintels on all rect cutouts.
                foreach (var rectCutouts in BrickWallFacadeManager.Instance.Walls.SelectMany(wallFacade => wallFacade.UnityRectCutouts))
                    rectCutouts.UpdateLintelAndHighlightVisual();
            
                var wallSegments = BrickWallFacadeManager.Instance.Walls;
                for (var i = 0; i < wallSegments.Count; i++)
                {
                    var wallSegment = wallSegments[i];
                    if (wallSegment.WallData.rectCutouts == null) continue;

                    var cutouts = wallSegment.WallData.rectCutouts;
                    for (var j = 0; j < cutouts.Count; j++)
                    {
                        var cutout = cutouts[j];
                        cutouts[j] = cutout;
                    }
                
                    wallSegment.WallData.rectCutouts = cutouts;
                    wallSegments[i] = wallSegment;
                }
            }
        
            // Save the settings from fields.
        
            // First, perform safety cap checks.
            if (_brickDimensionsMmField.value.x < brickLengthLimitsMm.x ||
                _brickDimensionsMmField.value.x > brickLengthLimitsMm.y)
            {
                ShowInputSizeBoundsWarning(_localizationData.brickLengthMm, brickLengthLimitsMm);
                _brickDimensionsMmField.value = new Vector3(MainProgram.MainParameters.wholeBrickLengthMm,
                    _brickDimensionsMmField.value.y);
                return;
            }

            if (_brickDimensionsMmField.value.y < brickHeightLimitsMm.x ||
                _brickDimensionsMmField.value.y > brickHeightLimitsMm.y)
            {
                ShowInputSizeBoundsWarning(_localizationData.brickHeightMm, brickHeightLimitsMm);
                _brickDimensionsMmField.value = new Vector2(_brickDimensionsMmField.value.x,
                    MainProgram.MainParameters.brickHeightMm);
                return;
            }
            
            if (_brickThicknessMmField.value < brickWidthLimitsMm.x ||
                _brickThicknessMmField.value > brickWidthLimitsMm.y)
            {
                ShowInputSizeBoundsWarning(_localizationData.brickDimensionsMm, brickWidthLimitsMm);
                _brickThicknessMmField.value = MainProgram.MainParameters.BrickThicknessMm;
                return;
            }
        
            if (_buttJointWidthMmField.value < buttJointWidthLimitsMm.x ||
                _buttJointWidthMmField.value > buttJointWidthLimitsMm.y)
            {
                ShowInputSizeBoundsWarning(_localizationData.buttJointWidthMm, buttJointWidthLimitsMm);
                _buttJointWidthMmField.value = MainProgram.MainParameters.mortarThicknessMm;
                return;
            }

            // If the user height mm field value is changed by user, compared to current global value, check for validity.
            if (!MainProgram.IsFloatApproximatelyEqualTo(_buildingHeightMmField.value, MainProgram.MainParameters.wallHeightMm))
            {
                // First check height value limits
                if (_buildingHeightMmField.value < buildingHeightLimitsMm.x ||
                    _buildingHeightMmField.value > buildingHeightLimitsMm.y)
                {
                    ShowInputSizeBoundsWarning(_localizationData.buildingHeightMm, buildingHeightLimitsMm);
                    _buildingHeightMmField.value = MainProgram.MainParameters.wallHeightMm;
                    return;
                }

                // If within limits, check if any wall conflicts with any elements inside it due to the height change.
                foreach (var wall in BrickWallFacadeManager.Instance.Walls)
                {
                    var (isValid, _, cutoutIndex) = InterfaceManager.IsWallDimensionChangeValid(wall, wall.WallData.lengthMm, _buildingHeightMmField.value);
                    if (isValid) continue;

                    var message = string.Empty;
                    
                    if (cutoutIndex >= 0)
                        message = $"Cannot reduce wall height: Cutout {cutoutIndex + 1}'s top edge will be lower than new wall height";
                    
                    _buildingHeightMmField.value = MainProgram.MainParameters.wallHeightMm;
                    
                    User32.MessageBox
                    (
                        message,
                        _localizationData.updateProjectSettings,
                        User32.MessageBoxType.WARNING
                    );
                    return;
                }
            }
        
            if (_motionJointWidthMmField.value < motionJointWidthLimitsMm.x ||
                _motionJointWidthMmField.value > motionJointWidthLimitsMm.y)
            {
                ShowInputSizeBoundsWarning(_localizationData.motionJointWidthMm, motionJointWidthLimitsMm);
                _motionJointWidthMmField.value = MainProgram.MainParameters.motionJointThicknessMm;
                return;
            }

            // Update minimum wall length allowed as per new brick parameters and check validity of existing wall segment lengths with it.
            if (!topViewInput.UpdateMinimumWallLengthInputMm())
            {
                ShowBrickLengthCausesExistingWallsLengthOutOfBoundsWarning();
                
                _brickDimensionsMmField.value = new Vector2(MainProgram.MainParameters.wholeBrickLengthMm,
                    _brickDimensionsMmField.value.y);
                
                _brickThicknessMmField.value = MainProgram.MainParameters.BrickThicknessMm;
                
                _motionJointWidthMmField.value = MainProgram.MainParameters.motionJointThicknessMm;
                
                _buttJointWidthMmField.value = MainProgram.MainParameters.mortarThicknessMm;
                return;
            }
        
            // Set all values.
            BrickWallFacadeManager.Instance.UpdateBrickLength(_brickDimensionsMmField.value.x);
            BrickWallFacadeManager.Instance.UpdateBrickHeight(_brickDimensionsMmField.value.y);
            BrickWallFacadeManager.Instance.UpdateMortarThickness(_buttJointWidthMmField.value);
            BrickWallFacadeManager.Instance.UpdateWallHeight(_buildingHeightMmField.value);
            BrickWallFacadeManager.Instance.UpdateDefaultMotionJointThickness(_motionJointWidthMmField.value);

            for (var i = 0; i < BrickWallFacadeManager.Instance.Walls.Count; i++)
            {
                var wallSegment = BrickWallFacadeManager.Instance.Walls[i];
            
                if (wallSegment.WallData.motionJoints == null || wallSegment.WallData.motionJoints.Count < 1) continue;
            
                var motionJoints = wallSegment.WallData.motionJoints;
        
                for (var j = 0; j < motionJoints.Count; j++)
                {
                    var isMortarThickness = Mathf.RoundToInt(motionJoints[j].thicknessMm) == Mathf.RoundToInt(oldMortarThicknessMmValue);
                    
                    var motionJoint = motionJoints[j];
                    motionJoint.thicknessMm = isMortarThickness ? MainProgram.MainParameters.mortarThicknessMm : MainProgram.MainParameters.motionJointThicknessMm;
                    motionJoints[j] = motionJoint;
                }
        
                wallSegment.WallData.motionJoints = motionJoints;
                BrickWallFacadeManager.Instance.Walls[i] = wallSegment;
            }
        
            MainProgram.MainParameters.defaultLayerType = (LayerType)_layerTypeField.value;
            MainProgram.MainParameters.defaultStandType = (StandType)_standTypeField.value;

            _brickThicknessMmField.value = MainProgram.MainParameters.BrickThicknessMm;
            
            SetProjectSettingsVisibility(false);
            
            BrickWallFacadeManager.Instance.UpdateAllWallsAndSnapPositions();
        }

        private void OnCloseClick(ClickEvent evt) => SetProjectSettingsVisibility(false);

        private void ShowInputSizeBoundsWarning(string objectName, Vector2 minMax)
        {
            User32.MessageBox
            (
                string.Format(_localizationData.inputProjectSettingsOutOfAllowedBoundsErrorMessage,
                    objectName, minMax.x, minMax.y),
                _localizationData.updateProjectSettings,
                User32.MessageBoxType.WARNING
            );
        }
        
        private void ShowBrickLengthCausesExistingWallsLengthOutOfBoundsWarning()
        {
            User32.MessageBox
            (
                _localizationData.inputProjectSettingsBrickLengthExistingWallSegmentsTooShortErrorMessage,
                _localizationData.updateProjectSettings,
                User32.MessageBoxType.WARNING
            );
        }
    }
}