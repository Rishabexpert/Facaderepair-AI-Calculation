using UnityEngine;

namespace ShaderRevamp.Scripts.Localization
{
    /// <summary>
    /// Scriptable object containing localization key values for a language.
    /// </summary>
    [CreateAssetMenu(fileName = "LocalizationData", menuName = "Scriptable Objects/LocalizationData")]
    public class LocalizationData : ScriptableObject
    {
        #region Phrases
        
        [Header("Phrases")]
        [Space]
        
        public string sideView = "Side View";
        public string topView = "Top View";

        public string newDesign = "New Design";
        public string loadDesign = "Load Design";
        public string saveDesign = "Save Design";
        public string projectSettings = "Project Settings";
        public string motionJointMode = "Motion Joint Mode";
        public string rectCutoutMode = "Cutout Mode";
        public string pitchCutoutMode = "Pitch Cutout Mode";
        
        public string hierarchy = "Hierarchy";
        public string hierarchyDesignUnsaved = "Unsaved Design*";
        
        public string inspector = "Inspector";
        public string wallSegment = "Wall Segment";
        public string newRectCutout = "New Cutout";
        public string newPitchCutout = "New Pitch Cutout";
        public string rectCutout = "Cutout";
        public string pitchCutout = "Pitch Cutout";
        public string motionJoint = "Motion Joint";
        public string motionJointEnd = "Motion Joint End";
        public string referenceGridLine = "Reference Grid Line";
        public string bridge = "Bridge";
        public string stopper = "Stopper";
        public string jointFiller = "Joint Filler";
        
        public string positionMm = "Position (mm)";
        public string sizeMm = "Size (mm)";
        public string originPositionMm = "Origin Position (mm)";
        public string centerOffsetMm = "Center Offset (mm)";
        public string levelHeightMm = "Level Height (mm)";
        public string pitchAngleDegrees = "Pitch Angle (Degrees)";
        public string direction = "Direction";
        public string horizontal = "Horizontal";
        public string vertical = "Vertical";
        
        public string bottom = "bottom";
        public string top = "top";
        public string start = "start";
        public string end = "end";

        public string bottomLeft = "bottom left";
        public string bottomRight = "bottom right";
        public string topLeft = "top left";
        public string topRight = "top right";
        
        public string motionJointLoosePlacementEnabled = "Motion Joint Loose Placement Enabled";
        
        public string bom = "BOM";
        public string bomBillOfMaterials = "BOM (Bill of Materials)";
        public string qty = "Qty";
        public string unit = "Unit";
        public string description = "Description";
        public string remark = "Remark";
        public string pcs = "pcs";
        public string exportBom = "Export BOM";
        
        public string brick = "Brick";
        public string threeQuarterBrick = "3/4 Brick";
        public string cutBrick = "Cut Brick";
        
        public string lengthMm = "Length (mm)";
        
        public string length = "Length";
        public string width = "Width";
        public string height = "Height";
        
        public string left = "left";
        public string right = "right";
        
        public string brickDimensionsMm = "Brick Dimensions (mm)";
        public string brickThicknessMm = "Brick Thickness (mm)";
        public string brickLengthMm = "Brick Length (mm)";
        public string brickHeightMm = "Brick Height (mm)";
        public string buttJointWidthMm = "Butt Joint Width (mm)";
        public string buildingHeightMm = "Building Height (mm)";
        public string motionJointWidthMm = "Motion Joint Width (mm)";
        public string lintelType = "Lintel Type";
        public string revealType = "Reveal Type";
        public string layerType = "Layer Type";
        public string standType = "Stand Type";
        
        public string lintelFormattedType = "{0} Lintel";
        
        public string apply = "Apply";
        public string save = "Save";
        public string ok = "OK";
        public string cancel = "Cancel";
        public string yes = "Yes";
        public string no = "No";
        
        public string designConfiguration = "Design Configuration";
        public string defaultDesignFileName = "Drystack Design";
        public string saveDesignError = "Save Design Error";
        public string loadDesignError = "Load Design Error";
        public string updateProjectSettings = "Update Project Settings";
        public string updateWallSegmentError = "Update Wall Segment Error";
        public string updateMotionJointError = "Update Motion Joint Error";
        public string updateCutoutError = "Update Cutout Error";
        public string updateReferenceGridLineError = "Update Reference Grid Line Error";
        public string updatePitchCutoutError = "Update Pitch Cutout Error";
        public string deleteElements = "Delete Elements";
        public string inputWallSegment = "Input Wall Segment";
        
