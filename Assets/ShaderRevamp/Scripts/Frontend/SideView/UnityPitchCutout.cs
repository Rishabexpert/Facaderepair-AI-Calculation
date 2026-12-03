using Unity.Mathematics;
using UnityEngine;
using WindowsImport.User32;
using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts.Frontend.SideView
{
    /// <summary>
    /// Behaviour to handle the actual pitch cutout visuals in scene.
    /// </summary>
    public class UnityPitchCutout : UnityWallObject
    {
        #region Fields & References

        internal UnityWallFacade Wall;
        
        internal PitchCutout Data => Wall.UnityPitchCutoutLeft == this ? Wall.WallData.leftPitchCutout : Wall.WallData.rightPitchCutout;

        internal void SetData(PitchCutout newData)
        {
            if (Wall.UnityPitchCutoutLeft == this)
                Wall.WallData.leftPitchCutout = newData;
            else
                Wall.WallData.rightPitchCutout = newData;
        }

        private bool InitializedIsLeftDirection { get; set; }
        private float InitializedCenterOffsetMm { get; set; }
        private float InitializedPitchAngleDegrees { get; set; }
        private float InitializedLevelHeightMm { get; set; }

        private bool _isDirectionChangedFlag;
        private bool _isCenterOffsetMmChangedFlag;
        private bool _isPitchAngleDegreesChangedFlag;
        private bool _isLevelHeightChangedFlag;
        
        private Transform _labelTransform;
        
        private bool _highlightingAllowed;

        #endregion Fields & References

        /// <summary>
        /// Initializes the cutout and all its components.
        /// </summary>
        internal void Initialize(PitchCutout data, UnityWallFacade parentWall)
        {
            base.Initialize();
            
            _highlightingAllowed = true;
            
            Wall = parentWall;
        
            InitializedIsLeftDirection = data.isLeftSideDirection;
            InitializedCenterOffsetMm = data.centerOffsetMm;
            InitializedPitchAngleDegrees = data.pitchDegree;
            InitializedLevelHeightMm = data.levelHeightMm;
        }

        /// <summary>
        /// Has any property changed from last values?
        /// </summary>
        /// <returns>A boolean indicating the truth.</returns>
        private bool IsAnythingChanged() => _isDirectionChangedFlag
                                            || _isCenterOffsetMmChangedFlag
                                            || _isPitchAngleDegreesChangedFlag
                                            || _isLevelHeightChangedFlag;

        /// <summary>
        /// Set this cutout as highlighted visually.
        /// </summary>
        /// <param name="activate"></param>
        internal void SetHighlighted(bool activate)
        {
            if (!_highlightingAllowed)
                return;
        
            // highlight.SetActive(activate);
        }
    
        /// <summary>
        /// Updates this cutout and regenerates the wall segment, if any of its properties have changed.
        /// Also performs safety checks, needed rounding to keep wall brick pattern consistent, and inspector updates.
        /// </summary>
        internal void UpdateComponent()
        {
            _isDirectionChangedFlag = Data.isLeftSideDirection != InitializedIsLeftDirection;
            _isCenterOffsetMmChangedFlag = !MainProgram.IsFloatApproximatelyEqualTo(Data.centerOffsetMm, InitializedCenterOffsetMm);
            _isPitchAngleDegreesChangedFlag = !MainProgram.IsFloatApproximatelyEqualTo(Data.pitchDegree, InitializedPitchAngleDegrees);
            _isLevelHeightChangedFlag = !MainProgram.IsFloatApproximatelyEqualTo(Data.levelHeightMm, InitializedLevelHeightMm);
        
            // If nothing's changed, abort.
            if (!IsAnythingChanged())
            {
                Debug.Log("Nothing changed on pitch cutout, aborting update.");
                return;
            }
        
            if (Wall == null)
            {
                Debug.LogError("Given wall segment for pitch cutout is null");
                return;
            }

            if (wallFacadeManager == null) return;
            
            var validatePitchCutoutResult = ValidatePitchCutout(Data, Wall,
                _isCenterOffsetMmChangedFlag ? Data.centerOffsetMm : null,
                _isLevelHeightChangedFlag ? Data.levelHeightMm : null,
                _isPitchAngleDegreesChangedFlag ? Data.pitchDegree : null);

            var validPosition = true;// validatePitchCutoutResult.isValid;    <------ This is disabled as it creates
                                     // more false-positive issues marking pitch cutouts as invalid when they are indeed valid.
                                     // Keeping it to always valid this way still works, as pitch cutout creation/update stage itself
                                     // has many checks for min-max limits, which take care of any invalid values automatically.
                                     // Enabled at your own risk of added complexity.

            if (_isDirectionChangedFlag)
            {
                // If we are changing to a side for which a pitch cutout already exists on wall, mark this change as invalid.
                if (Data.isLeftSideDirection && Wall.WallData.leftPitchCutout.isPlaced) validPosition = false;
                else if (!Data.isLeftSideDirection && Wall.WallData.rightPitchCutout.isPlaced) validPosition = false;
            }
            
            if (validPosition)
            {
                SetData(validatePitchCutoutResult.updatedData);
                
                wallFacadeManager.UpdatePitchCutoutBySide(Wall, Data, _isDirectionChangedFlag, InitializedIsLeftDirection);
                
                InitializedIsLeftDirection = Data.isLeftSideDirection;
                InitializedCenterOffsetMm = Data.centerOffsetMm;
                InitializedPitchAngleDegrees = Data.pitchDegree;
                InitializedLevelHeightMm = Data.levelHeightMm;
                
                // Exit early if changing direction, as direction change has pitch cutout deletion and re-creation already taking care of wall data update.
                if (_isDirectionChangedFlag)
                    return;
            }
            else
            {
                // Else we have a conflict, show where.
                var sidePrefix = Data.isLeftSideDirection ? interfaceManager.LocalizationData.left : interfaceManager.LocalizationData.right;
                var message = string.Format(interfaceManager.LocalizationData.pitchCutoutInvalidUpdateMainMessage, sidePrefix, wallFacadeManager.Walls.IndexOf(Wall) + 1);
                
                // Confirm user preference
                User32.MessageBox
                (
                    message,
                    interfaceManager.LocalizationData.updatePitchCutoutError,
                    User32.MessageBoxType.WARNING
                );
            
                var data = Data;
                data.isLeftSideDirection = InitializedIsLeftDirection;
                data.centerOffsetMm = InitializedCenterOffsetMm;
                data.pitchDegree = InitializedPitchAngleDegrees;
                data.levelHeightMm = InitializedLevelHeightMm;
                SetData(data);
            }
            
            _isDirectionChangedFlag = false;
            _isCenterOffsetMmChangedFlag = false;
            _isPitchAngleDegreesChangedFlag = false;
            _isLevelHeightChangedFlag = false;
            
            HierarchyInspectorView.ClearInspectorEmptyGlobal();
            BrickWallFacadeManager.Instance.UpdateAllWallsAndSnapPositions();
        }
        
        /// <summary>
        /// Updates an existing pitch cutout's parameters based on wall dimension changes or UI modifications.
        /// </summary>
        /// <param name="existingData">The current pitch cutout data</param>
        /// <param name="wall">The wall this pitch cutout belongs to</param>
        /// <param name="newCenterOffsetMm">Optional new center offset from UI (null = keep existing)</param>
        /// <param name="newLevelHeightMm">Optional new level height from UI (null = keep existing)</param>
        /// <param name="newPitchDegrees">Optional new pitch angle from UI (null = recalculate from geometry)</param>
        /// <returns>Tuple of (isValid, updatedData) - isValid indicates if the update meets all constraints</returns>
        internal static (bool isValid, PitchCutout updatedData) ValidatePitchCutout(
            PitchCutout existingData,
            UnityWallFacade wall,
            float? newCenterOffsetMm = null,
            float? newLevelHeightMm = null,
            float? newPitchDegrees = null)
        {
            var updatedData = existingData;
            var wallOriginPosMeters = new Vector2(wall.transform.position.x, wall.transform.position.z);
            var wallCenterXMeters = wallOriginPosMeters.x + wall.WallData.lengthMeters / 2f;
            
            // Use provided values or keep existing
            updatedData.centerOffsetMm = newCenterOffsetMm ?? existingData.centerOffsetMm;
            updatedData.levelHeightMm = newLevelHeightMm ?? existingData.levelHeightMm;
            updatedData.wallLocalLevelHeightMeters = updatedData.levelHeightMm / 1000f;
            
            // Recalculate world positions based on current wall dimensions and parameters
            var wallTopPlaneCenterAnchorPosMeters = new Vector2(
                wallCenterXMeters + (existingData.isLeftSideDirection ? 
                    -updatedData.centerOffsetMm / 1000f : 
                    updatedData.centerOffsetMm / 1000f),
                MainProgram.MainParameters.wallHeightMm / 1000f
            );
            
            // Calculate horizontal distance from edge to anchor
            var topPlaneLengthMeters = existingData.isLeftSideDirection ? 
                wallTopPlaneCenterAnchorPosMeters.x - wallOriginPosMeters.x :
                wallOriginPosMeters.x + wall.WallData.lengthMeters - wallTopPlaneCenterAnchorPosMeters.x;
            
            // Calculate vertical height of pitch cutout
            var pitchCutoutHeightMeters = MainProgram.MainParameters.wallHeightMm / 1000f - updatedData.wallLocalLevelHeightMeters;
            
            // Use provided angle or recalculate from geometry
            if (newPitchDegrees.HasValue)
            {
                updatedData.pitchDegree = newPitchDegrees.Value;
            }
            else
            {
                // Recalculate angle from current geometry
                updatedData.pitchDegree = Mathf.Rad2Deg * Mathf.Atan(pitchCutoutHeightMeters / topPlaneLengthMeters);
            }
            
            updatedData.pitchTanValue = Mathf.Tan(updatedData.pitchDegree * Mathf.Deg2Rad);
            
            // Update local positions
            var cornerXPosMeters = existingData.isLeftSideDirection ? 
                wallOriginPosMeters.x : 
                wallOriginPosMeters.x + wall.WallData.lengthMeters;
            
            var wallTopCornerPosMeters = new Vector2(cornerXPosMeters, MainProgram.MainParameters.wallHeightMm / 1000f);
            
            updatedData.wallLocalTopCornerMeters = new float2(
                wallTopCornerPosMeters.x - wallOriginPosMeters.x,
                wallTopCornerPosMeters.y
            );
            
            updatedData.wallLocalCenterOffsetMm = new float2(
                (wallTopPlaneCenterAnchorPosMeters.x - wallOriginPosMeters.x) * 1000f,
                wallTopPlaneCenterAnchorPosMeters.y * 1000f
            );
            
            // === VALIDATION CHECKS ===
            // 1. Check pitch angle is between 10 and 60 degrees
            var isValid = !(updatedData.pitchDegree <= MainProgram.MainParameters.newPitchCutoutPitchAngleDegreeMinValue || 
                            updatedData.pitchDegree >= MainProgram.MainParameters.newPitchCutoutPitchAngleDegreeMaxValue);
            
            // 2. Check level height constraints
            var oneBrickHeightMm = MainProgram.MainParameters.brickHeightMm + MainProgram.MainParameters.mortarThicknessMm;
            var minLevelHeightMm = oneBrickHeightMm; // At least 1 brick above bottom
            var maxLevelHeightMm = MainProgram.MainParameters.wallHeightMm - 5 * oneBrickHeightMm; // At least 5 bricks from top
            
            if (updatedData.levelHeightMm < minLevelHeightMm || updatedData.levelHeightMm > maxLevelHeightMm)
            {
                // if (updatedData.levelHeightMm < minLevelHeightMm)
                //     print("updatedData.levelHeightMm < minLevelHeightMm");
                // if (updatedData.levelHeightMm > maxLevelHeightMm)
                //     print($"updatedData.levelHeightMm > maxLevelHeightMm, updatedData.levelHeightMm: {updatedData.levelHeightMm}, maxLevelHeightMm: {maxLevelHeightMm}");
                
                isValid = false;
            }
            
            // 3. Check center offset is within bounds
            var maxCenterOffsetMm = wall.WallData.lengthMm / 2f - 
                                    (MainProgram.MainParameters.wholeBrickLengthMm + MainProgram.MainParameters.mortarThicknessMm);
            
            if (updatedData.centerOffsetMm < 0 || updatedData.centerOffsetMm > maxCenterOffsetMm)
            {
                // if (updatedData.centerOffsetMm < 0)
                //     print("updatedData.centerOffsetMm < 0");
                // if (updatedData.centerOffsetMm > maxCenterOffsetMm)
                //     print("updatedData.centerOffsetMm > maxCenterOffsetMm");
                
                isValid = false;
            }
            
            return (isValid, updatedData);
        }
    }
}