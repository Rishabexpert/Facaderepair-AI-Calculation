using System;
using System.Collections.Generic;
using ShaderRevamp.Scripts.Frontend.SideView;
using Unity.Mathematics;
using UnityEngine;

namespace ShaderRevamp.Scripts
{
    /// <summary>
    /// Static container class for project-wide definitions of data structures,
    /// such as enums, structs, and classes.
    /// </summary>
    public static class DataStructures
    {
        #region Enums
        
        public enum Direction
        {
            North,
            East,
            South,
            West
        }
        
        public enum GeneralDirection
        {
            Left,
            Right,
            Top,
            Bottom
        }
        
        public enum PitchCutoutDirection
        {
            Left,
            Right
        }

        // Interaction state
        public enum InteractionMode
        {
            None,
            PlaceRectangularCutout,
            PlacePitchCutout,
            PlaceMotionJoint,
            PlaceHorizontalGridLine,
            PlaceVerticalGridLine
        }

        // Position indicators for visual feedback
        internal enum PositionIndicatorType
        {
            None,
            SnappedBrickCorner,
            SnappedHalfBrick,
            SnappedJointLine,
            PreciseJointLine,
            PitchCutoutTriangle,
            ReferenceGridLine
        }
        
        [Serializable]
        public enum RevealType
        {
            None,
            Shallow,
            Deep
        }
    
        public enum LintelType
        {
            None,
            LType,
            TType
        }
    
        public enum StandType
        {
            [EnumLabel("Stand 60,5")]
            Stand_60_0,
            [EnumLabel("Stand 62,5")]
            Stand_62_5
        }
    
        public enum LayerType
        {
            Basic_Layer,
            Small_Layer,
            Fat_Layer,
            Unmortared_Basic_Layer,
            Unmortared_Small_Layer,
            Unmortared_Fat_Layer,
        }
        
        #endregion Enums

        #region Classes & Structs
        
        [Serializable]
        public class ProjectSettingsData
        {
            public Vector2 brickDimensionsMm;
            public float wallHeightMm;
            public float mortarThicknessMm;
            public float motionJointThicknessMm;
            public RevealType globalRevealType;
        }
        
        /// <summary>
        /// Collection of the most important program parameters
        /// </summary>
        [Serializable] 
        public class MainParametersData
        {
            /// <summary>
            /// Default Length of a wall facade in millimeters.
            /// </summary>
            [Header("Wall Properties")]
            [Range(400, 1000000)] [SerializeField] internal float defaultWallLengthMm = 1750;
            
            [Range(400, 1000000)] [SerializeField] internal float minWallLengthMm = 400;
            
            [Range(400, 1000000)] [SerializeField] internal float maxWallLengthMm = 1000000;
            
            /// <summary>
            /// Default Height of a wall facade in millimeters.
            /// </summary>
            [Range(50, 800000)] [SerializeField] internal float wallHeightMm = 1020f;
            
            /// <summary>
            /// Spacing between adjacent walls in meters.
            /// </summary>
            [Range(0.05f, 1f)] public float wallSpacingMeters = 0.1f;
        
            /// <summary>
            /// Width of a mortar joint in millimeters.
            /// </summary>
            [Range(5, 15)] [SerializeField] internal float mortarThicknessMm = 10;
            
            /// <summary>
            /// Length of a standard brick in millimeters.
            /// </summary>
            [Header("Brick Properties")] 
            [Range(160, 280)] [SerializeField] internal float wholeBrickLengthMm = 210;

            // /// <summary>
            // /// Thickness of a standard brick in millimeters.
            // /// </summary>
            // [Range(50, 100)] [SerializeField] internal float brickThicknessMm = 65;
            
            /// <summary>
            /// Height of a standard brick in millimeters.
            /// </summary>
            [Range(30, 80)] [SerializeField] public float brickHeightMm = 50;
            
