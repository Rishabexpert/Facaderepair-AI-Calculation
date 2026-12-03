using System.Collections.Generic;
using ShaderRevamp.Scripts.Frontend.SideView;
using Unity.Mathematics;
using UnityEngine;

using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts
{
    /// <summary>
    /// Analytical mortar pattern calculator with all complex masonry rules.
    /// This static calculator class has been closely matched with the shader version of this project's masonry visualization.
    /// The fragment shader (GPU side) does the job of rendering the wall with any amount of bricks (Even millions) efficiently,
    /// while the CPU-suited calculations such as calculating snap positions, lengths, or any other analytical tasks on small or massive walls alike,
    /// which would otherwise slow down the shader, are done here.

    /// From here, we calculate all possible snap positions on each brick, their lengths, and state, while respecting each rule written below -->

    /// Rule 1: Left edge half-brick compensation for bricks cut by any cutout/motion joint left edge, to be less than 45mm on a row.
    
    /// Rule 2: Imperfect-mirror based pattern restarts, where if a motion joint cuts a brick on bottom-most row less than 155mm, then next segment starts with a half brick.
    /// Otherwise, if motion joint cuts the bottom row brick greater than or equal to 155mm, next segment starts with a full brick.
    
    /// Rule 3: Rectangular cutouts are position clamped to always find and clamp their bottom-right anchor to the nearest half or full brick positions only,
    /// in its wall segment, keeping track of user's original position request.
    /// The same stands true for clamping their heights vertically, where the top edge of a cutout is adjusted to always
    /// fit between the closest mortar line on a row that it can find, while keeping track of the user's original size request.

    /// Rule 4: The motion joint thickness while placing a new one, is mostly always the default (5mm).
    /// But for a specific scenario, if the wall is of grid-length (No cut bricks at the end) and user hover's the pointer over a mortar line on any row,
    /// the thickness is of the new motion joint will be that of the mortar (10mm), only for this specific scenario.

    /// Rule 5: When placing a new rectangular cutout or motion joint, there is always a safety 'ignore-zone' margin of
    /// at least a two-stretch (two whole brick) length gap from the start and end of wall segment and other existing rectangular cutouts and motion joints, on the wall,
    /// within which a new rectangular cutout/motion joint cannot be placed. The wall ending 2-brick distance also adds in any ending cut bricks in this margin if any.

    /// Rule 6: Walls always end either in half or full bricks only, on alternating rows. The bottom-most row's brick being half or full,
    /// depends on the grid-length based 'n-value' formula, which is what decides the half/full brick state on bottom row, at the wall end.
    /// Only the wall length influences each row's last brick on the wall, nothing else. The rest of the pattern follows in an alternating manner vertically, from the bottom row's half/full brick.
    /// The pattern preceding these row-ending bricks on the wall, will automatically add cut/compensation bricks right behind the ending brick and preceding brick, on each row, if needed.

    /// Rule 7: All bricks which fully fall above/outside any pitch cutout's area in the wall (Not inside a pitch cutout line by even 1mm),
    /// for all four of its corners, are marked as 'to-be-excluded' in the BOM.

    /// Rule 8: Faulty bricks are marked so if they match any of these criteria -
    /// 1. Length less than min length (45mm),
    /// 2. Length between faulty range (105-139mm),
    /// 3. Mortar lines of brick lining up with another brick on another row, with their distances closes than 45mm.

    /// Rule 9: Bricks on a given facade, which fall on rows which are ending with 'connection-area' empty spaces, between consecutive walls,
    /// due to the interlocking pattern of walls, are excluded from the BOM.
    
    /// </summary>
    internal static class MortarPatternCalculator
    {
        // Class-level reusable buffers (sized for worst-case row)
        private static readonly List<BrickData> ReusableRowBricks = new(6000);
        private static List<BrickData> _reusableSegmentBricks = new(6000);
        
        internal static void CalculateWallBrickPositions(UnityWallFacade wall, ref WallData w, MainParametersData d, out WallPartSegment[] partSegments, out RowBricksData[] brickPositions)
        {
            var oneRowHeightMm = d.brickHeightMm + d.mortarThicknessMm;
            var totalRows = Mathf.CeilToInt(d.wallHeightMm / oneRowHeightMm);
            
            partSegments = new WallPartSegment[w.motionJoints.Count + 1];
            brickPositions = new RowBricksData[totalRows];
            
            if (w.lengthMm < 1)
            {
                // Initialize all rows with empty lists.
                for (var i = 0; i < totalRows; i++)
                {
                    brickPositions[i] = new RowBricksData
                    {
                        RowIndex = i,
                        RowBricks = new List<BrickData>()
                    };
                }
        
                partSegments[0] = new WallPartSegment(); // Initialize first segment.
                return;
            }
            
            var wholeBrickMm = d.wholeBrickLengthMm;      // 210mm
            var threeQuarterBrickMm = d.ThreeQuartersBrickLengthMm;       // 155mm
            var halfBrickMm = d.HalfBrickLengthMm;      // 100mm
            var quarterBrickMm = d.QuarterBrickLengthMm;      // 45mm
            
            var mortarThicknessMm = d.mortarThicknessMm;      // 10mm
            var minBrickLengthMm = d.minimumBrickLengthMm;        // 5mm
            
            var wholeBrickWithMortarMm = wholeBrickMm + mortarThicknessMm;      // 220mm
            
            var orderedMotionJoints = w.motionJoints.ToArray();

            // First calculate all part segments with motion joint information only.
            CalculatePartSegments(w.isDesignClosingWall, w.isRow0StartWithHalfBrick, ref partSegments, w.isRow0StartWithHalfBrick, w.lengthMm,
                wholeBrickMm, wholeBrickWithMortarMm, threeQuarterBrickMm, halfBrickMm, mortarThicknessMm, orderedMotionJoints);
            
            // First, re-snap all cutouts to valid positions in the new segment.
            ResnapCutoutsToSegmentPatterns(ref w.rectCutouts, partSegments,
                halfBrickMm, mortarThicknessMm, d.brickHeightMm);
            
            var orderedRectCutouts = w.rectCutouts.ToArray();

            // Now process rows with correctly positioned cutouts.
            for (var r = 0; r < totalRows; r++)
            {
                brickPositions[r] = ProcessRow(r, totalRows - 1, oneRowHeightMm, w.lengthMm, d.wallHeightMm, wholeBrickMm,
                    wholeBrickWithMortarMm, quarterBrickMm, threeQuarterBrickMm, halfBrickMm, mortarThicknessMm, 
                    minBrickLengthMm, partSegments, orderedMotionJoints, orderedRectCutouts, w.leftPitchCutout, w.rightPitchCutout, ref brickPositions,
                    wall.IsLeftOpen, wall.IsRightOpen);
            }
        }

        private static void CalculatePartSegments(bool isDesignClosingWall, bool isStartRow0HalfBrick, ref WallPartSegment[] partSegments, bool wallStartHalfBrickRow0, float wallLengthMm,
            float wholeBrickLengthMm, float wholeBrickWithMortarLengthMm, float threeQuartBrickLengthMm, float halfBrickLengthMm, float mortarThicknessMm,
            MotionJoint[] orderedMotionJoints)
        {
            var isLasSegRow0HalfBrick = ShouldWallRow0EndWithHalfBrick(isDesignClosingWall, isStartRow0HalfBrick, wholeBrickLengthMm, mortarThicknessMm, wallLengthMm);
            
            // By default, the entire wall is added as the first and only wall segment, so it's both the first and last segment.
            partSegments[0] = new WallPartSegment {
                    Index = 0,
                    BoundsXMm = new float2(0, wallLengthMm),
                    LengthMm = wallLengthMm,
                    IsFirstSegment = true,
                    IsLastSegment = true,
                    IsStartBrickRow0HalfOffset =  wallStartHalfBrickRow0,
                    IsEndCutRow0BrickLessThanThreeQuarter = false,
                    IsLastSegmentRow0HalfBrickEnding = isLasSegRow0HalfBrick,
                    EndCutBrickRow0LengthMm = isLasSegRow0HalfBrick ? halfBrickLengthMm : wholeBrickLengthMm
            };
            
            // Debug.Log($"wallLengthMm length: {wallLengthMm}");
            // Debug.Log($"orderedMotionJoints length: {orderedMotionJoints.Length}");

            // If any motion joint(s) exist, split up the wall.
            if (orderedMotionJoints is {Length: > 0})
            {
                // First limit the first wall segment to the first encountered motion joint from left.
                partSegments[0].BoundsXMm.y = orderedMotionJoints[0].LeftEdgePosXMm;

                partSegments[0].EndCutBrickRow0LengthMm = GetSegmentEndingCutBrickLength(orderedMotionJoints[0].LeftEdgePosXMm,
                    partSegments[0].IsStartBrickRow0HalfOffset, wholeBrickLengthMm, wholeBrickWithMortarLengthMm, halfBrickLengthMm, mortarThicknessMm);
                
                partSegments[0].IsEndCutRow0BrickLessThanThreeQuarter = IsBrickLessThanThreeQuart(threeQuartBrickLengthMm, partSegments[0].EndCutBrickRow0LengthMm);
                partSegments[0].IsLastSegment = false;
                partSegments[0].IsLastSegmentRow0HalfBrickEnding = false;
                
                // Then add in more segments after first motion joint, until the wall end.
                for (var i = 0; i < orderedMotionJoints.Length; i++)
                {
                    // If this is the final right-most motion joint, then the wall ending is this new segment's ending position,
                    // else, the next motion joint's left edge is the ending for this segment.
                    var isFinalSegment = i >= orderedMotionJoints.Length - 1;
                    var segmentEndXMm = isFinalSegment ? wallLengthMm : orderedMotionJoints[i + 1].LeftEdgePosXMm;
                    
                    // Get this new segment's length and then the ending cut brick length and status
                    var newSegmentLengthMm = segmentEndXMm - orderedMotionJoints[i].RightEdgePosXMm;
                    
                    var endCutBrickLength = GetSegmentEndingCutBrickLength(newSegmentLengthMm,
                        partSegments[i].IsEndCutRow0BrickLessThanThreeQuarter, wholeBrickLengthMm, wholeBrickWithMortarLengthMm, halfBrickLengthMm, mortarThicknessMm);
                    
                    // Add this new part segment, starting from this motion joint's right edge, until the next point (Next motion joint's left edge/wall end)
                    var newSegment = new WallPartSegment
                    {
                        Index = i + 1,
                        BoundsXMm = new float2(orderedMotionJoints[i].RightEdgePosXMm, segmentEndXMm),
                        LengthMm = Mathf.Clamp(segmentEndXMm - orderedMotionJoints[i].RightEdgePosXMm, 0, Mathf.Infinity),
                        IsFirstSegment = false,
                        IsLastSegment = isFinalSegment,
                        IsStartBrickRow0HalfOffset = partSegments[i].IsEndCutRow0BrickLessThanThreeQuarter,
                        IsEndCutRow0BrickLessThanThreeQuarter = IsBrickLessThanThreeQuart(threeQuartBrickLengthMm, endCutBrickLength),
                        EndCutBrickRow0LengthMm = endCutBrickLength
                    };

                    // If this is the final (last) segment, record the wall's ending brick pattern once again.
                    if (isFinalSegment)
                        newSegment.IsLastSegmentRow0HalfBrickEnding = isLasSegRow0HalfBrick;
                    
                    // Add this new segment to the list.
                    partSegments[i + 1] = newSegment;
                }
            }
        }
        
        // Get the length of brick getting cut by a segment end, Without applying the less-than-minimum-size-left-compensation rule.
        private static float GetSegmentEndingCutBrickLength(float segmentLengthMm, bool isHalfBrickOffset, float wholeBrickLengthMm,
            float wholeBrickWithMortarLengthMm, float halfBrickLengthMm, float mortarThicknessMm)
        {
            // Simulate the brick pattern for this segment here to determine the segment ending cut brick length.
            var curBrickStartX = isHalfBrickOffset ? halfBrickLengthMm + mortarThicknessMm : 0;
            var curBrickWholeEndX = curBrickStartX + wholeBrickLengthMm;

            // Walk in whole brick steps until the cut brick.
            while (curBrickWholeEndX < segmentLengthMm)
            {
                curBrickStartX += wholeBrickWithMortarLengthMm;
                curBrickWholeEndX = curBrickStartX + wholeBrickLengthMm;
            }
            
            var cutLength = segmentLengthMm - curBrickStartX;
    
            // If negative, joint is in mortar zone - treat as full brick cut (pattern continues normally)
            if (cutLength < 0 || cutLength > wholeBrickLengthMm)
                return wholeBrickLengthMm;
            
            // We found the brick which is getting cut, get its original cut length (Not applying the less-than-minimum-size-left-compensation rule yet).
            return segmentLengthMm - curBrickStartX;
        }

        // Tells us whether a non-compensated cut brick in a segment (On left side of motion joint/rect cutout left edges),
        // was cut such that it was less than three-quarter length or not.
        private static bool IsBrickLessThanThreeQuart(float threeQuartBrickLengthMm, float cutBrickLengthMm)
            => cutBrickLengthMm < threeQuartBrickLengthMm;

        private static RowBricksData ProcessRow(int rowIndex, int topMostRowIndex, float rowHeightMm, float wallLengthMm, float wallHeightMm,
            float whlBkLen, float whlBkWithMortarLen, float qrtBkLen, float thrQrtBkLen, float halfBkLen, float mortarThicknessMm,
            float minBrickLengthMm, WallPartSegment[] partSegments, MotionJoint[] orderedMotionJoints,
            RectCutout[] orderedRectCutouts, PitchCutout leftPitchCutoutData, PitchCutout rightPitchCutoutData,
            ref RowBricksData[] wallBricksData, bool isLeftOpen, bool isRightOpen)
        {
            ReusableRowBricks.Clear(); // Reuse instead of new

            var prevRowBricks = rowIndex > 0 ? wallBricksData[rowIndex - 1].RowBricks : null;
            
            var rowStartYPosMm = rowIndex * rowHeightMm;
            var rowBrickStartAfterMortarLineYPosMm = rowStartYPosMm + mortarThicknessMm;
            var rowBrickEndYPosMm = rowStartYPosMm + rowHeightMm;

            // Process individual part segments based on motion joint positions (If any exist).
            foreach (var segment in partSegments)
            {
                _reusableSegmentBricks.Clear();
                
                // Check whether row starts from half brick offset or not, based on segment's row0 start brick, as well as row index.
                // Because our part segments have cascading pattern restarts taken care of due to being processed sequentially from start to end of wall,
                // we can rely on the segment's isStartBrickRow0HalfOffset property here to account for cascading pattern restarts.
                var isSegmentRowStartHalfOffset = rowIndex % 2 == (segment.IsStartBrickRow0HalfOffset ? 0 : 1);

                var curSegBrickStartX = segment.BoundsXMm.x;
                var curSegBrickIndex = 0;
                
                while (curSegBrickStartX < segment.BoundsXMm.y)       // Walk brick-by-brick till segment end length for this row.
                {
                    var isHalfBrickAtSegmentStart = isSegmentRowStartHalfOffset && curSegBrickIndex < 1;
                    
                    // If we're starting from a half brick offset segment row, and we are at the start, account for the half brick, else use whole bricks.
                    var curSegBrickIdealEndX = curSegBrickStartX + (isHalfBrickAtSegmentStart ? halfBkLen : whlBkLen);      // Ideal whole/half brick ending for current brick.

                    // Check whether we find a valid motion joint which is cutting into this brick.
                    // Zero allocations using arrays instead of lists/LINQ.
                    var isBrickCutByAnyMotionJoint = false;
                    for (var i = 0; i < orderedMotionJoints.Length; i++)
                    {
                        if (orderedMotionJoints[i].IsValid && orderedMotionJoints[i].xPositionMm > curSegBrickStartX && 
                            orderedMotionJoints[i].xPositionMm < curSegBrickIdealEndX)
                        {
                            isBrickCutByAnyMotionJoint = true;
                            break;
                        }
                    }
                    
                    // Check whether we find a rectangular cutout's left edge which is cutting into this brick (Brick PARTIALLY entering a rect cutout from left side).
                    var isBrickCutByAnyRectCutoutLeftEdge = false;
                    foreach (var c in orderedRectCutouts)
                    {
                        if (c.IsValid && c.LeftEdgeXMm > curSegBrickStartX && c.LeftEdgeXMm < curSegBrickIdealEndX &&
                            rowStartYPosMm >= c.finalBottomRightPosMm.y &&
                            rowStartYPosMm <= c.TopEdgeYMm - mortarThicknessMm)
                        {
                            isBrickCutByAnyRectCutoutLeftEdge = true;
                            break;
                        }
                    }
                    
                    // Check whether this brick is FULLY inside a rectangular cutout.
                    var isBrickFullyInsideAnyRectCutout = false;
                    foreach (var c in orderedRectCutouts)
                    {
                        if (c.IsValid && c.LeftEdgeXMm <= curSegBrickStartX && c.finalBottomRightPosMm.x >= curSegBrickIdealEndX
                            && rowStartYPosMm >= c.finalBottomRightPosMm.y
                            && rowStartYPosMm <= c.TopEdgeYMm - mortarThicknessMm)
                        {
                            isBrickFullyInsideAnyRectCutout = true;
                            break;
                        }
                    }
                    
                    // Check whether we find a rectangular cutout's right edge which is cutting into this brick (Brick PARTIALLY exiting a rect cutout from right side).
                    var isBrickCutAtRectCutoutRightEdge = false;
                    foreach (var c in orderedRectCutouts)
                    {
                        if (c.IsValid && curSegBrickStartX <= c.finalBottomRightPosMm.x && curSegBrickIdealEndX > c.finalBottomRightPosMm.x
                            && rowStartYPosMm >= c.finalBottomRightPosMm.y
                            && rowStartYPosMm <= c.TopEdgeYMm - mortarThicknessMm)
                        {
                            isBrickCutAtRectCutoutRightEdge = true;
                            break;
                        }
                    }
                    
                    // If this whole brick is not cut or interrupted by any motion joint or rect cutout left edge,
                    // record its start and end X positions and move on to next brick.
                    if (!isBrickCutByAnyMotionJoint && !isBrickCutByAnyRectCutoutLeftEdge && !isBrickFullyInsideAnyRectCutout && !isBrickCutAtRectCutoutRightEdge)
                    {
                        // Only add a new brick if within wall bounds.
                        if (curSegBrickIdealEndX < wallLengthMm)
                        {
                            // Add this brick as it is to the row list.
                            var brickPositionsXMm = new float2(curSegBrickStartX, curSegBrickIdealEndX);
                            var brickLengthMm = whlBkLen;
                            var brickQuarterLen = qrtBkLen;
                            var brickHalfLen = halfBkLen;
                            var brickThreeQuarterLen = thrQrtBkLen;

                            if (isHalfBrickAtSegmentStart)
                            {
                                brickLengthMm = halfBkLen;
                                brickQuarterLen = brickLengthMm * 0.25f;
                                brickHalfLen = brickLengthMm * 0.5f;
                                brickThreeQuarterLen = brickLengthMm * 0.75f;
                            }
                            
                            AddBrickDataToCollections(wallLengthMm, wallHeightMm, whlBkLen, thrQrtBkLen, minBrickLengthMm, rowIndex, rowBrickStartAfterMortarLineYPosMm, rowBrickEndYPosMm,
                                ref leftPitchCutoutData, ref rightPitchCutoutData, segment.Index, curSegBrickIndex, brickPositionsXMm, brickLengthMm,
                                curSegBrickStartX, brickQuarterLen, brickHalfLen, brickThreeQuarterLen, ref _reusableSegmentBricks);
                        }
                        
                        // If this is a half offset segment row, and we're at the first half brick, offset start position by half offset, else add whole length normally.
                        curSegBrickStartX += isHalfBrickAtSegmentStart ? halfBkLen + mortarThicknessMm : whlBkWithMortarLen;        // We add mortar thickness here to account for the mortar between consecutive bricks.
                        curSegBrickIndex++;
                        
                        // Move onto next brick in this segment row.
                        continue;
                    }

                    // Otherwise, we've reached a brick which is being cut by a motion joint.
                    // Hence, record it's cut positions and compensations if any.
                    if (isBrickCutByAnyMotionJoint)
                    {
                        MotionJoint nearestLeftMotionJoint = default;
                        for (var i = orderedMotionJoints.Length - 1; i >= 0; i--)
                        {
                            if (orderedMotionJoints[i].xPositionMm < curSegBrickIdealEndX)
                            {
                                nearestLeftMotionJoint = orderedMotionJoints[i];
                                break;
                            }
                        }
                        
                        if (!nearestLeftMotionJoint.IsValid)        // If thickness is 0, it means motion joint is not a valid one.
                        {
                            // If we're here it means no nearest motion joint was found.
                            // This ideally shouldn't be possible due to the previous check in upper scope in while block.
                            
                            Debug.Log($"Expected a motion joint before brick, starting at pos x: {curSegBrickStartX}," +
                                      $" ending whole at: {curSegBrickIdealEndX}, but no nearest motion joint found! Skipping this brick's positions!");
                            continue;
                        }
                        
                        // Debug.Log($"Found nearest motion joint at x: {nearestLeftMotionJoint.xPositionMm}, for brick index: {curSegBrickIndex} on row index: {r}");
                        
                        // Use this motion joint's left edge to determine left compensation.
                        CheckAddInterruptionLeftCutBricks(wallLengthMm, wallHeightMm, whlBkLen, halfBkLen, thrQrtBkLen, minBrickLengthMm, mortarThicknessMm, rowIndex,
                            rowBrickStartAfterMortarLineYPosMm, rowBrickEndYPosMm, ref leftPitchCutoutData, ref rightPitchCutoutData,
                            segment.Index, curSegBrickIndex, curSegBrickStartX, nearestLeftMotionJoint.LeftEdgePosXMm, ref _reusableSegmentBricks, ref prevRowBricks);

                        // Motion joint will cause a pattern reset from the right, so stop processing bricks in this segment's row and move onto the next segment.
                        break;
                    }

                    // If we've reached here, we've reached a brick which is being cut by a rect cutout's left edge.
                    // Hence, record it's cut positions and compensations if any.
                    if (isBrickCutByAnyRectCutoutLeftEdge)
                    {
                        RectCutout nearestRectCutoutLeftEdge = default;
                        for (var i = orderedRectCutouts.Length - 1; i >= 0; i--)
                        {
                            if (orderedRectCutouts[i].LeftEdgeXMm < curSegBrickIdealEndX)
                            {
                                nearestRectCutoutLeftEdge = orderedRectCutouts[i];
                                break;
                            }
                        }
                        
                        if (!nearestRectCutoutLeftEdge.IsValid)        // If thickness is 0, it means the rect cutout is not a valid one.
                        {
                            // If we're here it means no nearest rect cutout's left edge was found.
                            // This ideally shouldn't be possible due to the previous check in upper scope in while block.
                            Debug.Log($"Expected a rect cutout's left edge before brick, starting at pos x: {curSegBrickStartX}," +
                                      $" ending whole at: {curSegBrickIdealEndX}, but no nearest rect cutout found! Skipping this brick's positions!");
                            continue;
                        }
                        
                        // Debug.Log($"Found rect cutout left edge at x: {nearestRectCutoutLeftEdge.LeftEdgeXMm}, for brick index: {curSegBrickIndex} on row index: {r}");
                        
                        // Use this cutout left edge to determine left compensation.
                        CheckAddInterruptionLeftCutBricks(wallLengthMm, wallHeightMm, whlBkLen, halfBkLen, thrQrtBkLen, minBrickLengthMm, mortarThicknessMm, rowIndex,
                            rowBrickStartAfterMortarLineYPosMm, rowBrickEndYPosMm, ref leftPitchCutoutData, ref rightPitchCutoutData,
                            segment.Index, curSegBrickIndex, curSegBrickStartX, nearestRectCutoutLeftEdge.LeftEdgeXMm, ref _reusableSegmentBricks, ref prevRowBricks);
                        
                        // After above compensation, move to the next brick in the same segment's row.
                        curSegBrickStartX += whlBkWithMortarLen;
                        curSegBrickIndex++;
                    }
                    
                    // If we've reached here, we've reached a brick which is fully inside a rect cutout,
                    // we ignore it and move onto the next brick in this segment row.
                    if (isBrickFullyInsideAnyRectCutout)
                    {
                        curSegBrickStartX += whlBkWithMortarLen;
                        curSegBrickIndex++;
                    }
                    
                    // If we've reached here, we've reached a brick which is cut by the right edge of a cutout,
                    // meaning it's not fully exited the cutout yet, hence we need to adjust its start cut position.
                    // Also keep moving ahead in the same row.
                    if (isBrickCutAtRectCutoutRightEdge)
                    {
                        RectCutout nearestRectCutoutRightEdge = default;
                        for (var i = orderedRectCutouts.Length - 1; i >= 0; i--)
                        {
                            if (orderedRectCutouts[i].finalBottomRightPosMm.x < curSegBrickIdealEndX)
                            {
                                nearestRectCutoutRightEdge = orderedRectCutouts[i];
                                break;
                            }
                        }
                        
                        if (nearestRectCutoutRightEdge.IsValid)        // If thickness is 0, it means the rect cutout is not a valid one.
                        {
                            var brickPositionsXMm = new float2(nearestRectCutoutRightEdge.finalBottomRightPosMm.x, curSegBrickIdealEndX);
                            var brickLengthMm = Mathf.Clamp(curSegBrickIdealEndX - nearestRectCutoutRightEdge.finalBottomRightPosMm.x, 0, Mathf.Infinity);
                            
                            var brickQuarterLen = brickLengthMm * 0.25f;
                            var brickHalfLen = brickLengthMm * 0.5f;
                            var brickThreeQuarterLen = brickLengthMm * 0.75f;
                            
                            AddBrickDataToCollections(wallLengthMm, wallHeightMm, whlBkLen, thrQrtBkLen, minBrickLengthMm, rowIndex, rowBrickStartAfterMortarLineYPosMm, rowBrickEndYPosMm,
                                ref leftPitchCutoutData, ref rightPitchCutoutData, segment.Index, curSegBrickIndex, brickPositionsXMm, brickLengthMm,
                                curSegBrickStartX, brickQuarterLen, brickHalfLen, brickThreeQuarterLen, ref _reusableSegmentBricks);
                        }
                        else
                        {
                            // If we're here it means no nearest rect cutout's right edge was found.
                            // This ideally shouldn't be possible due to the previous check in upper scope in while block.
                            Debug.Log($"Expected a rect cutout's right edge before brick end, ending at pos x: {curSegBrickIdealEndX}," +
                                      $" starting whole at: {curSegBrickStartX}, but no nearest rect cutout found! Skipping this brick's positions!");
                            continue;
                        }
                        
                        curSegBrickStartX += whlBkWithMortarLen;
                        curSegBrickIndex++;
                    }
                }
                
                // Special handling for ending bricks in the last segment.
                // Record wall ending brick positions for this row.
                if (segment.IsLastSegment && _reusableSegmentBricks.Count > 0)
                {
                    var isLastSegmentRowEndingHalf = rowIndex % 2 == (segment.IsLastSegmentRow0HalfBrickEnding ? 0 : 1);
                    var rowWallEndingBrickStartX = wallLengthMm - (isLastSegmentRowEndingHalf ? halfBkLen : whlBkLen);
                    var rowWallEndingBrickLength = wallLengthMm - rowWallEndingBrickStartX;
                    
                    var precedingBrick = _reusableSegmentBricks[^1];

                    var precedingBrickStartXMm = precedingBrick.PositionsXMm[0];
                    var precedingBrickOriginalEndXMm = precedingBrick.PositionsXMm[1];
                    
                    // Check and readjust this segment's last brick ending if it would protrude into the wall ending brick, on this row.
                    if (precedingBrickOriginalEndXMm > rowWallEndingBrickStartX)
                    {
                        var precedingBrickEndXMm = rowWallEndingBrickStartX - mortarThicknessMm;
                        var precedingBrickLengthMm = precedingBrickEndXMm - precedingBrickStartXMm;

                        // If this preceding brick is a valid length, modify it.
                        if (precedingBrickLengthMm > 0)
                        {
                            precedingBrick.PositionsXMm[1] = precedingBrickEndXMm;
                            precedingBrick.LengthMm = precedingBrickLengthMm;
                            precedingBrick.SnapQuarterPosXMm = precedingBrickStartXMm * 0.25f;
                            precedingBrick.SnapHalfPosXMm = precedingBrickStartXMm * 0.5f;
                            precedingBrick.SnapThreeFourthPosXMm = precedingBrickStartXMm * 0.75f;
                            precedingBrick.IsWholeLength = (int)precedingBrickLengthMm == (int)whlBkLen;
                            precedingBrick.IsThreeQuarterLength = (int)precedingBrickLengthMm == (int)thrQrtBkLen;

                            if (!precedingBrick.IsFaulty)
                            {
                                var (isFaultyLength, faultyBrickReason) = IsBrickFaultyLength(precedingBrickLengthMm, whlBkLen, minBrickLengthMm);
                        
                                precedingBrick.IsFaulty = isFaultyLength;
                                precedingBrick.FaultReason = faultyBrickReason;
                            }
                            
                            _reusableSegmentBricks[^1] = precedingBrick;
                        }
                        // Else, if the length of this preceding brick will be invalid, remove it.
                        else
                            _reusableSegmentBricks.RemoveAt(_reusableSegmentBricks.Count - 1);
                    }
                    
                    // If the wall ending brick and last brick in this row have a gap larger than 2 x mortar thickness,
                    // it means we need to add a small cut brick in between.
                    if (rowWallEndingBrickStartX - precedingBrickOriginalEndXMm > mortarThicknessMm * 2)
                    {
                        var newCutBrickPositionsXMm = new float2(precedingBrickOriginalEndXMm + mortarThicknessMm,
                            rowWallEndingBrickStartX - mortarThicknessMm);

                        var newCutBrickLen = rowWallEndingBrickStartX - mortarThicknessMm -
                            (precedingBrickOriginalEndXMm + mortarThicknessMm);
                        
                        AddBrickDataToCollections(wallLengthMm, wallHeightMm, whlBkLen, thrQrtBkLen, minBrickLengthMm, rowIndex, rowBrickStartAfterMortarLineYPosMm, rowBrickEndYPosMm,
                            ref leftPitchCutoutData, ref rightPitchCutoutData, segment.Index, _reusableSegmentBricks.Count, newCutBrickPositionsXMm, newCutBrickLen,
                            precedingBrickOriginalEndXMm + mortarThicknessMm, newCutBrickLen * 0.25f, newCutBrickLen * 0.5f, 
                            newCutBrickLen * 0.75f, ref _reusableSegmentBricks);
                    }
                    
                    // Do a check between second last brick on this row at wall end, as well as the second last brick on preceding row at wall end,
                    // to check whether they line up closer than 45mm.
                    if (rowIndex > 0)
                    {
                        CheckSegmentEndBricksVerticallyLiningUp(ref _reusableSegmentBricks, ref prevRowBricks, whlBkLen, thrQrtBkLen, halfBkLen, minBrickLengthMm,
                            mortarThicknessMm, _reusableSegmentBricks.Count - 1, prevRowBricks.Count - 2, true);
                    }
                    
                    // Finally add the wall ending brick on this row.
                    var brickPositionsXMm = new float2(rowWallEndingBrickStartX, wallLengthMm);
                    
                    AddBrickDataToCollections(wallLengthMm, wallHeightMm, whlBkLen, thrQrtBkLen, minBrickLengthMm, rowIndex, rowBrickStartAfterMortarLineYPosMm, rowBrickEndYPosMm,
                        ref leftPitchCutoutData, ref rightPitchCutoutData, segment.Index, _reusableSegmentBricks.Count, brickPositionsXMm, rowWallEndingBrickLength, rowWallEndingBrickStartX,
                        rowWallEndingBrickLength * 0.25f, rowWallEndingBrickLength * 0.5f, rowWallEndingBrickLength * 0.75f, ref _reusableSegmentBricks);
                    
                    // Finally, If wall is interlocked with another on the right, remove wall's previous row's alternating end bricks to account for empty spaces due to interlocking pattern.
                    if (!isRightOpen)
                    {
                        // If we are at an ending empty space and on a row which is not top-most, remove last brick from previous row.
                        if (rowIndex > 0 && prevRowBricks is { Count: > 0 } && (rowIndex - 1) % 2 == (segment.IsLastSegmentRow0HalfBrickEnding ? 0 : 1))
                            prevRowBricks.RemoveAt(prevRowBricks.Count - 1);
                        
                        // If at empty space of top most row of last segment, remove the last brick of current row as well.
                        if (rowIndex == topMostRowIndex && _reusableSegmentBricks is { Count: > 0 } && rowIndex % 2 == (segment.IsLastSegmentRow0HalfBrickEnding ? 0 : 1))
                            _reusableSegmentBricks.RemoveAt(_reusableSegmentBricks.Count - 1);
                    }
                }
                
                ReusableRowBricks.AddRange(_reusableSegmentBricks);
            }
            
            // Finally, If wall is interlocked with another on the left, remove wall's alternating row's start brick if it's an empty brick space due to wall interlocking pattern.
            if (!isLeftOpen)
            {
                // If we are at a starting empty space on previous row on a non-top most row, remove previous row's first brick.
                if (ReusableRowBricks is { Count: > 0 } && rowIndex % 2 == (partSegments[0].IsStartBrickRow0HalfOffset ? 0 : 1))
                    ReusableRowBricks.RemoveAt(0);
            }

            return new RowBricksData
            {
                RowIndex = rowIndex,
                RowBricks = new List<BrickData>(ReusableRowBricks)
            };
        }
        
        private static void CheckAddInterruptionLeftCutBricks(float wallLengthMm, float wallHeightMm, float whlBkLen, float halfBkLen, float thrQrtBkLen, float minBrickLengthMm, float mortarThicknessMm,
            int rowIndex, float rowBrickStartAfterMortarLineYPosMm, float rowBrickEndYPosMm, ref PitchCutout leftPitchCutoutData, ref PitchCutout rightPitchCutoutData,
            int segmentIndex, int brickIndex, float brickStartX, float interruptionEdgePosXMm, ref List<BrickData> curSegmentRowBricks, ref List<BrickData> prevRowBricks)
        {
            // Else, use this rect cutout/motion joint's (Interruption) left edge to determine left compensation.
            // First check the left side compensation due to rect cutout/motion joint's left edge cut.
            // Get the length of cut piece left of interruption.
            var origCutBrickLen = interruptionEdgePosXMm - brickStartX;

            // If our brick for rect cutout left edge position is cut less than 45mm, compensate.
            if (origCutBrickLen < minBrickLengthMm)
            {
                AddLeftInterruptionCompensatingHalfBrick(wallLengthMm, wallHeightMm, whlBkLen, halfBkLen, thrQrtBkLen, minBrickLengthMm, mortarThicknessMm, rowIndex,
                    rowBrickStartAfterMortarLineYPosMm, rowBrickEndYPosMm, ref leftPitchCutoutData, ref rightPitchCutoutData, segmentIndex, brickIndex,
                    interruptionEdgePosXMm, ref curSegmentRowBricks, ref prevRowBricks);
            }
            
            // Otherwise, if cut brick is equal to or greater than 45mm, just add the cut brick positions and move to the next brick in the same segment.
            else
            {
                // Add start and end positions of the cut brick right before the rect cutout's left edge.
                var brickPositionsXMm = new float2(brickStartX, interruptionEdgePosXMm);
                
                AddBrickDataToCollections(wallLengthMm, wallHeightMm, whlBkLen, thrQrtBkLen, minBrickLengthMm, rowIndex, rowBrickStartAfterMortarLineYPosMm, rowBrickEndYPosMm,
                    ref leftPitchCutoutData, ref rightPitchCutoutData, segmentIndex, brickIndex, brickPositionsXMm, origCutBrickLen, brickStartX,
                    origCutBrickLen * 0.25f, origCutBrickLen * 0.5f, origCutBrickLen * 0.75f, ref curSegmentRowBricks);
            }
        }
        
        private static void AddLeftInterruptionCompensatingHalfBrick(float wallLengthMm, float wallHeightMm, float whlBkLen, float halfBkLen, float thrQrtBkLen, float minBrickLengthMm, float mortarThicknessMm,
            int rowIndex, float rowBrickStartAfterMortarLineYPosMm, float rowBrickEndYPosMm, ref PitchCutout leftPitchCutoutData, ref PitchCutout rightPitchCutoutData,
            int segmentIndex, int brickIndex, float interruptionEdgePosXMm, ref List<BrickData> curSegmentRowBricks, ref List<BrickData> prevRowBricks)
        {
            // Get start position of new compensating half brick.
            var newCompensatingHalfBrickStartXMm = interruptionEdgePosXMm - halfBkLen;
                        
            // Modify end position of previous brick, which is now cut to accomodate the new half brick.
            var precedingBrick = curSegmentRowBricks[^1];
                        
            // Preserve the start position but remove the whole-length ending position of preceding brick from positions list and the brick data,
            // as that's no longer valid, due to the preceding brick getting cut by new half brick.
            var modifiedPrecedingBrickData = precedingBrick;
            
            var modifiedPrecedingBrickStartXMm = precedingBrick.PositionsXMm.x;
            var modifiedPrecedingBrickEndXMm = newCompensatingHalfBrickStartXMm - mortarThicknessMm;
            var modifiedPrecedingBrickPositionsXMm = new float2(modifiedPrecedingBrickStartXMm, modifiedPrecedingBrickEndXMm);
            
            var modifiedPrecedingBrickLengthMm = modifiedPrecedingBrickEndXMm - modifiedPrecedingBrickStartXMm;

            modifiedPrecedingBrickData.PositionsXMm = modifiedPrecedingBrickPositionsXMm;
            modifiedPrecedingBrickData.LengthMm = modifiedPrecedingBrickLengthMm;
            
            if (!modifiedPrecedingBrickData.IsFaulty)
            {
                var (isFaultyLength, faultyBrickReason) = IsBrickFaultyLength(modifiedPrecedingBrickLengthMm, whlBkLen, minBrickLengthMm);
                    
                modifiedPrecedingBrickData.IsFaulty = isFaultyLength;
                modifiedPrecedingBrickData.FaultReason = faultyBrickReason;
                
                modifiedPrecedingBrickData.IsWholeLength = (int)modifiedPrecedingBrickLengthMm == (int)whlBkLen;
                modifiedPrecedingBrickData.IsThreeQuarterLength = (int)modifiedPrecedingBrickLengthMm == (int)thrQrtBkLen;
            }
            
            // Flag bricks which are fully enclosed by any pitch cutouts (if available).
            var isInPitchCutout = IsBrickFullyInsidePitchCutout(wallLengthMm, wallHeightMm, modifiedPrecedingBrickPositionsXMm,
                rowBrickStartAfterMortarLineYPosMm, rowBrickEndYPosMm, leftPitchCutoutData, rightPitchCutoutData);
            
            modifiedPrecedingBrickData.IsInsidePitchCutout = isInPitchCutout;
            
            // Assign all updated data back to the original cut brick reference.
            curSegmentRowBricks[^1] = modifiedPrecedingBrickData;
            
            // Do a check between second last brick on this row at wall end, as well as the second last brick on preceding row at wall end,
            // to check whether they line up closer than 45mm.
            if (prevRowBricks is {Count: > 0})
            {
                BrickData prevRowClosestInterruptionCutBrick = default;
                for (var i = prevRowBricks.Count - 1; i >= 0; i--)
                {
                    if (prevRowBricks[i].PositionsXMm.x < interruptionEdgePosXMm && !prevRowBricks[i].IsWholeLength &&
                        (int)prevRowBricks[i].LengthMm != (int)halfBkLen)
                    {
                        prevRowClosestInterruptionCutBrick = prevRowBricks[i];
                        break;
                    }
                }
                
                if (prevRowClosestInterruptionCutBrick.IsValid)
                {
                    var prevRowClosestInterruptionCutBrickIndex = prevRowBricks.IndexOf(prevRowClosestInterruptionCutBrick);
            
                    CheckSegmentEndBricksVerticallyLiningUp(ref curSegmentRowBricks, ref prevRowBricks, whlBkLen, thrQrtBkLen, halfBkLen, minBrickLengthMm,
                        mortarThicknessMm, curSegmentRowBricks.Count - 1, prevRowClosestInterruptionCutBrickIndex);
                
                    // Debug.Log($"segmentRowBricks[^1].IsFaulty: {segmentRowBricks[^1].IsFaulty}," +
                    //           $" segmentRowBricks[^1] length: {segmentRowBricks[^1].LengthMm}," +
                    //           $" segmentRowBricks[^1] FaultReason: {segmentRowBricks[^1].FaultReason}," +
                    //           $" prev row brick IsFaulty: {prevRowBricks[prevRowClosestInterruptionCutBrickIndex].IsFaulty}," +
                    //           $" prev row brick length: {prevRowBricks[prevRowClosestInterruptionCutBrickIndex].LengthMm}," +
                    //           $" prev row brick FaultReason: {prevRowBricks[prevRowClosestInterruptionCutBrickIndex].FaultReason}");
                }
            }
                        
            // Finally, Add start and end positions of the new left compensating half brick's positions.
            var brickPositionsXMm = new float2(newCompensatingHalfBrickStartXMm, interruptionEdgePosXMm);
            
            AddBrickDataToCollections(wallLengthMm, wallHeightMm, whlBkLen, thrQrtBkLen, minBrickLengthMm, rowIndex, rowBrickStartAfterMortarLineYPosMm, rowBrickEndYPosMm,
                ref leftPitchCutoutData, ref rightPitchCutoutData, segmentIndex, brickIndex, brickPositionsXMm, halfBkLen, newCompensatingHalfBrickStartXMm,
                halfBkLen * 0.25f, halfBkLen * 0.5f, halfBkLen * 0.75f, ref curSegmentRowBricks);
        }
        
        private static void AddBrickDataToCollections(float wallLengthMm, float wallHeightMm, float whlBkLen, float thrQrtBkLen, float minBrickLengthMm, int rowIndex,
            float rowBrickStartAfterMortarLineYPosMm, float rowBrickEndYPosMm, ref PitchCutout leftPitchCutoutData, ref PitchCutout rightPitchCutoutData,
            int segmentIndex, int brickIndex, float2 brickPositionsXMm, float brickLengthMm, float brickStartXMm,
            float quarterLen, float halfLen, float threeQuarterLen, ref List<BrickData> segmentRowBricks)
        {
            var (isFaultyLength, faultyBrickReason) = IsBrickFaultyLength(brickLengthMm, whlBkLen, minBrickLengthMm);
                
            // Flag bricks which are fully enclosed by any pitch cutouts (if available).
            var isInPitchCutout = IsBrickFullyInsidePitchCutout(wallLengthMm, wallHeightMm, brickPositionsXMm,
                rowBrickStartAfterMortarLineYPosMm, rowBrickEndYPosMm, leftPitchCutoutData, rightPitchCutoutData);
                            
            // Create new brick data and pass in parameters.
            var newBrickData = new BrickData
            {
                RowIndex = rowIndex,
                SegmentIndex = segmentIndex,
                BrickIndex = brickIndex,
                PositionsXMm = brickPositionsXMm,
                LengthMm = brickLengthMm,
                SnapQuarterPosXMm = brickStartXMm + quarterLen,
                SnapHalfPosXMm = brickStartXMm + halfLen,
                SnapThreeFourthPosXMm = brickStartXMm + threeQuarterLen,
                IsInsidePitchCutout = isInPitchCutout,
                IsFaulty = isFaultyLength,
                FaultReason = faultyBrickReason
            };
                
            if ((int)brickLengthMm == (int)whlBkLen) newBrickData.IsWholeLength = true;
            if ((int)brickLengthMm == (int)thrQrtBkLen) newBrickData.IsThreeQuarterLength = true;
                
            // Add to global collection.
            segmentRowBricks.Add(newBrickData);
        }
        
        private static void CheckSegmentEndBricksVerticallyLiningUp(ref List<BrickData> curSegmentRowBricks, ref List<BrickData> prevSegmentRowBricks,
            float whlBkLen, float thrQrtBkLen, float halfBkLen, float minBrickLengthMm, float mortarThicknessMm,
            int thisRowBrickIndex, int prevRowBrickIndex, bool ignoreHalfLengthCheck = false)
        {
            if (prevSegmentRowBricks == null || prevSegmentRowBricks.Count == 0 || prevRowBrickIndex >= prevSegmentRowBricks.Count)
                return;
            
            var curRowLastBrick = curSegmentRowBricks[thisRowBrickIndex];
            var prevRowSecondLastBrick = prevSegmentRowBricks[prevRowBrickIndex];
                
            var isFaultySecondLastBrickLiningUp = IsRowEndCutBricksFaultyLiningUp(curRowLastBrick.PositionsXMm, curRowLastBrick.LengthMm,
                whlBkLen, halfBkLen, minBrickLengthMm, mortarThicknessMm, prevRowSecondLastBrick, ignoreHalfLengthCheck);
            if (isFaultySecondLastBrickLiningUp)
            {
                // If end bricks are indeed lining up, mark them faulty.
                curRowLastBrick.IsFaulty = true;
                curRowLastBrick.FaultReason = FaultyBrickReason.LinedUpTooCloseToAnotherRowBrickMortar;
                curRowLastBrick.IsWholeLength = (int)curRowLastBrick.LengthMm == (int)whlBkLen;
                curRowLastBrick.IsThreeQuarterLength = (int)curRowLastBrick.LengthMm == (int)thrQrtBkLen;
                
                curSegmentRowBricks[thisRowBrickIndex] = curRowLastBrick;
                    
                prevRowSecondLastBrick.IsFaulty = true;
                prevRowSecondLastBrick.FaultReason = FaultyBrickReason.LinedUpTooCloseToAnotherRowBrickMortar;
                prevRowSecondLastBrick.IsWholeLength = (int)prevRowSecondLastBrick.LengthMm == (int)whlBkLen;
                prevRowSecondLastBrick.IsThreeQuarterLength = (int)prevRowSecondLastBrick.LengthMm == (int)thrQrtBkLen;
                
                prevSegmentRowBricks[prevRowBrickIndex] = prevRowSecondLastBrick;
            }
        }
        
        internal static bool ShouldWallRow0EndWithHalfBrick(bool isDesignClosingWall, bool startRow0HalfBrick, float wholeLengthBrickMm, float mortarThicknessMm, float wallLengthMm)
        {
            // Same logic as shader
            if (isDesignClosingWall)
                return true;
            
            var totalBrickWidthMm = wholeLengthBrickMm + mortarThicknessMm;
            var n = (wallLengthMm - wholeLengthBrickMm) / totalBrickWidthMm;
            var nFrac = n - Mathf.Floor(n);
            var result = nFrac is >= 0.25f and <= 0.75f;
            if (startRow0HalfBrick) result = !result;
            return result;
        }
        
        #region Faulty Brick Checks

        private static (bool, FaultyBrickReason) IsBrickFaultyLength(float inputLengthMm, float wholeLengthMm, float minBrickLengthMm)
        {
            // 139 < L > 105 -> Faulty
            // 45 > L -> Faulty
            var faultyRange = GetFaultyBrickRangesMm(wholeLengthMm);

            FaultyBrickReason faultReason = default;

            var isWithinFaultyRange = inputLengthMm > faultyRange[0] && inputLengthMm < faultyRange[1];
            var isShorterThanMinLength = inputLengthMm < minBrickLengthMm;

            if (isWithinFaultyRange) faultReason = FaultyBrickReason.LengthWithinFaultRange;
            if (isShorterThanMinLength) faultReason = FaultyBrickReason.ShorterThanMinLength;

            return (isWithinFaultyRange || isShorterThanMinLength, faultReason);
        }
        
        private static bool IsRowEndCutBricksFaultyLiningUp(float2 xPositionsMm, float inputLengthMm, float wholeLengthMm,
            float halfLenMm, float minBrickLengthMm, float mortarThicknessMm, BrickData secondLastBrickPrevRow, bool ignoreHalfLengthCheck = false)
        {
            var areWallSecondLastBricksLiningUpVertically = IsBricksFaultyLiningUpVertically(xPositionsMm,
                secondLastBrickPrevRow, minBrickLengthMm, mortarThicknessMm);
            
            var isLiningUpTooCloseToAnotherBrick = secondLastBrickPrevRow.IsValid
                                                   && (int)inputLengthMm != (int)wholeLengthMm
                                                   && (int)inputLengthMm != (ignoreHalfLengthCheck ? -1000 : (int)halfLenMm)
                                                   && areWallSecondLastBricksLiningUpVertically;

            return isLiningUpTooCloseToAnotherBrick;
        }
        
        /// <summary>
        /// Get lower and upper ranges of faulty bricks based on whole length.
        /// Units in mm.
        /// </summary>
        /// <param name="wholeLengthMm">The whole brick length.</param>
        /// <returns>Faulty length range.</returns>
        private static float2 GetFaultyBrickRangesMm(float wholeLengthMm)
        {
            // For a 210mm whole length, this range comes out to be (105, 139)mm.
            var rangeBottom = wholeLengthMm * 0.5f;
            return new float2(rangeBottom, rangeBottom + 34);
        }
        
        private static bool IsBricksFaultyLiningUpVertically(float2 inputPositionsMm, BrickData prevRowBrick,
            float minBrickLenMm, float mortarThicknessMm)
        {
            var inputStartX = inputPositionsMm[0];
            var inputEndX = inputPositionsMm[1];

            var compareBStartX = prevRowBrick.PositionsXMm[0];
            var compareBEndX = prevRowBrick.PositionsXMm[1];

            if (Mathf.Abs(inputStartX - mortarThicknessMm - (compareBEndX + mortarThicknessMm)) <= minBrickLenMm
                || Mathf.Abs(inputEndX + mortarThicknessMm - (compareBStartX - mortarThicknessMm)) <= minBrickLenMm)
            {
                prevRowBrick.IsFaulty = true;
                prevRowBrick.FaultReason = FaultyBrickReason.LinedUpTooCloseToAnotherRowBrickMortar;

                // Our currently processed brick will be marked faulty too.
                // Stop the loop here, as logically only one brick is to be matched for the fault.
                return true;
            }
            return false;
        }
        
        #endregion Faulty Brick Checks

        #region Pitch Cutouts

        private static bool IsBrickFullyInsidePitchCutout(float wallLengthMm, float wallHeightMm, float2 brickPositionsXMm, float brickStartYMm, float brickEndYMm,
            PitchCutout leftPitchCutout, PitchCutout rightPitchCutout)
        {
            // First check if all four points of a brick are fully inside pitch cutout area.
            var bottomLeft = IsPointInsidePitchCutout(brickPositionsXMm[0], brickStartYMm, wallLengthMm, wallHeightMm, leftPitchCutout, rightPitchCutout);
            var bottomRight = IsPointInsidePitchCutout(brickPositionsXMm[1], brickStartYMm, wallLengthMm, wallHeightMm, leftPitchCutout, rightPitchCutout);
            var topLeft = IsPointInsidePitchCutout(brickPositionsXMm[0], brickEndYMm, wallLengthMm, wallHeightMm, leftPitchCutout, rightPitchCutout);
            var topRight = IsPointInsidePitchCutout(brickPositionsXMm[1], brickEndYMm, wallLengthMm, wallHeightMm, leftPitchCutout, rightPitchCutout);

            var isAllFourCornersIn = bottomLeft && bottomRight && topLeft && topRight;
            
            if (isAllFourCornersIn)
            {
                // If yes, then also check whether all four brick points reside within the same pitch cutout or not, in the case of both side pitch cutouts being present.
                // (If not, then this brick is overlapped by two adjacent pitch cutouts, which means it needs to be excluded from pitch cutout area).
                // This situation is Conceptually ONLY possible when the center offsets for both side pitch cutouts are zero,
                // and the center topmost brick is being overlapped by both of them, in which case, the center brick is to be excluded.
                if (leftPitchCutout.isPlaced && rightPitchCutout.isPlaced)
                {
                    if ((brickPositionsXMm[0] < leftPitchCutout.wallLocalCenterOffsetMm.x &&
                         brickPositionsXMm[1] < leftPitchCutout.wallLocalCenterOffsetMm.x)
                        || (brickPositionsXMm[0] > rightPitchCutout.wallLocalCenterOffsetMm.x &&
                            brickPositionsXMm[1] > rightPitchCutout.wallLocalCenterOffsetMm.x))
                        return true;
                
                    // Else, this brick is overlapped by both pitch cutouts, so exclude it while falling to outer scope.
                }
                // Otherwise normally if only one pitch cutout is present, include brick inside whatever pitch cutout it is fully enclosed in.
                else
                    return true;
            }
            
            // Debug.Log($"isAllFourCornersIn: {bottomLeft && bottomRight && topLeft && topRight}, bottomLeft:{bottomLeft}, bottomRight:{bottomRight}, topLeft:{topLeft}, topRight:{topRight}," +
            //           $" for brick at x start :{brickPositionsXMm[0]}, x end :{brickPositionsXMm[1]} y start :{brickStartYMm}, y end: {brickEndYMm}");
            
            return false;
        }
        
        private static bool IsPointInsidePitchCutout(float xPosMm, float yPosMm, float wallLengthMm, float wallHeightMm,
            PitchCutout leftPitchCutout, PitchCutout rightPitchCutout)
        {
            var isInsideLeft = false;
            var isInsideRight = false;
            
            if (leftPitchCutout.isPlaced)
            {
                var slopeYPosMeters = leftPitchCutout.pitchTanValue * (xPosMm / 1000f) + leftPitchCutout.wallLocalLevelHeightMeters;
                isInsideLeft = xPosMm >= 0 && xPosMm < leftPitchCutout.wallLocalCenterOffsetMm.x
                                          && yPosMm > slopeYPosMeters * 1000 && yPosMm <= wallHeightMm;
                // Debug.Log($"Inner brick check x :{xPosMm}, y :{yPosMm}, slopeYPosMm: {slopeYPosMeters * 1000}, leftPitchCutout.wallLocalCenterOffsetMm.x: {leftPitchCutout.wallLocalCenterOffsetMm.x}");
            }
            
            if (rightPitchCutout.isPlaced)
            {
                // Right pitch: slopes UP from right to left (negative slope from left origin)
                // Calculate from wall's right edge
                var distanceFromRightEdgeMm = wallLengthMm - xPosMm;
                var slopeYPosMeters = rightPitchCutout.pitchTanValue * (distanceFromRightEdgeMm / 1000f) + rightPitchCutout.wallLocalLevelHeightMeters;
        
                // Point must be to the right of center offset and above the slope line
                isInsideRight = xPosMm > rightPitchCutout.wallLocalCenterOffsetMm.x && xPosMm <= wallLengthMm
                    && yPosMm > slopeYPosMeters * 1000 && yPosMm <= wallHeightMm;
            }

            return isInsideLeft || isInsideRight;
        }

        #endregion Pitch Cutouts

        #region Rect Cutouts

        internal static float2? GetRectCutoutNearestStartOrHalfBrickPosition(float2 bottomRightPosMm, RowBricksData[] allRowBrickDataSets)
        {
            var mortarThicknessMm = MainProgram.MainParameters.mortarThicknessMm;
            var row = Mathf.FloorToInt(bottomRightPosMm.y / (MainProgram.MainParameters.brickHeightMm + MainProgram.MainParameters.mortarThicknessMm));

            // If our entire data set does not contain any row by this index, abort further checks.
            RowBricksData targetRow = default;
            var foundRow = false;
            for (var i = 0; i < allRowBrickDataSets.Length; i++)
            {
                if (allRowBrickDataSets[i].RowIndex == row)
                {
                    targetRow = allRowBrickDataSets[i];
                    foundRow = true;
                    break;
                }
            }
    
            if (!foundRow || targetRow.RowBricks.Count < 1)
                return null;
    
            // Find nearest snap position.
            var nearestPos = float.MaxValue;
            var minDistance = float.MaxValue;
    
            foreach (var brick in targetRow.RowBricks)
            {
                if (brick.RowIndex != row) continue;
        
                // Check brick start position.
                var startDist = Mathf.Abs(brick.PositionsXMm.x - bottomRightPosMm.x);
                if (startDist < minDistance)
                {
                    minDistance = startDist;
                    nearestPos = brick.PositionsXMm.x;
                }
        
                // Check brick half position.
                var halfPos = brick.SnapHalfPosXMm + mortarThicknessMm;
                var halfDist = Mathf.Abs(halfPos - bottomRightPosMm.x);
                if (halfDist < minDistance)
                {
                    minDistance = halfDist;
                    nearestPos = halfPos;
                }
            }
                
            var rowYMm = row * (MainProgram.MainParameters.brickHeightMm + MainProgram.MainParameters.mortarThicknessMm);
            return new float2(nearestPos, rowYMm);
        }

        private static void ResnapCutoutsToSegmentPatterns(ref List<RectCutout> origRectCutoutsList, WallPartSegment[] segments,
            float halfBrickMm, float mortarThicknessMm, float brickHeightMm)
        {
            for (var i = 0; i < origRectCutoutsList.Count; i++)
            {
                var cutout = origRectCutoutsList[i];
        
                // Find which segment this cutout belongs to.
                WallPartSegment segment = default;
                var foundSegment = false;
                for (var j = 0; j < segments.Length; j++)
                {
                    if (cutout.finalBottomRightPosMm.x >= segments[j].BoundsXMm.x && 
                        cutout.LeftEdgeXMm < segments[j].BoundsXMm.y)
                    {
                        segment = segments[j];
                        foundSegment = true;
                        break;
                    }
                }

                if (!foundSegment) continue;
        
                var curX = segment.BoundsXMm.x;
        
                // Find nearest brick start/half position to cutout's desired X.
                var nearestSnapX = curX; // Start position candidate.

                while (curX < cutout.userReqBottomRightPosMm.x + halfBrickMm + mortarThicknessMm && curX < segment.BoundsXMm.y)
                {
                    nearestSnapX = curX;
                    curX += halfBrickMm + mortarThicknessMm;
                }
                
                var row = Mathf.FloorToInt(cutout.userReqBottomRightPosMm.y / (brickHeightMm + mortarThicknessMm));
                var rowYMm = row * (brickHeightMm + mortarThicknessMm);
                
                var newClampedHeight = InterfaceManager.ClampRectCutoutHeightToBrickRows(cutout.userReqSizeMm.y);
                
                cutout.finalBottomRightPosMm = new float2(nearestSnapX, rowYMm - mortarThicknessMm);
                cutout.finalClampedSizeMm = new float2(cutout.userReqSizeMm.x, newClampedHeight);
                
                origRectCutoutsList[i] = cutout;
            }
        }

        #endregion Rect Cutouts
    }
}