        #endregion Phrases
        
        #region Dialogs

        [Space] [Header("Dialogs")] [Space]
        public string topViewApplyButtonDialog = "Changes can only be applied in Side View.";
        
        public string inspectorChangesWillBeRoundedDialog = "Note: Entered values will be rounded to maintain brick wall pattern consistency.";
        
        public string cannotEditMultipleItemsTogether =  "Cannot edit multiple items together.";

        public string saveDesignErrorEmptyDesignMessage = "Cannot save an empty design!\n" +
                                                                "\n" +
                                                                "At least one wall segment needs to be present to save a design.";
        
        public string saveDesignInvalidStateMessage = "Cannot save current design!\n" +
                                                          "\n" +
                                                          "The design seems to be in an invalid state. Please try again after making more changes.";
        
        public string loadDesignErrorCorruptDesignMessage = "Cannot load selected design!\n" +
                                                            "\n" +
                                                            "The design file seems to be corrupted. Please select another file or create a new design.";

        public string invalidWallSegmentDeletionErrorMessagePrefix = "Invalid wall segment deletion:\n.";
        public string deleteWallSegmentNotFoundErrorMessage = "One or more wall segments was not found in current design.";
        public string deleteWallSegmentMustIncludeLastErrorMessage = "Deletion must include the last wall segment.";
        public string deleteWallSegmentMustBeConsecutiveErrorMessage = "Wall segments must be consecutive when deleting.";
        
        public string inputWallSegmentLengthTooLongErrorMessage = "Wall segment input length is too long!\n" +
                                                            "\n" +
                                                            "Input length cannot be more than {0:N0} mm for a wall segment.\n";
        
        public string inputWallSegmentLengthTooShortErrorMessage = "Wall segment input length is too short!\n" +
                                                            "\n" +
                                                            "Input length cannot be less than {0:N0} mm for a wall segment.\n";
        
        public string inputProjectSettingsBrickLengthExistingWallSegmentsTooShortErrorMessage
            = "Updated input size for Brick Length (mm) causes one or more existing wall segments to be too short!\n" +
              "\n" +
              "Please check your Brick Length input size to accomodate existing wall segment lengths," +
              " or delete any wall segments which are too small in length.\n";
        
        public string inputProjectSettingsOutOfAllowedBoundsErrorMessage
            = "Updated input size for {0:N0} is outsize of allowed limits!\n" +
              "\n" +
              "Input size needs to be between {1:N0} mm and {2:N0} mm.\n";

        public string updateMotionJointInvalidPositionErrorMessage =
            "This motion joint will be in an invalid position on wall segment with these values." +
            " Please try again with different position or size values.";

        public string updateCutoutInvalidPositionErrorMessage =
            "This cut out will be in an invalid position on wall segment with these values." +
            " Please try again with different position or size values.";
        
        public string updateReferenceGridLineInvalidPositionErrorMessage =
            "This reference grid line will be in an invalid position on wall segment with these values." +
            " Please try again with different position or size values.";
        
        public string updatePitchCutoutInvalidValuesErrorMessage =
            "This pitch cutout will have invalid combination of parameters on wall segment with these values." +
            " Please try again with different center offset, level height and pitch angle degree values.";
        
        public string inputWallRoundEntryAvoidTripleDigitsMessage = "Round entry to stretch size?\n" +
                                                                   "\n" +
                                                                   "Yes: Input is rounded off to the length of the stretch to avoid triple digits\n" +
                                                                   "\n" +
                                                                   "No: Input is not rounded to length of stretch";
        
        public string inputWallRoundEntryToNearestThreeQuarterMessage = "Round entry to the nearest three-dimensional size?\n" +
                                                                        "\n" +
                                                                        "Yes: Input is rounded to the length of bricks and a three-quarter length" +
                                                                        " is added to indicate the length of the brick {0:N0} mm more accurately without having to cut bricks\n" +
                                                                        "\n" +
                                                                        "No: Input is not rounded to three-quarter length";
        