            /// <summary>
            /// Minimum length of brick before it's considered faulty, in millimeters.
            /// </summary>
            [Range(30, 60)] [SerializeField] internal float minimumBrickLengthMm = 45f;
            
            /// <summary>
            /// Width of a motion-joint in millimeters.
            /// </summary>
            [Header("Motion Joint Properties")]
            [Range(5, 15)] [SerializeField] internal float motionJointThicknessMm = 5;
            
            /// <summary>
            /// Width of the visual motion-joint edge line.
            /// </summary>
            [Range(0.5f, 5f)] [SerializeField] internal float motionJointEdgeVisualLineThicknessPixels = 0.75f;
            
            /// <summary>
            /// Width of the visual motion-joint edge line.
            /// </summary>
            [Header("Reference Grid Lines Properties")]
            [Range(0.5f, 5f)] [SerializeField] internal float referenceGridLineVisualThicknessPixels = 0.75f;

            /// <summary>
            /// Size of a new rectangular cutout in meters.
            /// </summary>
            [Header("Rectangular Cutout Properties")]
            [SerializeField] internal Vector2 newRectCutoutSizeMm = new(530, 455);
            
            /// <summary>
            /// Default Lintel type for new rectangular cutouts.
            /// </summary>
            [SerializeField] internal LintelType defaultRectCutoutLintelType;
            
            /// <summary>
            /// If all new cutouts should have a reveal by default
            /// </summary>
            [SerializeField] internal bool newRectCutoutHasReveal;
            
            /// <summary>
            /// Default reveal type for new rectangular cutouts.
            /// </summary>
            [SerializeField] internal RevealType defaultRectCutoutRevealType;
            
            /// <summary>
            /// Default depth of a reveal in brick increments
            /// </summary>
            [SerializeField] internal int defaultRectCutoutRevealDepth;
        
            [Header("Pitch Cutout Properties")]
            [SerializeField] [Range(10, 60)] internal float newPitchCutoutDefaultPitchAngleDegree = 10f;
            [SerializeField] [Range(10, 60)] internal float newPitchCutoutPitchAngleDegreeMinValue = 10f;
            [SerializeField] [Range(10, 60)] internal float newPitchCutoutPitchAngleDegreeMaxValue = 60f;
            
            [SerializeField] [Range(1, 10)] internal int newPitchCutoutLevelHeightMinBricks = 5;
            
            /// <summary>
            /// Default layer type.
            /// </summary>
            [Header("Stands And Layers Properties")]
            [SerializeField] internal LayerType defaultLayerType;
            
            /// <summary>
            /// Default stand type.
            /// </summary>
            [SerializeField] internal StandType defaultStandType;  
            
            /// <summary>
            /// Thickness of a brick in millimeters, found from whole length and mortar thickness.
            /// </summary>
            public float BrickThicknessMm => (wholeBrickLengthMm - mortarThicknessMm) * 0.5f;
            
            /// <summary>
            /// Length of a standard 1/4-th brick in millimeters.
            /// </summary>
            public float QuarterBrickLengthMm => HalfBrickLengthMm * 0.5f - mortarThicknessMm * 0.5f;
            
            /// <summary>
            /// Length of a standard Half brick in millimeters.
            /// </summary>
            public float HalfBrickLengthMm => (wholeBrickLengthMm - mortarThicknessMm) * 0.5f;
            
            /// <summary>
            /// Length of two double bricks and a mortar thickness in millimeters.
            /// </summary>
            public float DoubleBrickLengthMm => wholeBrickLengthMm * 2f + mortarThicknessMm;
            
            /// <summary>
            /// Length of a standard 3/4 brick in millimeters.
            /// </summary>
            public float ThreeQuartersBrickLengthMm => wholeBrickLengthMm * 0.75f - mortarThicknessMm * 0.25f;
            
