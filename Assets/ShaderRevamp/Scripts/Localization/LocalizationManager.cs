using UnityEngine;
using UnityEngine.UIElements;

namespace ShaderRevamp.Scripts.Localization
{
    /// <summary>
    /// The main localization manager class which sets phrases for the entire program's frontend UI,
    /// from the selected localization data scriptable object.
    /// </summary>
    public class LocalizationManager : MonoBehaviour
    {
        #region Fields & References

        private static LocalizationManager _instance;
        
        [SerializeField] private UIDocument uIDocument;
        
        [SerializeField] private LocalizationData localizationData;

        private Label _topToolbarNewDesignTooltipElement;
        private Label _topToolbarLoadDesignTooltipElement;
        private Label _topToolbarSaveDesignTooltipElement;
        private Label _topToolbarProjectSettingsTooltipElement;
        private Label _topToolbarMotionJointModeTooltipElement;
        private Label _topToolbarRectCutoutModeTooltipElement;
        private Label _topToolbarPitchCutoutModeTooltipElement;

        private Label _hierarchyHeadingElement;
        private Label _hierarchyDesignNameElement;
        
        private Label _viewportMotionJointLoosePlacementLabelElement;

        private Label _inspectorHeadingElement;
        
        private Label _bomHeadingElement;
        private Label _bomQtySubHeadingElement;
        private Label _bomUnitSubHeadingElement;
        private Label _bomDescriptionSubHeadingElement;
        private Label _bomRemarkSubHeadingElement;
        private Button _bomExportButtonElement;
        
        private Label _projectSettingsHeadingElement;
        private Vector2Field _projectSettingsBrickDimensionsField;
        private FloatField _projectSettingsBrickThicknessField;
        private FloatField _projectSettingsButtJointWidthField;
        private FloatField _projectSettingsBuildingHeightField;
        private FloatField _projectSettingsMotionJointWidthField;  
        private EnumField _projectSettingsLintelTypeField;
        private EnumField _projectSettingsRevealTypeField;
        private EnumField _projectSettingsLayerTypeField;
        private EnumField _projectSettingsStandTypeField;
        private Button _projectSettingsApplyButton;
        private Button _projectSettingsCancelButton;
        
        #endregion Fields & References
        
        public static LocalizationData LocalizationData => _instance.localizationData;

        private void Awake()
        {
            _instance = this;
            
            GetAllUIElements();
            ApplyInitialTranslation();
        }

