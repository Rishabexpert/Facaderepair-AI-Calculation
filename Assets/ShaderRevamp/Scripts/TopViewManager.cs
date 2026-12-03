using System;
using System.Collections.Generic;
using ShaderRevamp.Scripts.Frontend.SideView;
using ShaderRevamp.Scripts.Frontend.TopView;
using ShaderRevamp.Scripts.Localization;
using UnityEngine;
using WindowsImport.User32;
using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts
{
    /// <summary>
    /// Class responsible for managing the top view (floor plan) design.
    /// This class is where actual creation of wall facades (Both in top and side views) is handled, AFTER drawing a line in top view.
    /// This class also handles things like rounding, prompting and safety margins, for top view drawing.
    /// </summary>
    public class TopViewManager : MonoBehaviour
    {
        public static TopViewManager Instance;
        
        public static event EventHandler TopViewManagerReady;
        public static bool IsReady { get; private set; }
        
        public static bool IsCreatingNewDesign;
        public static bool IsLoadingDesignFromFile;
    
        [SerializeField] public Transform topViewFloorPlanLinesContainer;
        [SerializeField] public GameObject unityWallSegmentEndCap;
        [SerializeField] public GameObject firstWallDesignCloseEndCap;
    
        [SerializeField] private GameObject unityTopViewWallSegmentPrefab;
        
        private BrickWallFacadeManager _wallFacadeManager;

        private void Awake()
        {
            Instance = this;
            _wallFacadeManager = GetComponent<BrickWallFacadeManager>();
        }

        private void Start()
        {
            TopViewManagerReady?.Invoke(this, EventArgs.Empty);
            IsReady = true;
        }

        /// <summary>
        /// For first, middle or end wall segments, starting from an existing segment in a floor plan.
        /// </summary>
        /// <param name="startPoint"></param>
        /// <param name="newWallDirection"></param>
        /// <param name="isFirstWall"></param>
        /// <param name="inputLengthMeters"></param>
        /// <param name="isClosingWall"></param>
        /// <param name="uuidForLoaded"></param>
        internal UnityWallFacade GenerateWallSegment(Vector3 startPoint, Direction newWallDirection,
            bool isFirstWall, float inputLengthMeters,
            bool isClosingWall, string uuidForLoaded = null)
        {
            // If loading from a file, just load saved length (loose or not) without prompts.
            var lengthMeters = inputLengthMeters;
            
            if (!IsLoadingDesignFromFile)
            {
                // Calculate the length of the wall segment in brick increments
                var lengthInBrickIncrements = DialogMetersToBrickIncrements(inputLengthMeters);

                // -1 is the return code for an invalid input or cancel
                if (lengthInBrickIncrements == -1) 
                    return null;

                // If user wants rounded input, round it.
                if (lengthInBrickIncrements != -2)
                {
                    // Else round to brick increments.
                    lengthMeters = BrickIncrementsToMeters(lengthInBrickIncrements);
                }
            }
            
            // Initialize a new wall segment
            var newWallData = new WallData
            {
                uuid = IsLoadingDesignFromFile ? uuidForLoaded : Guid.NewGuid().ToString(),
                lengthMeters = lengthMeters,
                lengthMm = lengthMeters * 1000f,
                floorPlanWallDirection = newWallDirection,
                // Give the starting point as the visual position for this wall segment
                floorPlanVisualPosition = startPoint,
                isDesignClosingWall = !isFirstWall && isClosingWall,
                rectCutouts = new List<RectCutout>(),
                motionJoints = new List<MotionJoint>(),
                referenceGridLinesHorizontal = new List<ReferenceGridLine>(),
                referenceGridLinesVertical = new List<ReferenceGridLine>(),
                leftPitchCutout = new PitchCutout {isLeftSideDirection = true},
                rightPitchCutout = new PitchCutout {isLeftSideDirection = false}
            };
        
            // Add a visual wall segment to the Unity scene
            var topViewDrawingLine = GenerateTopViewUnityWallSegment(newWallData);
            return _wallFacadeManager.CreateNewWallWithData(newWallData, topViewDrawingLine);
        }

        private UnityTopViewWallSegment GenerateTopViewUnityWallSegment(WallData newWallData)
        {
            var position = newWallData.floorPlanVisualPosition;

            var orientation = newWallData.floorPlanWallDirection switch
            {
                Direction.North => Quaternion.Euler(0, 0, 0),
                Direction.East => Quaternion.Euler(0, 90, 0),
                Direction.South => Quaternion.Euler(0, 180, 0),
                Direction.West => Quaternion.Euler(0, 270, 0),
                _ => new Quaternion()
            };

            var scale = new Vector3
            (
                MainProgram.MainParameters.BrickThicknessMm / 1000f,
                1,
                newWallData.lengthMeters
            );

            var newUnityWallSegment = Instantiate(unityTopViewWallSegmentPrefab, topViewFloorPlanLinesContainer, true).transform;

            var topViewLine = newUnityWallSegment.GetComponent<UnityTopViewWallSegment>();

            newUnityWallSegment.position = position;
            newUnityWallSegment.rotation = orientation;
            newUnityWallSegment.localScale = scale;

            newUnityWallSegment.name = $"{StringConstants.TopViewWallSegmentObjectName} " + _wallFacadeManager.Walls.Count;

            return topViewLine;
        }

        private static int DialogMetersToBrickIncrements(float lengthMeters)
        {
            lengthMeters = (float)Math.Round(lengthMeters, 3);

            // Un-rounded brick increment
            var increment = MetersToBrickIncrements(lengthMeters);

            // Rounded brick increment
            var roundedIncrement = Mathf.RoundToInt(increment);

            // Calculate if the length would use 3/4'th bricks
            var isRoundedIncrementThreeQuarterBricks = NumberOfThreeQuarterLengthBricks(roundedIncrement) > 0;

            // Calculate the nearest brick increment without 3/4'th bricks
            var stretchRounding = isRoundedIncrementThreeQuarterBricks ? roundedIncrement - 1 : roundedIncrement;

            // Dialog variables
            int roundingType;
            int confirmInput;

            // Situation 1; Input equals exactly an increment length using only whole bricks
            if (lengthMeters == BrickIncrementsToMeters(roundedIncrement) && !isRoundedIncrementThreeQuarterBricks) 
                return roundedIncrement;

            // Situation 2; Input equals exactly an increment length using 3/4'th bricks
            if (lengthMeters == BrickIncrementsToMeters(roundedIncrement) && isRoundedIncrementThreeQuarterBricks)
            {
                // Prompt the user the ability to round the input length to whole bricks anyway
                roundingType = User32.MessageBox
                (
                    LocalizationManager.LocalizationData.inputWallRoundEntryAvoidTripleDigitsMessage
                    + "\n" + LocalizationManager.LocalizationData.inputWallSegmentWillContainTripleDigitsMessage,
                    LocalizationManager.LocalizationData.inputWallSegment,
                    User32.MessageBoxType.YES_NO_CANCEL
                );

                switch (roundingType)
                {
                    // yes
                    case 6:
                        // Confirm user preference
                        confirmInput = User32.MessageBox
                        (
                            string.Format(LocalizationManager.LocalizationData.inputWallInsertLengthPromptMessage,
                                BrickIncrementsToMeters(stretchRounding) * 1000),
                            LocalizationManager.LocalizationData.inputWallSegment,
                            User32.MessageBoxType.YES_NO
                        );
                        return confirmInput == 6? stretchRounding : -1;

                    // No
                    case 7:
                        // Confirm user preference
                        confirmInput = User32.MessageBox
                        (
                            string.Format(LocalizationManager.LocalizationData.inputWallInsertLengthPromptMessage,
                                BrickIncrementsToMeters(roundedIncrement) * 1000),
                            LocalizationManager.LocalizationData.inputWallSegment,
                            User32.MessageBoxType.YES_NO
                        );
                        return confirmInput == 6 ? roundedIncrement : -1;

                    // Cancel
                    case 2:
                        break;
                }

                return -1;
            }

            // Situation 3; Input does not exactly equal an increment length, but is closer to one using only whole bricks
            if (!isRoundedIncrementThreeQuarterBricks)
            {
                // Prompt the user the ability to round the input length to whole bricks
                roundingType = User32.MessageBox
                (
                    LocalizationManager.LocalizationData.inputWallRoundEntryAvoidCutBrickMessage,
                    LocalizationManager.LocalizationData.inputWallSegment,
                    User32.MessageBoxType.YES_NO_CANCEL
                );
                switch (roundingType)
                {
                    // yes
                    case 6:
                        // Confirm user preference
                        confirmInput = User32.MessageBox
                        (
                            string.Format(LocalizationManager.LocalizationData.inputWallInsertLengthPromptMessage,
                                BrickIncrementsToMeters(roundedIncrement) * 1000),
                            LocalizationManager.LocalizationData.inputWallSegment,
                            User32.MessageBoxType.YES_NO
                        );
                        return confirmInput == 6 ? roundedIncrement : -1;

                    // no
                    case 7:
                        // Confirm user preference
                        confirmInput = User32.MessageBox
                        (
                            string.Format(LocalizationManager.LocalizationData.inputWallInsertLengthPromptMessage, lengthMeters * 1000),
                            LocalizationManager.LocalizationData.inputWallSegment,
                            User32.MessageBoxType.YES_NO
                        );
                        // -2 for un-rounded input
                        return confirmInput == 6 ? -2 : -1;

                    // Cancel
                    case 2:
                        break;
                }

                return -1;
            }

            // Situation 4; Input does not exactly equal an increment length, but is closer to one using 3/4'th bricks
            if (isRoundedIncrementThreeQuarterBricks)
            {
                // Prompt the user the ability to round the input length to whole bricks
                roundingType = User32.MessageBox
                (
                    LocalizationManager.LocalizationData.inputWallRoundEntryAvoidTripleDigitsMessage,
                    LocalizationManager.LocalizationData.inputWallSegment,
                    User32.MessageBoxType.YES_NO_CANCEL
                );

                switch (roundingType)
                {
                    // Yes
                    case 6:
                        // Confirm user preference
                        confirmInput = User32.MessageBox
                        (
                            string.Format(LocalizationManager.LocalizationData.inputWallInsertLengthPromptMessage,
                                BrickIncrementsToMeters(stretchRounding) * 1000),
                            LocalizationManager.LocalizationData.inputWallSegment,
                            User32.MessageBoxType.YES_NO
                        );
                        return confirmInput == 6 ? stretchRounding : -1;

                    // No
                    case 7:
                        // Prompt the user the ability to round the input length to 3/4'th bricks
                        roundingType = User32.MessageBox
                        (
                            string.Format(LocalizationManager.LocalizationData.inputWallRoundEntryToNearestThreeQuarterMessage,
                                MainProgram.MainParameters.ThreeQuartersBrickLengthMm - MainProgram.MainParameters.HalfBrickLengthMm)
                            + "\n" + LocalizationManager.LocalizationData.inputWallSegmentWillContainThreeQuarterCutBricksMessage,
                            LocalizationManager.LocalizationData.inputWallSegment,
                            User32.MessageBoxType.YES_NO_CANCEL
                        );
                        switch (roundingType)
                        {
                            // Yes
                            case 6:
                                // Confirm user preference
                                confirmInput = User32.MessageBox
                                (
                                    string.Format(LocalizationManager.LocalizationData.inputWallInsertLengthPromptMessage,
                                        BrickIncrementsToMeters(roundedIncrement) * 1000),
                                    LocalizationManager.LocalizationData.inputWallSegment,
                                    User32.MessageBoxType.YES_NO
                                );
                                return confirmInput == 6 ? roundedIncrement : -1;

                            // No
                            case 7:
                                // Confirm user preference
                                confirmInput = User32.MessageBox
                                (
                                    string.Format(LocalizationManager.LocalizationData.inputWallInsertLengthPromptMessage, lengthMeters * 1000),
                                    LocalizationManager.LocalizationData.inputWallSegment,
                                    User32.MessageBoxType.YES_NO
                                );
                                // -2 for un-rounded input
                                return confirmInput == 6 ? -2 : -1;

                            // Cancel
                            case 2:
                                break;
                        }

                        return -1;

                    // Cancel
                    case 2:
                        return -1;
                }
            }
        
            // Situation 5; Invalid input
            return -1;
        }

        public static float BrickIncrementsToMeters(int lengthInBrickIncrements)
        {
            var numberOfWholeBricks = NumberOfWholeBricks(lengthInBrickIncrements, false);
            var numberOfHalfBricks = NumberOfHalfBricks(lengthInBrickIncrements, false);
            var numberOfThreeQuarterBricks = NumberOfThreeQuarterLengthBricks(lengthInBrickIncrements);
            var parameters = MainProgram.MainParameters;

            var lengthInMeters =
            (
                numberOfWholeBricks         * (parameters.wholeBrickLengthMm + parameters.mortarThicknessMm) +
                numberOfHalfBricks          * (parameters.HalfBrickLengthMm + parameters.mortarThicknessMm) + 
                numberOfThreeQuarterBricks  * (parameters.ThreeQuartersBrickLengthMm + parameters.mortarThicknessMm) -
                parameters.mortarThicknessMm
            ) / 1000f;

            return lengthInMeters;
        }

        public static float MetersToBrickIncrements(float lengthInMeters, int minValue = 1)
        {
            var parameters = MainProgram.MainParameters;

            var twoHalfBricks = (lengthInMeters * 1000 - (parameters.HalfBrickLengthMm * 2 + parameters.mortarThicknessMm))
                                / (parameters.wholeBrickLengthMm + parameters.mortarThicknessMm);

            var threeQuarterBrick = (lengthInMeters * 1000 - parameters.ThreeQuartersBrickLengthMm) / (parameters.wholeBrickLengthMm + parameters.mortarThicknessMm);

            var halfBrick = (lengthInMeters * 1000 - parameters.HalfBrickLengthMm) / (parameters.wholeBrickLengthMm + parameters.mortarThicknessMm);

            var halfBrickThreeQuarterBrick = (lengthInMeters * 1000 - (parameters.HalfBrickLengthMm + parameters.ThreeQuartersBrickLengthMm + parameters.mortarThicknessMm))
                                             / (parameters.wholeBrickLengthMm + parameters.mortarThicknessMm);

            var brickIncrement = twoHalfBricks + halfBrick + threeQuarterBrick + halfBrickThreeQuarterBrick + 2.5f;

            if (brickIncrement < minValue) brickIncrement = minValue;

            return brickIncrement;
        }

        /// <summary>
        /// Calculates the number of whole bricks in a row of bricks for a continuous wall section
        /// </summary>
        /// <param name="lengthInBrickIncrements">Length in brick increments</param>
        /// <param name="row">Which row to calculate the count of. False means first row, true means second row</param>
        /// <returns>The number of whole bricks</returns>
        private static int NumberOfWholeBricks(int lengthInBrickIncrements, bool row)
        {
            int numberOfWholeBricksOnFirstRow;
            int numberOfWholeBricksOnSecondRow;

            switch (lengthInBrickIncrements)
            {
                case 3:
                    numberOfWholeBricksOnFirstRow = 0;
                    numberOfWholeBricksOnSecondRow = 1;
                    break;
                case <= 4 and not 3:
                    numberOfWholeBricksOnFirstRow = 0;
                    numberOfWholeBricksOnSecondRow = 0;
                    break;
                default:
                    numberOfWholeBricksOnFirstRow = (lengthInBrickIncrements / 4f + 0.5f) % 1 < 0.001f ?
                        Mathf.RoundToInt((float)Math.Ceiling(lengthInBrickIncrements / 4d - 2)) :
                        Mathf.RoundToInt((float)Math.Ceiling(lengthInBrickIncrements / 4d - 1));

                    numberOfWholeBricksOnSecondRow = (lengthInBrickIncrements / 4f + 0.25f) % 1 < 0.001f ?
                        Mathf.RoundToInt((float)Math.Ceiling(lengthInBrickIncrements / 4d)) :
                        Mathf.RoundToInt((float)Math.Ceiling(lengthInBrickIncrements / 4d - 1));
                    break;
            }

            return row ? numberOfWholeBricksOnSecondRow : numberOfWholeBricksOnFirstRow;
        }

        /// <summary>
        /// Calculates the number of half bricks in a row of bricks for a continuous wall section
        /// </summary>
        /// <param name="lengthInBrickIncrements">Length in brick increments</param>
        /// <param name="row">Which row to calculate the count of. False means first row, true means second row</param>
        /// <returns>The number of half bricks</returns>
        private static int NumberOfHalfBricks(int lengthInBrickIncrements, bool row)
        {
            int numberOfHalfBricksOnFirstRow;
            int numberOfHalfBricksOnSecondRow;

            switch (lengthInBrickIncrements)
            {
                case <= 0:
                    numberOfHalfBricksOnFirstRow = 0;
                    numberOfHalfBricksOnSecondRow = 0;
                    break;

                case 1:
                    numberOfHalfBricksOnFirstRow = 1;
                    numberOfHalfBricksOnSecondRow = 1;
                    break;

                case 2:
                    numberOfHalfBricksOnFirstRow = 0;
                    numberOfHalfBricksOnSecondRow = 0;
                    break;

                case 3:
                    numberOfHalfBricksOnFirstRow = 2;
                    numberOfHalfBricksOnSecondRow = 0;
                    break;

                case 4:
                    numberOfHalfBricksOnFirstRow = 1;
                    numberOfHalfBricksOnSecondRow = 1;
                    break;

                default:
                    if ((lengthInBrickIncrements / 4f - 0.25f) % 1 < 0.001f)
                    {
                        numberOfHalfBricksOnFirstRow = 1;
                        numberOfHalfBricksOnSecondRow = 1;
                    }
                    else if ((lengthInBrickIncrements / 4f - 0.5f) % 1 < 0.001f)
                    {
                        numberOfHalfBricksOnFirstRow = 2;
                        numberOfHalfBricksOnSecondRow = 0;
                    }
                    else if ((lengthInBrickIncrements / 4f + 0.25f) % 1 < 0.001f)
                    {
                        numberOfHalfBricksOnFirstRow = 2;
                        numberOfHalfBricksOnSecondRow = 0;
                    }
                    else
                    {
                        numberOfHalfBricksOnFirstRow = 1;
                        numberOfHalfBricksOnSecondRow = 1;
                    }
                    break;
            }
            return row ? numberOfHalfBricksOnSecondRow : numberOfHalfBricksOnFirstRow;
        }

        /// <summary>
        /// Calculates the number of three-quarter bricks in a row of bricks for a continuous wall section
        /// </summary>
        /// <param name="lengthInBrickIncrements">Length in brick increments</param>
        /// <returns>The number of three-quarter bricks</returns>
        public static int NumberOfThreeQuarterLengthBricks(int lengthInBrickIncrements) => lengthInBrickIncrements % 2 == 0 ? 1 : 0;
    }
}