            /// <summary>
            /// Length of a standard 3/4 brick in millimeters.
            /// </summary>
            public float FaultyLengthRange => wholeBrickLengthMm * 0.75f - mortarThicknessMm * 0.25f;
        }
        
        /// <summary>
        /// Collection of the global colors
        /// </summary>
        [Serializable] 
        public class GlobalColorsData
        {
            /// <summary>
            /// Normal bricks base color.
            /// </summary>
            [SerializeField] internal Color brickBaseColor = new(0.8f, 0.3f, 0.3f);
            
            /// <summary>
            /// Faulty bricks color, in the case of cut bricks.
            /// </summary>
            [SerializeField] internal Color faultyBrickColor = new(1f, 0f, 0f, 1f);
            
            /// <summary>
            /// Removed area color, for motion joint, rect cutouts and interlocking areas on wall.
            /// </summary>
            [SerializeField] internal Color removedAreaColor = new(0.2f, 0.2f, 0.2f, 1f);
            
            /// <summary>
            /// Mortar color to fill in between facade view brick spaces.
            /// </summary>
            [SerializeField] internal Color mortarColor = new(0.7f, 0.7f, 0.7f);
            
            /// <summary>
            /// Hover highlight brick color.
            /// </summary>
            [SerializeField] internal Color highlightBrickColor = new(1f, 1f, 0f, 0.2f);
            
            /// <summary>
            /// New rectangular/pitch cutout/motion joint's placement guide line's color.
            /// </summary>
            [SerializeField] internal Color objectSnapPlacementGuideIndicatorColor = new(1f, 1f, 1f, 0.8f);
            
            /// <summary>
            /// New motion joint placement guide line's color in precise mode.
            /// </summary>
            [SerializeField] internal Color motionJointPreciseLineIndicatorColor = new(1f, 0.5f, 0f, 0.8f);
            
            
            /// <summary>
            /// Color of a motion joint line in normal state.
            /// </summary>
            [SerializeField] internal Color motionJointLineVisualColor;
            
            /// <summary>
            /// Color of a motion joint line of mortar thickness.
            /// </summary>
            [SerializeField] internal Color motionJointMortarThicknessLineVisualColor;
            
            /// <summary>
            /// Color of a motion joint line in highlighted state.
            /// </summary>
            [SerializeField] internal Color motionJointLineVisualHighlightedColor;
            
            /// <summary>
            /// Color of a motion joint line in normal state.
            /// </summary>
            [SerializeField] internal Color referenceGridLineVisualColor;
            
            /// <summary>
            /// Color of a motion joint line in highlighted state.
            /// </summary>
            [SerializeField] internal Color referenceGridLineVisualHighlightedColor;
            
            /// <summary>
            /// Color of L-Type Lintel line.
            /// </summary>
            [SerializeField] internal Color lTypeLintelVisualColor;
            
            /// <summary>
            /// Color of T-Type Lintel line.
            /// </summary>
            [SerializeField] internal Color tTypeLintelVisualColor;

            /// <summary>
            /// Color of top view new segment placement line indicator.
            /// </summary>
            [SerializeField] internal Color topViewWallSegmentPlacementIndicatorColor;
            
            /// <summary>
            /// Color of top view segment open end indicator lines.
            /// </summary>
            [SerializeField] internal Color topViewWallSegmentFloorPlanOpenEndIndicatorColor;
            
            /// <summary>
            /// Color of text label of non-faulty brick.
            /// </summary>
            [SerializeField] internal Color brickLabelRegularColor;
            
            /// <summary>
            /// Color of text label of faulty brick.
            /// </summary>
            [SerializeField] internal Color brickLabelFaultyColor;
        }
        
        [Serializable]
        internal struct RowBricksData
        {
            internal int RowIndex;
            internal List<BrickData> RowBricks;
        }
    
        [Serializable]
        internal struct BrickData : IEquatable<BrickData>
        {
            internal int RowIndex;
            internal int SegmentIndex;
            internal int BrickIndex;
            internal float LengthMm;
            internal float2 PositionsXMm;