        private void GetAllUIElements()
        {
            _topToolbarNewDesignTooltipElement = uIDocument.rootVisualElement.Q<Label>(StringConstants.TopToolbarNewDesignTooltipKey);
            _topToolbarLoadDesignTooltipElement = uIDocument.rootVisualElement.Q<Label>(StringConstants.TopToolbarLoadDesignTooltipKey);
            _topToolbarSaveDesignTooltipElement = uIDocument.rootVisualElement.Q<Label>(StringConstants.TopToolbarSaveDesignTooltipKey);
            _topToolbarProjectSettingsTooltipElement = uIDocument.rootVisualElement.Q<Label>(StringConstants.TopToolbarProjectSettingsTooltipKey);
            _topToolbarMotionJointModeTooltipElement = uIDocument.rootVisualElement.Q<Label>(StringConstants.TopToolbarMotionJointModeTooltipKey);
            _topToolbarRectCutoutModeTooltipElement = uIDocument.rootVisualElement.Q<Label>(StringConstants.TopToolbarRectCutoutModeTooltipKey);
            _topToolbarPitchCutoutModeTooltipElement = uIDocument.rootVisualElement.Q<Label>(StringConstants.TopToolbarPitchCutoutModeTooltipKey);
            
            _hierarchyHeadingElement = uIDocument.rootVisualElement.Q<Label>(StringConstants.HierarchyHeadingKey);
            _hierarchyDesignNameElement = uIDocument.rootVisualElement.Q<Label>(StringConstants.HierarchyDesignNameKey);
            
            _viewportMotionJointLoosePlacementLabelElement =
                uIDocument.rootVisualElement.Q<Label>(StringConstants.ViewportSideViewMotionJointLooseModeLabelKey);
            
            _inspectorHeadingElement = uIDocument.rootVisualElement.Q<Label>(StringConstants.InspectorHeadingKey);
            
            _bomHeadingElement = uIDocument.rootVisualElement.Q<Label>(StringConstants.BomHeadingKey);
            _bomQtySubHeadingElement = uIDocument.rootVisualElement.Q<Label>(StringConstants.BomQtySubHeadingKey);
            _bomUnitSubHeadingElement = uIDocument.rootVisualElement.Q<Label>(StringConstants.BomUnitSubHeadingKey);
            _bomDescriptionSubHeadingElement = uIDocument.rootVisualElement.Q<Label>(StringConstants.BomDescriptionSubHeadingKey);
            _bomRemarkSubHeadingElement = uIDocument.rootVisualElement.Q<Label>(StringConstants.BomRemarkSubHeadingKey);
            _bomExportButtonElement = uIDocument.rootVisualElement.Q<Button>(StringConstants.BomExportButtonKey);
            
            _projectSettingsHeadingElement = uIDocument.rootVisualElement.Q<Label>(StringConstants.ProjectSettingsHeadingKey);
            _projectSettingsBrickDimensionsField = uIDocument.rootVisualElement.Q<Vector2Field>(StringConstants.ProjectSettingsBrickDimensionsKey);
            _projectSettingsBrickThicknessField = uIDocument.rootVisualElement.Q<FloatField>(StringConstants.ProjectSettingsBrickThicknessKey);
            _projectSettingsButtJointWidthField = uIDocument.rootVisualElement.Q<FloatField>(StringConstants.ProjectSettingsButtJointWidthKey);
            _projectSettingsBuildingHeightField = uIDocument.rootVisualElement.Q<FloatField>(StringConstants.ProjectSettingsBuildingHeightKey);
            _projectSettingsMotionJointWidthField = uIDocument.rootVisualElement.Q<FloatField>(StringConstants.ProjectSettingsMotionJointWidthKey);
            _projectSettingsLintelTypeField = uIDocument.rootVisualElement.Q<EnumField>(StringConstants.ProjectSettingsLintelTypeKey);
            _projectSettingsRevealTypeField = uIDocument.rootVisualElement.Q<EnumField>(StringConstants.ProjectSettingsRevealTypeKey);
            _projectSettingsLayerTypeField = uIDocument.rootVisualElement.Q<EnumField>(StringConstants.ProjectSettingsLayerTypeKey);
            _projectSettingsStandTypeField = uIDocument.rootVisualElement.Q<EnumField>(StringConstants.ProjectSettingsStandTypeKey);
            _projectSettingsApplyButton = uIDocument.rootVisualElement.Q<Button>(StringConstants.ProjectSettingsApplyButtonKey);
            _projectSettingsCancelButton = uIDocument.rootVisualElement.Q<Button>(StringConstants.ProjectSettingsCancelButtonKey);
        }

        private void ApplyInitialTranslation()
        {
            _topToolbarNewDesignTooltipElement.text = localizationData.newDesign;
            _topToolbarLoadDesignTooltipElement.text = localizationData.loadDesign;
            _topToolbarSaveDesignTooltipElement.text = localizationData.saveDesign;
            _topToolbarProjectSettingsTooltipElement.text = localizationData.projectSettings;
            _topToolbarMotionJointModeTooltipElement.text = localizationData.motionJointMode;
            _topToolbarRectCutoutModeTooltipElement.text = localizationData.rectCutoutMode;
            _topToolbarPitchCutoutModeTooltipElement.text = localizationData.pitchCutoutMode;
            
            _hierarchyHeadingElement.text = localizationData.hierarchy;
            _hierarchyDesignNameElement.text = localizationData.hierarchyDesignUnsaved;

            _viewportMotionJointLoosePlacementLabelElement.text = localizationData.motionJointLoosePlacementEnabled;
            
            _inspectorHeadingElement.text = localizationData.inspector;
            
            _bomHeadingElement.text = localizationData.bom;
            _bomQtySubHeadingElement.text = localizationData.qty;
            _bomUnitSubHeadingElement.text = localizationData.unit;
            _bomDescriptionSubHeadingElement.text = localizationData.description;
            _bomRemarkSubHeadingElement.text = localizationData.remark;
            _bomExportButtonElement.text = localizationData.exportBom;
            
            _projectSettingsHeadingElement.text = localizationData.projectSettings;
            _projectSettingsBrickDimensionsField.label = localizationData.brickDimensionsMm;
            _projectSettingsBrickThicknessField.label = localizationData.brickThicknessMm;
            _projectSettingsButtJointWidthField.label = localizationData.buttJointWidthMm;
            _projectSettingsBuildingHeightField.label = localizationData.buildingHeightMm;
            _projectSettingsMotionJointWidthField.label = localizationData.motionJointWidthMm;
            _projectSettingsLintelTypeField.label = localizationData.lintelType;
            _projectSettingsRevealTypeField.label = localizationData.revealType;
            _projectSettingsLayerTypeField.label = localizationData.layerType;
            _projectSettingsStandTypeField.label = localizationData.standType;
            _projectSettingsApplyButton.text = localizationData.apply;
            _projectSettingsCancelButton.text = localizationData.cancel;
        }
    }
}