        public string inputWallRoundEntryAvoidCutBrickMessage = "Round entry to stretch size?\n" +
                                                                "\n" +
                                                                "Yes: Input is rounded off to the length of the stretch so that no bricks have to be cut\n" +
                                                                "\n" +
                                                                "No: Input is entered at the given size where bricks need to be cut";

        public string inputWallSegmentWillContainTripleDigitsMessage = "Wall segment will contain triple digits";
        public string inputWallSegmentWillContainThreeQuarterCutBricksMessage = "Wall Segment will contain three-quarter blocks where stones will have to be cut";
        
        public string inputWallInsertLengthPromptMessage = "Insert Wall Segment '{0:N0} mm' long?";
        
        public string bomExportedSuccessfullyDialogMessage = "Bill of materials exported successfully.";
        public string bomExportFailedDialogMessage = "Bill of materials export failed due to an internal issue. Please try again later with a few changes in design.";

        public string cutoutWillBecomeOpenEndedAtRightEdge =
            "Cutout {0}'s right edge is too close to the right end of wall segment, so it will be open ended on its right side, to keep brick wall pattern consistent.";
        
        public string cutoutWasRemovedAtRightEdge =
            "Cutout {0} has been removed, as its origin position was outside right end of wall segment due to compensation for pattern consistency.";
        
        public string pitchCutoutAlreadyExistsOnThisSide =
            "A pitch cutout already exists on the {0} side of this wall.";

        #region Rect Cutout Invalid Dialogs

        public string rectCutoutInvalidUpdateReasonWallStart = "Its {0} corner will be too close to wall segment {1}'s start side";
        public string rectCutoutInvalidUpdateReasonWallEnd = "Its {0} corner will be too close to wall segment {1}'s end side";
        public string rectCutoutInvalidUpdateReasonMotionJoint = "Its {0} corner will be too close to motion joint number {1}";
        public string rectCutoutInvalidUpdateReasonRectCutout = "Its {0} corner will be too close to cutout number {1}'s {2} edge";
        public string rectCutoutInvalidUpdateMainMessage = "Cutout {0} on wall segment {1} will be in an invalid position or size with these values." +
                                " \n\n{2}. \n\nPlease try again with a different position or size values.";

        #endregion Rect Cutout Invalid Dialogs
        
        #region Motion Joint Invalid Dialogs

        public string motionJointInvalidUpdateReasonWallStart = "Its position will be too close to wall segment {0}'s start side";
        public string motionJointInvalidUpdateReasonWallEnd = "Its position will be too close to wall segment {0}'s end side";
        public string motionJointInvalidUpdateReasonMotionJoint = "Its position will be too close to motion joint number {0}";
        public string motionJointInvalidUpdateReasonRectCutout = "Its position will be too close to cutout number {0}'s {1} edge";
        public string motionJointInvalidUpdateMainMessage = "Motion joint {0} on wall segment {1} will be in an invalid position with these values." +
                                                            " \n\n{2}. \n\nPlease try again with a different position value.";

        #endregion Motion Joint Invalid Dialogs
        
        #region Reference Grid Line Invalid Dialogs

        public string refGridLineInvalidUpdateReasonWallStartEnd = "Its position will be outside wall segment {0}'s {1}";
        public string refGridLineInvalidUpdateMainMessage = "{0} reference grid line {1} on wall segment {2} will be in an invalid position with these values." +
                                                            " \n\n{3}. \n\nPlease try again with a different position value.";

        #endregion Reference Grid Line Invalid Dialogs
        
        #region Pitch Cutout Invalid Dialogs

        public string pitchCutoutInvalidUpdateMainMessage = "The {0} pitch cutout on wall segment {1} will be invalid with these values." +
                                                            " \n\nPlease try again with a different center offset, level height, or pitch angle values.";

        #endregion Pitch Cutout Invalid Dialogs
        
        #region Wall Segment Invalid Dialogs

        public string wallSegmentInvalidUpdateMotionJointMessage = "Cannot reduce wall length: Motion joint {0} is too close to wall end with new dimensions.";
        public string wallSegmentInvalidUpdateRectCutoutMessage = "Cannot change wall dimensions: Cutout {0} is too close to wall end with new dimensions.";

        #endregion Wall Segment Invalid Dialogs

        #endregion Dialogs
    }
}