            internal float SnapQuarterPosXMm;
            internal float SnapHalfPosXMm;
            internal float SnapThreeFourthPosXMm;

            internal bool IsWholeLength;
            internal bool IsThreeQuarterLength;
        
            internal bool IsInsidePitchCutout;
            internal bool IsFaulty;

            internal FaultyBrickReason FaultReason;

            internal bool IsValid => LengthMm > 0;

            public bool Equals(BrickData other)
            {
                return RowIndex == other.RowIndex && SegmentIndex == other.SegmentIndex &&
                       BrickIndex == other.BrickIndex && LengthMm.Equals(other.LengthMm) &&
                       PositionsXMm.Equals(other.PositionsXMm) && SnapQuarterPosXMm.Equals(other.SnapQuarterPosXMm) &&
                       SnapHalfPosXMm.Equals(other.SnapHalfPosXMm) &&
                       SnapThreeFourthPosXMm.Equals(other.SnapThreeFourthPosXMm) &&
                       IsWholeLength == other.IsWholeLength && IsThreeQuarterLength == other.IsThreeQuarterLength &&
                       IsInsidePitchCutout == other.IsInsidePitchCutout && IsFaulty == other.IsFaulty &&
                       FaultReason == other.FaultReason;
            }

            public override bool Equals(object obj)
            {
                return obj is BrickData other && Equals(other);
            }

            public override int GetHashCode()
            {
                var hashCode = new HashCode();
                hashCode.Add(RowIndex);
                hashCode.Add(SegmentIndex);
                hashCode.Add(BrickIndex);
                hashCode.Add(LengthMm);
                hashCode.Add(PositionsXMm);
                hashCode.Add(SnapQuarterPosXMm);
                hashCode.Add(SnapHalfPosXMm);
                hashCode.Add(SnapThreeFourthPosXMm);
                hashCode.Add(IsWholeLength);
                hashCode.Add(IsThreeQuarterLength);
                hashCode.Add(IsInsidePitchCutout);
                hashCode.Add(IsFaulty);
                hashCode.Add((int) FaultReason);
                return hashCode.ToHashCode();
            }
        }

        [Serializable]
        internal enum FaultyBrickReason
        {
            None,
            ShorterThanMinLength,       // Brick is less than 45mm
            LinedUpTooCloseToAnotherRowBrickMortar,       // Vertical mortar lines of two vertically adjacent bricks are lining up to be less than within 45mm.
            LengthWithinFaultRange        // Length of brick falls within faulty range (105mm <-> 139mm)
        }
    
        [Serializable]
        internal struct WallPartSegment
        {
            internal int Index;
            internal float2 BoundsXMm;
            internal float LengthMm;
            internal bool IsFirstSegment;
            internal bool IsLastSegment;
            internal bool IsStartBrickRow0HalfOffset;
            internal bool IsEndCutRow0BrickLessThanThreeQuarter;        // Not relevant to segments which end at wall ending,// mainly used in part segments before or in-between motion joints.
            internal bool IsLastSegmentRow0HalfBrickEnding;         // Used for Last segment ONLY, for a wall.
            internal float EndCutBrickRow0LengthMm;
        }
        
        [Serializable] public struct WallData : IEquatable<WallData>
        {
            /// <summary>
            /// Creates a new wall segment based on an existing one
            /// </summary>
            /// <param name="wallData">The source wall segment</param>
            public WallData(WallData wallData)
            {
                uuid = wallData.uuid;
                
                lengthMeters = wallData.lengthMeters;
                lengthMm = wallData.lengthMeters * 1000f;
                isRow0StartWithHalfBrick = wallData.isRow0StartWithHalfBrick;
                isDesignClosingWall = wallData.isDesignClosingWall;
                floorPlanWallDirection = wallData.floorPlanWallDirection;
                floorPlanVisualPosition = wallData.floorPlanVisualPosition;

                rectCutouts = wallData.rectCutouts;
                motionJoints = wallData.motionJoints;
                referenceGridLinesHorizontal = wallData.referenceGridLinesHorizontal;
                referenceGridLinesVertical = wallData.referenceGridLinesVertical;
                leftPitchCutout = wallData.leftPitchCutout;
                rightPitchCutout = wallData.rightPitchCutout;
            }
            
            /// <summary>
            /// A unique UUID assigned to the wall segment during creation.
            /// This identifies and makes it easier to modify the wall segment from frontend later after creation.
            /// </summary>
            public string uuid;
            
            /// <summary>
            /// Length in meters.
            /// </summary>
            public float lengthMeters;
            
            /// <summary>
            /// Length in mm.
            /// </summary>
            public float lengthMm;
            
            /// <summary>
            /// Whether the first row's first brick starts with half brick.
            /// </summary>
            public bool isRow0StartWithHalfBrick;
            
            /// <summary>
            /// Indicates whether this wall segment is linked to the first wall segment, closing the design.
            /// </summary>
            public bool isDesignClosingWall;

            /// <summary>
            /// Indicates the wall segments visual direction.
            /// </summary>
            public Direction floorPlanWallDirection;
            
            /// <summary>
            /// Indicates the wall segments visual position.
            /// </summary>
            public Vector3 floorPlanVisualPosition;

            /// <summary>
            /// Collection of rect cutouts.
            /// </summary>
            public List<RectCutout> rectCutouts;
            
            /// <summary>
            /// Collection of motion joints.
            /// </summary>
            public List<MotionJoint> motionJoints;
            
            /// <summary>
            /// Collection of horizontal reference grid lines.
            /// </summary>
            public List<ReferenceGridLine> referenceGridLinesHorizontal;
            
            /// <summary>
            /// Collection of vertical reference grid lines.
            /// </summary>
            public List<ReferenceGridLine> referenceGridLinesVertical;
            
            /// <summary>
            /// Left pitch cutout data, the Boolean in Tuple shows whether pitch cutout exists or not for this side.
            /// </summary>
            public PitchCutout leftPitchCutout;
            
            /// <summary>
            /// Right pitch cutout data, the Boolean in Tuple shows whether pitch cutout exists or not for this side.
            /// </summary>
            public PitchCutout rightPitchCutout;
            
            // /// <summary>
            // /// Collection of layers.
            // /// </summary>
            // public List<LayerData> layers;
            //
            // /// <summary>
            // /// Collection of joint fillers.
            // /// </summary>
            // public List<JointFiller> jointFillers;
            //
            // /// <summary>
            // /// Collection of bridges.
            // /// </summary>
            // public List<Bridge> bridges;
            //
            // /// <summary>
            // /// Collection of stands.
            // /// </summary> 
            // public List<Stand> stands;
            //
            // /// <summary>
            // /// Collection of stoppers.
            // /// </summary> 
            // public List<Stopper> stoppers;
            //
            // /// <summary>
            // /// Collection of anchors.
            // /// </summary>
            // public List<Anchor> anchors;
            
            /// <summary>
            /// Is this wall segment equal to another one by UUID?
            /// </summary>
            /// <param name="other">To be compared with wall segment.</param>
            /// <returns>Whether the two wall segments are equal.</returns>
            public bool Equals(WallData other) => uuid == other.uuid;

            /// <summary>
            /// Is this wall segment equal to another one by UUID?
            /// </summary>
            /// <param name="obj">To be compared with wall segment.</param>
            /// <returns>Whether the two wall segments are equal.</returns>
            public override bool Equals(object obj) => obj is WallData other && Equals(other);

            // /// <summary>
            // /// Is this wall segment equal to another one by UUID?
            // /// </summary>
            // /// <returns>Whether the two wall segments are equal.</returns>
            public override int GetHashCode() => uuid.GetHashCode();
        }
        
        // Cutout structure with tracking of user's original request.
        [Serializable]
        public struct RectCutout : IEquatable<RectCutout>
        {
            public float2 userReqBottomRightPosMm; // User's original request bottom-right position.
            public float2 userReqSizeMm;
            
            public float2 finalBottomRightPosMm; // Final adjusted bottom-right position.
            public float2 finalClampedSizeMm;
            
            public int2 anchorBrickId;
            
            public LintelType lintelType;

            internal bool IsValid => finalClampedSizeMm.x > 0;
            
            internal float LeftEdgeXMm => finalBottomRightPosMm.x - finalClampedSizeMm.x;
            
            internal float TopEdgeYMm => finalBottomRightPosMm.y + finalClampedSizeMm.y;
            
            // internal bool IsPositionFallingInsideCutout(float2 posMm) => userDesiredPosition.x - rectRectCutout.size.x;
            
            public bool Equals(RectCutout other)
            {
                return userReqBottomRightPosMm.Equals(other.userReqBottomRightPosMm)
                       && userReqSizeMm.Equals(other.userReqSizeMm)
                       && finalBottomRightPosMm.Equals(other.finalBottomRightPosMm)
                       && finalClampedSizeMm.Equals(other.finalClampedSizeMm)
                       && anchorBrickId.Equals(other.anchorBrickId)
                       && lintelType.Equals(other.lintelType);
            }

            public override bool Equals(object obj) =>
                obj is RectCutout other && Equals(other);

            public override int GetHashCode()
            {
                var hashCode = new HashCode();
                hashCode.Add(userReqBottomRightPosMm);
                hashCode.Add(userReqSizeMm);
                hashCode.Add(finalBottomRightPosMm);
                hashCode.Add(finalClampedSizeMm);
                hashCode.Add(anchorBrickId);
                hashCode.Add(lintelType);
                return hashCode.ToHashCode();
            }
        }
        
        [Serializable]
        public struct PitchCutout : IEquatable<PitchCutout>
        {
            public bool isPlaced;
            public bool isLeftSideDirection;
            public float pitchTanValue;
            public float centerOffsetMm;
            public float levelHeightMm;
            public float pitchDegree;

            public float2 wallLocalTopCornerMeters;
            public float2 wallLocalCenterOffsetMm;
            public float wallLocalLevelHeightMeters;

            public bool Equals(PitchCutout other)
            {
                return wallLocalTopCornerMeters.Equals(other.wallLocalTopCornerMeters)
                       && wallLocalCenterOffsetMm.Equals(other.wallLocalCenterOffsetMm)
                       && wallLocalLevelHeightMeters.Equals(other.wallLocalLevelHeightMeters)
                       && isLeftSideDirection.Equals(other.isLeftSideDirection)
                       && pitchTanValue.Equals(other.pitchTanValue)
                       && centerOffsetMm.Equals(other.centerOffsetMm)
                       && levelHeightMm.Equals(other.levelHeightMm)
                       && pitchDegree.Equals(other.pitchDegree);
            }

            public override bool Equals(object obj) => obj is PitchCutout other && Equals(other);

            public override int GetHashCode()
            {
                return HashCode.Combine(isLeftSideDirection, centerOffsetMm,
                    levelHeightMm, pitchDegree, pitchTanValue, wallLocalTopCornerMeters,
                    wallLocalCenterOffsetMm, wallLocalLevelHeightMeters);
            }
        }

        [Serializable]
        public struct MotionJoint : IEquatable<MotionJoint>
        {
            public float xPositionMm;
            public float thicknessMm;
            
            internal bool IsValid => thicknessMm > 0;
            
            internal float HalfThicknessMm => thicknessMm * 0.5f;
            
            internal float LeftEdgePosXMm => xPositionMm - HalfThicknessMm;
            internal float RightEdgePosXMm => xPositionMm + HalfThicknessMm;

            public bool Equals(MotionJoint other) => xPositionMm.Equals(other.xPositionMm)
                                                     && thicknessMm.Equals(other.thicknessMm);

            public override bool Equals(object obj) => obj is MotionJoint other && Equals(other);

            public override int GetHashCode() => HashCode.Combine(xPositionMm, thicknessMm);
        }
        
        [Serializable]
        public struct ReferenceGridLine : IEquatable<ReferenceGridLine>
        {
            public bool isHorizontal;
            public float2 positionMm;

            public bool Equals(ReferenceGridLine other) => positionMm.Equals(other.positionMm)
                                                           && isHorizontal.Equals(other.isHorizontal);

            public override bool Equals(object obj) => obj is MotionJoint other && Equals(other);

            public override int GetHashCode() => HashCode.Combine(isHorizontal, positionMm);
        }
        
        public struct NearestMotionJointSnapData
        {
            public float NearestXPositionMm;
            public readonly float MotionJointWidthMm;

            public NearestMotionJointSnapData(float xPos, float rowY, float widthMm)
            {
                NearestXPositionMm = xPos;
                MotionJointWidthMm = widthMm;
            }
        }
        
        public struct NewReferenceGridLineData
        {
            public bool IsHorizontal;
            public float2 PositionMm;

            public NewReferenceGridLineData(bool isHorizontal, float2 pos)
            {
                IsHorizontal = isHorizontal;
                PositionMm = pos;
            }
        }
        
        private class EnumLabelAttribute : PropertyAttribute
        {
            public string Label { get; private set; }
        
            public EnumLabelAttribute(string label)
            {
                Label = label;
            }
        }
        
        [Serializable]
        public class BomRow
        {
            public int quantity;
            public string unit;
            public string description;
            public string remark;
        }

        public struct GuidanceLineData
        {
            public bool IsFirstWallStartLine;
            public bool IsEndSide;
            public Transform TopViewLineObject;
            public Vector3 LineStartPosition;
            public Direction Direction;
        }
        
        /// <summary>
        /// Returns the state of ignore zone checks for creating/updating an existing wall element, and whether it clashes with any other element on a wall and why.
        /// Each reason's value tuple returns a validity bool state along with the clashing item's on-wall index.
        /// </summary>
        internal struct WallElementPlacementValidityState
        {
            internal int WallIndex;
            
            internal WallElementPlacementValidityAndData IsOutsideWallStartZoneForWallIndex;
            internal WallElementPlacementValidityAndData IsOutsideWallEndZoneForWallIndex;
            
            internal WallElementPlacementValidityAndData IsTooCloseToMotionJointWithIndex;
            internal WallElementPlacementValidityAndData IsTooCloseToRectCutoutEdgeWithIndex;        // The direction parameter shows which side's edge of rect cutout we are clashing with.

            internal bool IsAnyInvalidState => IsOutsideWallStartZoneForWallIndex.IsInvalid
                                               || IsOutsideWallEndZoneForWallIndex.IsInvalid
                                               || IsTooCloseToMotionJointWithIndex.IsInvalid
                                               || IsTooCloseToRectCutoutEdgeWithIndex.IsInvalid;
        }

        internal struct WallElementPlacementValidityAndData
        {
            internal readonly bool IsInvalid;
            internal readonly int ProximityObjectIndex;
            internal readonly GeneralDirection ProximityObjectEdgeDirection;

            internal WallElementPlacementValidityAndData(bool isInvalid, int proximityObjectIndex,
                GeneralDirection proximityObjectEdgeDirection = default)
            {
                IsInvalid = isInvalid;
                ProximityObjectIndex = proximityObjectIndex;
                ProximityObjectEdgeDirection = proximityObjectEdgeDirection;
            }
        }

        #endregion Classes & Structs
    }
}