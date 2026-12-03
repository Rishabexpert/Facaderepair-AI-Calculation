Shader "Custom/BrickWallFacade_URP"
{
    Properties
    {
        _ShowDebugLengthColors ("Show Debug Length Colors", Int) = 0
        
        _BrickColor ("Brick Color", Color) = (0.8, 0.3, 0.3, 1.0)
        _MortarColor ("Mortar Color", Color) = (0.7, 0.7, 0.7, 1.0)
        _BrickHighlightColor ("Brick Highlight Color", Color) = (1.0, 1.0, 0.0, 0.2)        
        _MotionJointBorderLineColor ("Motion Joint Border Line Color", Color) = (0.14, 1, 0, 1)
        _HoverHighlightOverlayColor ("Hover Highlight Overlay Color", Color) = (1, 1, 1, 0.2)
        _PitchCutoutLineColor ("Pitch Cutout Line Color", Color) = (1, 1, 1, 1)
        
        _RectCutoutLLintelColor ("Rect Cutout L-Type Lintel Color", Color) = (1, 0.95, 0, 1)
        _RectCutoutTLintelColor ("Rect Cutout T-Type Lintel Color", Color) = (0, 0.7, 1, 1)
        
        _BrickLength ("Brick Length (mm)", Range(160, 280)) = 230
        _BrickHeight ("Brick Height (mm)", Range(30, 80)) = 76
        _MortarThickness ("Mortar Thickness (mm)", Range(5, 15)) = 10
        _MotionJointThickness ("Motion Joint Thickness (mm)", Range(5, 15)) = 5
        
        _WallLength ("Wall Length (mm)", Float) = 5000
        _WallHeight ("Wall Height (mm)", Float) = 2500
        _MinimumBrickLength ("Minimum Brick Length (45mm)", Range(30, 60)) = 45
        _JointMortarBuffer ("Joint Mortar Buffer (mm)", Range(5, 20)) = 10
        _BrickLengthCheckThreshold ("Brick Length Check Threshold (mm)", Range(0.001, 1)) = 0.01
        _PitchCutoutOpacity ("Pitch Cutout Area Opacity", Range(0, 1)) = 0.35
        
        _EdgeBrickId ("Edge Brick Id", Int) = 131313
        
        _StartWithHalfBrick ("Start With Half Brick", Int) = 0
        _IsLeftInterlocked ("Is Left Side Interlocked", Int) = 0
        _IsRightInterlocked ("Is Right Side Interlocked", Int) = 0
        _IsDesignClosingWall ("Is Design Closing Wall", Int) = 0
        
        _PitchCutoutLineWidth ("Pitch Cutout Line Width", Float) = 0.75
        _PitchCutoutLineAAWidth ("Pitch Cutout Line AA Width", Float) = 0.75
        
        // Pitch cutouts
        _HasLeftPitchCutout ("Has Left Pitch Cutout", Int) = 0
        _LeftPitchCutoutPitchTan ("Left Pitch Cutout Pitch Tan", Float) = 0
        _LeftPitchCutoutWallTopCornerPointMeters ("Left Pitch Cutout Wall Top Corner Point Meters", Vector) = (0 ,0, 0, 0)      // 0 is left half of wall, 1 is right half of wall.
        _LeftPitchCutoutWallCenterOffsetPointMm ("Left Pitch Cutout Wall Center Offset Point Mm", Vector) = (0 ,0, 0, 0)     // Offset distance of pitch cutout's top line point from the center of wall.
        _LeftPitchCutoutWallLevelHeightPointMeters ("Left Pitch Cutout Wall Level Height Point Meters", Float) = 0      // Offset height of starting point of pitch cutout at wall's edge, measured in brick height increments.
        
        _HasRightPitchCutout ("Has Right Pitch Cutout", Int) = 0
        _RightPitchCutoutPitchTan ("Right Pitch Cutout Pitch Tan", Float) = 0
        _RightPitchCutoutWallTopCornerPointMeters ("Right Pitch Cutout Wall Top Corner Point Meters", Vector) = (0 ,0, 0, 0)
        _RightPitchCutoutWallCenterOffsetPointMm ("Right Pitch Cutout Wall Center Offset Point Mm", Vector) = (0 ,0, 0, 0)
        _RightPitchCutoutWallLevelHeightPointMeters ("Right Pitch Cutout Wall Level Height Point Meters", Float) = 0
        
        // Data textures
        _RectCutoutDataTexture ("Rect Cutout Data Texture", 2D) = "black" {}
        _RectCutoutCount ("Number of Rect Cutouts", Int) = 0
        
        _MotionJointDataTexture ("Motion Joint Data Texture", 2D) = "black" {}
        _MotionJointCount ("Number of Motion Joints", Int) = 0

        _DataTextureSizeMotionJoints ("Data Texture Size - Motion Joints", Int) = 16
        _DataTextureSizeRectCutouts ("Data Texture Size - Rect Cutouts", Int) = 16
        
        _HighlightBrickId ("Highlighted Brick ID", Float) = -1
    }
    
    SubShader
    {
        Tags { 
            "RenderType" = "Opaque" 
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }
        LOD 100
        
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back
        
        Pass
        {
            Name "Masonry"
            Tags { "LightMode" = "UniversalForward" }
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            #pragma target 3.5
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS : NORMAL;
            };
            
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };
            
            CBUFFER_START(UnityPerMaterial)
                int _ShowDebugLengthColors;
            
                float4 _BrickColor;
                float4 _MortarColor;
                float4 _BrickHighlightColor;
                float4 _MotionJointBorderLineColor;
                float4 _HoverHighlightOverlayColor;
                float4 _PitchCutoutLineColor;

                float4 _RectCutoutLLintelColor;
                float4 _RectCutoutTLintelColor;
                
                float _BrickLength;
                float _BrickHeight;
                float _MortarThickness;
                float _MotionJointThickness;
                float _WallQuadScaleX;
                float _WallLength;
                float _WallHeight;
                float _MinimumBrickLength;
                float _JointMortarBuffer;
                float _BrickLengthCheckThreshold;
                float _PitchCutoutOpacity;

                int _EdgeBrickId;
                
                int _RectCutoutCount;
                int _MotionJointCount;

                int _DataTextureSizeMotionJoints;
                int _DataTextureSizeRectCutouts;

                int _StartWithHalfBrick;
                int _IsLeftInterlocked;
                int _IsRightInterlocked;
                int _IsDesignClosingWall;

                float _PitchCutoutLineWidth;
                float _PitchCutoutLineAAWidth;
            
                int _HasLeftPitchCutout;
                float _LeftPitchCutoutPitchTan;
                float2 _LeftPitchCutoutWallTopCornerPointMeters;
                float2 _LeftPitchCutoutWallCenterOffsetPointMm;
                float _LeftPitchCutoutWallLevelHeightPointMeters;

                int _HasRightPitchCutout;
                float _RightPitchCutoutPitchTan;
                float2 _RightPitchCutoutWallTopCornerPointMeters;
                float2 _RightPitchCutoutWallCenterOffsetPointMm;
                float _RightPitchCutoutWallLevelHeightPointMeters;
                
                float _HighlightBrickId;
            CBUFFER_END
            
            TEXTURE2D(_RectCutoutDataTexture);
            SAMPLER(sampler_RectCutoutDataTexture);
            TEXTURE2D(_MotionJointDataTexture);
            SAMPLER(sampler_MotionJointDataTexture);
            
            Varyings vert(Attributes input)
            {
                Varyings output;
                
                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS);
                
                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.normalWS = normalInput.normalWS;
                output.uv = input.uv;
                
                return output;
            }

            float getThreeQuarterBrickLength()
            {
                // Resolves to 155mm for a 210mm whole brick.
                // Forumla used -> (210 * 0.75) - (10 * 0.25) = 155
                return _BrickLength * 0.75 - _MortarThickness * 0.25;
            }

            float getHalfBrickLength()
            {
                // Resolves to 100mm for a 210mm whole brick.
                // Forumla used -> (210 - 10) * 0.5 = 100
                return (_BrickLength - _MortarThickness) * 0.5;
            }
            
            float4 getRectCutoutData(uint index) {
                if (index >= _RectCutoutCount) return float4(0, 0, 0, 0);
                
                float u = ((index % _DataTextureSizeRectCutouts) + 0.5) / (float)_DataTextureSizeRectCutouts;
                float v = ((index / _DataTextureSizeRectCutouts) + 0.5) / (float)_DataTextureSizeRectCutouts;
                
                return SAMPLE_TEXTURE2D_LOD(_RectCutoutDataTexture, sampler_RectCutoutDataTexture, float2(u, v), 0);
            }
            
            float4 getMotionJointData(int index) {
                if (index >= _MotionJointCount) return float4(0, 0, 0, 0);
                
                float u = ((index % _DataTextureSizeMotionJoints) + 0.5) / (float)_DataTextureSizeMotionJoints;
                float v = ((index / _DataTextureSizeMotionJoints) + 0.5) / (float)_DataTextureSizeMotionJoints;
                
                return SAMPLE_TEXTURE2D_LOD(_MotionJointDataTexture, sampler_MotionJointDataTexture, float2(u, v), 0);
            }
            
            struct MotionJointInfo
            {
                float xPosition;
                float thickness;
                bool isValid;
            };
            
            MotionJointInfo getMotionJointToLeft(float2 pos) {
                MotionJointInfo jointInfo;
                jointInfo.xPosition = -1.0;
                jointInfo.thickness = 0.0;
                jointInfo.isValid = false;
                
                float nearestJointX = -1.0;
                float nearestJointThickness = 0.0;
                
                [loop]
                for (int i = 0; i < _MotionJointCount; i++) {
                    float4 jointData = getMotionJointData(i);
                    
                    if (jointData.y <= 0) continue;
                    
                    if (jointData.x < pos.x) {
                        if (nearestJointX < 0 || jointData.x > nearestJointX) {
                            nearestJointX = jointData.x;
                            nearestJointThickness = jointData.y;
                        }
                    }
                }
                
                if (nearestJointX >= 0) {
                    jointInfo.xPosition = nearestJointX;
                    jointInfo.thickness = nearestJointThickness;
                    jointInfo.isValid = true;
                }
                
                return jointInfo;
            }

            MotionJointInfo getRightmostJoint() {
                MotionJointInfo jointInfo;
                jointInfo.xPosition = -1.0;
                jointInfo.thickness = 0.0;
                jointInfo.isValid = false;
                
                float rightmostJointX = -1.0;
                float rightmostJointThickness = 0.0;
                
                [loop]
                for (int i = 0; i < _MotionJointCount; i++) {
                    float4 jointData = getMotionJointData(i);
                    
                    if (jointData.y <= 0) continue;
                    
                    if (rightmostJointX < 0 || jointData.x > rightmostJointX) {
                        rightmostJointX = jointData.x;
                        rightmostJointThickness = jointData.y;
                    }
                }
                
                if (rightmostJointX >= 0) {
                    jointInfo.xPosition = rightmostJointX;
                    jointInfo.thickness = rightmostJointThickness;
                    jointInfo.isValid = true;
                }
                
                return jointInfo;
            }

            bool isInRightmostSegment(float2 pos) {
                MotionJointInfo rightmostJoint = getRightmostJoint();
                if (!rightmostJoint.isValid) return true;
                
                return pos.x > rightmostJoint.xPosition + rightmostJoint.thickness * 0.5;
            }
            
            bool isInRectCutout(float2 pos) {
                if (_RectCutoutCount <= 0) return false;
                
                [loop]
                for (int i = 0; i < _RectCutoutCount; i++) {
                    float4 cutoutData = getRectCutoutData(i);
                    
                    if (cutoutData.z <= 0 || cutoutData.w <= 0) continue;
                    
                    float cutoutLeft = cutoutData.x - cutoutData.z;
                    float cutoutRight = cutoutData.x;
                    float cutoutBottom = cutoutData.y;
                    float cutoutTop = cutoutData.y + cutoutData.w;
                    
                    if (pos.x >= cutoutLeft && pos.x <= cutoutRight &&
                        pos.y >= cutoutBottom && pos.y <= cutoutTop) {
                        return true;
                    }
                }
                
                return false;
            }
            
            bool isInMotionJoint(float2 pos) {
                if (_MotionJointCount <= 0) return false;
                
                [loop]
                for (int i = 0; i < _MotionJointCount; i++) {
                    float4 jointData = getMotionJointData(i);
                    
                    if (jointData.y <= 0) continue;
                    
                    float distance = abs(pos.x - jointData.x);
                    if (distance < jointData.y * 0.5) {
                        return true;
                    }
                }
                
                return false;
            }
            
            bool shouldEndWithHalfBrick(float segmentLength) {
                if (_IsDesignClosingWall == 1)
                    return true;
                
                float totalBrickWidth = _BrickLength + _MortarThickness;
                float n = (segmentLength - _BrickLength) / totalBrickWidth;
                float nFrac = frac(n);
                // If decimal between .25 & .75, use HALF brick.
                bool result = nFrac >= 0.25 && nFrac <= 0.75;
                if (_StartWithHalfBrick) result = !result;                
                return result;
            }
            
            bool isCompensationBrickAtWallEnd(float2 pos) {
                float totalBrickWidth = _BrickLength + _MortarThickness;
                float totalBrickHeight = _BrickHeight + _MortarThickness;
                int row = floor(pos.y / totalBrickHeight);
                bool isOffsetRow = (row % 2) == 1;
                
                MotionJointInfo rightmostJoint = getRightmostJoint();
                
                if (rightmostJoint.isValid && isInRightmostSegment(pos)) {
                    float segmentStartX = rightmostJoint.xPosition + rightmostJoint.thickness * 0.5;
                    
                    float offsetX = isOffsetRow ? (_BrickLength * 0.5 + _MortarThickness * 0.5) : 0.0;
                    float patternStartX = segmentStartX + offsetX;
                    float availableLength = _WallLength - patternStartX;
                    
                    int fullBricksBeforeAdjustment = floor(availableLength / totalBrickWidth);
                    float remainingAfterFullBricks = availableLength - (fullBricksBeforeAdjustment * totalBrickWidth);
                    
                    if (remainingAfterFullBricks >= (_BrickLength + _MortarThickness + _MinimumBrickLength)) {
                        float compensationStartX = patternStartX + (fullBricksBeforeAdjustment * totalBrickWidth);
                        float compensationLength = remainingAfterFullBricks - _BrickLength - _MortarThickness;
                        float compensationEndX = compensationStartX + compensationLength;
                        
                        if (pos.x >= compensationStartX && pos.x <= compensationEndX) {
                            return true;
                        }
                    }
                } else if (!rightmostJoint.isValid) {
                    float offsetX = isOffsetRow ? (_BrickLength * 0.5 + _MortarThickness * 0.5) : 0.0;
                    float effectiveWallLength = _WallLength - offsetX;
                    
                    int fullBrickUnits = floor(effectiveWallLength / totalBrickWidth);
                    float remainingSpace = effectiveWallLength - (fullBrickUnits * totalBrickWidth);
                    
                    if (remainingSpace >= (_BrickLength + _MortarThickness + _MinimumBrickLength)) {
                        float compensationStartX = offsetX + (fullBrickUnits * totalBrickWidth);
                        float compensationLength = remainingSpace - _BrickLength - _MortarThickness;
                        float compensationEndX = compensationStartX + compensationLength;
                        
                        if (pos.x >= compensationStartX && pos.x <= compensationEndX) {
                            return true;
                        }
                    }
                }
                
                return false;
            }
            
            int2 getBrickId(float2 pos) {
                float totalBrickWidth = _BrickLength + _MortarThickness;
                float totalBrickHeight = _BrickHeight + _MortarThickness;
                
                int row = floor(pos.y / totalBrickHeight);
                float offsetX = (row % 2) * (_BrickLength * 0.5 + _MortarThickness * 0.5);
                int col = floor((pos.x - offsetX) / totalBrickWidth);
                
                return int2(col, row);
            }
            
            bool shouldRestartWithFullBrick(float jointX) {
                float totalBrickWidth = _BrickLength + _MortarThickness;
                
                // Collect and sort all joints to the left
                float2 leftJoints[64];
                int leftJointCount = 0;

                // Get this joint's thickness
                float targetJointThickness = _MotionJointThickness; // default
                bool isTargetThicknessSetFlag = false;
                
                [loop]
                for (int i = 0; i < _MotionJointCount; i++) {
                    float4 jointData = getMotionJointData(i);
                    
                    if (abs(jointData.x - jointX) < 0.1 && !isTargetThicknessSetFlag) {
                        targetJointThickness = jointData.y;
                        isTargetThicknessSetFlag = true;
                    }
                    
                    if (jointData.y > 0 && jointData.x < jointX) {
                        leftJoints[leftJointCount] = jointData.xy;
                        leftJointCount++;
                    }
                }

                // Calculate LEFT EDGE of the target joint (joint position is center)
                float jointLeftEdge = jointX - targetJointThickness * 0.5;
                
                // Sort joints
                [loop]
                for (int i = 0; i < leftJointCount - 1; i++) {
                    [loop]
                    for (int j = 0; j < leftJointCount - 1 - i; j++) {
                        if (leftJoints[j].x > leftJoints[j + 1].x) {
                            float temp = leftJoints[j].x;
                            leftJoints[j].x = leftJoints[j + 1].x;
                            leftJoints[j + 1].x = temp;
                        }
                    }
                }
                
                // Calculate pattern iteratively from left to right
                bool currentSegmentStartsWithFull = _StartWithHalfBrick <= 0;
                float currentSegmentStart = 0.0;

                const float EPSILON = 0.1; // 0.1mm tolerance
                
                // Process each joint to build up the pattern
                [loop]
                for (int i = 0; i < leftJointCount; i++) {
                    float currentJointCenter = leftJoints[i].x;
                    float currentJointThickness = leftJoints[i].y;
                    float currentJointLeftEdge = currentJointCenter - currentJointThickness * 0.5;
                    float currentJointRightEdge = currentJointCenter + currentJointThickness * 0.5;
                    
                    float segmentLength = currentJointLeftEdge - currentSegmentStart;
                                        
                    // Calculate row 0 pattern for this segment
                    float relativeX = segmentLength;
                    if (!currentSegmentStartsWithFull) {
                        relativeX -= _BrickLength * 0.5 + _MortarThickness * 0.5;
                    }
                    
                    float cellX = fmod(relativeX, totalBrickWidth);
                    if (cellX < 0) cellX += totalBrickWidth;
                    
                    // Determine next segment start pattern based on cut length
                    
                    if (cellX <= _BrickLength) {                        
                        currentSegmentStartsWithFull = cellX >= (getThreeQuarterBrickLength() - EPSILON);    // 154.9 m;
                    } else {
                        currentSegmentStartsWithFull = true;
                    }
                    
                    // Next segment starts at RIGHT EDGE of this joint
                    currentSegmentStart = currentJointRightEdge;
                }
                
                // Now calculate what gets cut at the target jointX
                float finalSegmentLength = jointLeftEdge - currentSegmentStart;

                // Calculate the pattern in current segment with flip consideration
                float relativeX = finalSegmentLength;
                
                if (!currentSegmentStartsWithFull) {
                    relativeX -= (_BrickLength * 0.5 + _MortarThickness * 0.5);
                }
                
                float cellX = fmod(relativeX, totalBrickWidth);
                if (cellX < 0) cellX += totalBrickWidth;
                
                if (cellX <= _BrickLength) {
                    return cellX >= getThreeQuarterBrickLength() - EPSILON;
                } else {
                    return true;
                }
            }

            bool needsLeftSideCompensation(float2 pos, out float jointX, out float compensationCutStartX, out float halfBrickStartX) {                
                compensationCutStartX = -1.0;
                halfBrickStartX = -1.0;

                float jointCenter = -1.0;
                float jointThickness = 0.0;
                
                // Find the nearest motion joint to the right
                [loop]
                for (int i = 0; i < _MotionJointCount; i++) {
                    float4 jointData = getMotionJointData(i);
                    if (jointData.y <= 0) continue;
                    
                    if (jointData.x > pos.x) {
                        if (jointCenter < 0 || jointData.x < jointCenter) {
                            jointCenter = jointData.x;
                            jointThickness = jointData.y;
                        }
                    }
                }
                
                if (jointCenter < 0) return false;

                // Convert to left edge for compensation calculation.
                jointX = jointCenter - jointThickness * 0.5;
                
                float totalBrickWidth = _BrickLength + _MortarThickness;
                float totalBrickHeight = _BrickHeight + _MortarThickness;
                int row = floor(pos.y / totalBrickHeight);
                bool isOffsetRow = (row % 2) == 1;
                
                // Find the immediate left segment's start (considering pattern restarts)
                MotionJointInfo leftJointInfo = getMotionJointToLeft(float2(jointX - 1, 0));
                float segmentStartX = leftJointInfo.isValid ? (leftJointInfo.xPosition + leftJointInfo.thickness * 0.5) : 0.0;
                
                // Determine if the left segment starts with full or half brick pattern
                bool segmentStartsWithFull = true;
                if (leftJointInfo.isValid) {
                    segmentStartsWithFull = shouldRestartWithFullBrick(leftJointInfo.xPosition);
                }

                // Calculate the actual pattern in this segment for this row with flip
                float segmentOffsetX;
                if (segmentStartsWithFull) {
                    // If we are processing first segment, check the wall start half offset.
                    if (segmentStartX == 0.0)
                    {
                        if (_StartWithHalfBrick > 0) {
                            // Flipped pattern
                            segmentOffsetX = isOffsetRow ? 0.0 : (_BrickLength * 0.5 + _MortarThickness * 0.5);
                        } else {
                            segmentOffsetX = isOffsetRow ? (_BrickLength * 0.5 + _MortarThickness * 0.5) : 0.0;
                        }
                        // Else, all other segments use the previous segment's start state.
                    } else {
                        segmentOffsetX = isOffsetRow ? (_BrickLength * 0.5 + _MortarThickness * 0.5) : 0.0;
                    }
                } else {
                    // If we are processing first segment, check the wall start half offset.
                    if (segmentStartX == 0.0)
                    {
                        // Segment starts with half brick - reverse the offset logic
                        if (_StartWithHalfBrick > 0) {
                            segmentOffsetX = isOffsetRow ? (_BrickLength * 0.5 + _MortarThickness * 0.5) : 0.0;
                        } else {
                            segmentOffsetX = isOffsetRow ? 0.0 : (_BrickLength * 0.5 + _MortarThickness * 0.5);
                        }
                        // Else, all other segments use the previous segment's start state.
                    } else {
                        segmentOffsetX = isOffsetRow ? 0.0 : (_BrickLength * 0.5 + _MortarThickness * 0.5);
                    }
                }
                
                // Find which brick the joint cuts into in this actual pattern
                float jointRelativeX = jointX - segmentStartX - segmentOffsetX;
                int jointBrickIndex = floor(jointRelativeX / totalBrickWidth);
                float jointBrickStartX = segmentStartX + segmentOffsetX + (jointBrickIndex * totalBrickWidth);
                
                // Handle half-brick start case for offset rows
                if (!segmentStartsWithFull && isOffsetRow && jointRelativeX < (_BrickLength * 0.5)) {
                    // Cutting into the starting half brick
                    float cutBrickLength = jointX - segmentStartX;
                    if (cutBrickLength > 0 && cutBrickLength < _MinimumBrickLength) {
                        halfBrickStartX = jointX - (_BrickLength * 0.5);
                        compensationCutStartX = segmentStartX;
                        return true;
                    }
                    return false;
                }
                
                // Calculate the cut brick length in the actual pattern
                float cutBrickLength = jointX - jointBrickStartX;
                
                // If cut brick < minimum, we need compensation
                if (cutBrickLength > 0 && cutBrickLength < _MinimumBrickLength) {
                    halfBrickStartX = jointX - (_BrickLength - _MortarThickness) * 0.5;
                    compensationCutStartX = jointBrickStartX;
                    return true;
                }
                
                return false;
            }

            bool needsLeftSideCompensationForCutout(float2 pos, out float cutoutLeftX, out float compensationCutStartX, out float halfBrickStartX) {
                cutoutLeftX = -1.0;
                compensationCutStartX = -1.0;
                halfBrickStartX = -1.0;
                
                if (_RectCutoutCount <= 0) return false;
                
                float totalBrickWidth = _BrickLength + _MortarThickness;
                float totalBrickHeight = _BrickHeight + _MortarThickness;
                int row = floor(pos.y / totalBrickHeight);
                bool isOffsetRow = (row % 2) == 1;
                
                // Check all cutouts for compensation needs
                [loop]
                for (int i = 0; i < _RectCutoutCount; i++) {
                    float4 cutoutData = getRectCutoutData(i);
                    if (cutoutData.z <= 0 || cutoutData.w <= 0) continue;
                    
                    float cutoutLeft = cutoutData.x - cutoutData.z;
                    float cutoutRight = cutoutData.x;
                    float cutoutBottom = cutoutData.y;
                    float cutoutTop = cutoutData.y + cutoutData.w;
                    
                    // Check if current row is within cutout height
                    float rowY = row * totalBrickHeight;
                    if (rowY < cutoutBottom || rowY >= cutoutTop) continue;
                    
                    // Skip if position is not near this cutout's left edge
                    if (pos.x < cutoutLeft - (_BrickLength * 0.5) - _MortarThickness - 200.0 || pos.x > cutoutLeft) continue;
                    
                    // Calculate what pattern exists just to the left of cutout edge
                    float testX = cutoutLeft - 1.0;
                    MotionJointInfo leftJointInfo = getMotionJointToLeft(float2(testX, pos.y));
                    
                    float cellX;
                    float brickStartX;
                    
                    if (leftJointInfo.isValid) {
                        float segmentStartX = leftJointInfo.xPosition + leftJointInfo.thickness * 0.5;
                        float relativeX = testX - segmentStartX;
                        
                        bool restartWithFull = shouldRestartWithFullBrick(leftJointInfo.xPosition);
                        bool isRestartOffsetRow = restartWithFull ? ((row % 2) == 1) : ((row % 2) == 0);
                        
                        if (isRestartOffsetRow) {
                            float adjustedX = relativeX - (_BrickLength * 0.5 + _MortarThickness * 0.5);
                            cellX = fmod(adjustedX, totalBrickWidth);
                            int brickIndex = floor(adjustedX / totalBrickWidth);
                            brickStartX = segmentStartX + (_BrickLength * 0.5 + _MortarThickness * 0.5) + (brickIndex * totalBrickWidth);
                        } else {
                            cellX = fmod(relativeX, totalBrickWidth);
                            int brickIndex = floor(relativeX / totalBrickWidth);
                            brickStartX = segmentStartX + (brickIndex * totalBrickWidth);
                        }
                    } else {
                        float offsetX = isOffsetRow ? (_BrickLength * 0.5 + _MortarThickness * 0.5) : 0.0;
                        cellX = fmod(testX - offsetX, totalBrickWidth);
                        int brickIndex = floor((testX - offsetX) / totalBrickWidth);
                        brickStartX = offsetX + (brickIndex * totalBrickWidth);
                    }
                    
                    if (cellX < 0) cellX += totalBrickWidth;
                    
                    // Check if cutting into brick and if cut is too small
                    if (cellX <= _BrickLength && cellX > 0 && cellX < _MinimumBrickLength) {
                        // This cutout needs compensation for this row
                        cutoutLeftX = cutoutLeft;
                        halfBrickStartX = cutoutLeft - (_BrickLength - _MortarThickness) * 0.5;
                        compensationCutStartX = brickStartX;
                        return true;
                    }
                }
                
                return false;
            }
            
            // The primary method which defines the brick pattern on the wall quad.
            // The pattern of mortar being made here encompasses all conditions from motion joints/cutouts on the wall.
            bool isMortarWithPatternRestart(float2 pos) {
                float totalBrickWidth = _BrickLength + _MortarThickness;
                float totalBrickHeight = _BrickHeight + _MortarThickness;
                
                int row = floor(pos.y / totalBrickHeight);
                bool isOffsetRow = (row % 2) == 1;
                float distanceFromWallEnd = _WallLength - pos.x;

                // SAFETY: No vertical mortar lines within buffer zone of any joint edge
                [loop]
                for (int i = 0; i < _MotionJointCount; i++) {
                    float4 jointData = getMotionJointData(i);
                    if (jointData.y <= 0) continue;
                    
                    float jointLeftEdge = jointData.x - jointData.y * 0.5;
                    float jointRightEdge = jointData.x + jointData.y * 0.5;
                    
                    // Check if we're within buffer zone of either edge
                    if ((abs(pos.x - jointLeftEdge) < _JointMortarBuffer) || 
                        (abs(pos.x - jointRightEdge) < _JointMortarBuffer)) {
                        // Force brick rendering (no mortar) in buffer zone
                        float cellY = fmod(pos.y, totalBrickHeight);
                        return cellY > _BrickHeight; // Only horizontal mortar lines allowed
                    }
                }
                
                // Check for left-side compensation first
                float compensationJointX, compensationCutStartX, halfBrickStartX;
                if (needsLeftSideCompensation(pos, compensationJointX, compensationCutStartX, halfBrickStartX)) {
                    // We're in a row that needs left-side compensation
                    
                    // Check if we're in the compensation cut brick area
                    if (pos.x >= compensationCutStartX && pos.x <= (compensationCutStartX + (compensationJointX - halfBrickStartX - (_BrickLength * 0.5) - _MortarThickness))) {
                        // In compensation cut brick - use standard brick mortar pattern
                        float cellY = fmod(pos.y, totalBrickHeight);
                        return cellY > _BrickHeight;
                    }
                    
                    // Check if we're in the mortar between compensation cut brick and half brick
                    float compensationCutEndX = halfBrickStartX - _MortarThickness;
                    if (pos.x >= compensationCutEndX && pos.x <= halfBrickStartX) {
                        return true; // Mortar line
                    }
                    
                    // Check if we're in the half brick area
                    if (pos.x >= halfBrickStartX && pos.x <= (halfBrickStartX + (_BrickLength * 0.5))) {
                        float cellY = fmod(pos.y, totalBrickHeight);
                        return cellY > _BrickHeight;
                    }
                    
                    // Check if we're in the mortar between half brick and joint
                    if (pos.x >= (halfBrickStartX + (_BrickLength * 0.5)) && pos.x <= compensationJointX) {
                        return true; // Mortar line
                    }
                }

                // Check for cutout left-side compensation
                float cutoutLeftX, cutoutCompensationCutStartX, cutoutHalfBrickStartX;
                if (needsLeftSideCompensationForCutout(pos, cutoutLeftX, cutoutCompensationCutStartX, cutoutHalfBrickStartX)) {
                    // Check if we're in the compensation cut brick area
                    float cutoutCompensationCutEndX = cutoutHalfBrickStartX - _MortarThickness;
                    if (pos.x >= cutoutCompensationCutStartX && pos.x <= cutoutCompensationCutEndX) {
                        float cellY = fmod(pos.y, totalBrickHeight);
                        return cellY > _BrickHeight;
                    }
                    
                    // Check if we're in the mortar between compensation cut brick and half brick
                    if (pos.x >= cutoutCompensationCutEndX && pos.x <= cutoutHalfBrickStartX) {
                        return true; // Mortar line
                    }
                    
                    // Check if we're in the half brick area
                    if (pos.x >= cutoutHalfBrickStartX && pos.x <= (cutoutHalfBrickStartX + (_BrickLength * 0.5))) {
                        float cellY = fmod(pos.y, totalBrickHeight);
                        return cellY > _BrickHeight;
                    }
                    
                    // Check if we're in the mortar between half brick and cutout
                    if (pos.x >= (cutoutHalfBrickStartX + (_BrickLength * 0.5)) && pos.x < (cutoutLeftX + _JointMortarBuffer * 0.5)) {
                        return true; // Mortar line
                    }
                }
                
                // Continue with standard pattern logic
                MotionJointInfo jointInfo = getMotionJointToLeft(pos);
                
                // Calculate wall ending based on ENTIRE wall length (not affected by motion joints)
                bool wallShouldEndWithHalf = shouldEndWithHalfBrick(_WallLength);
                bool thisRowEndsWithHalf = wallShouldEndWithHalf ? !isOffsetRow : isOffsetRow;
                
                // Apply ending mortar lines (same for all cases)
                if (thisRowEndsWithHalf) {
                    if (distanceFromWallEnd <= (_BrickLength * 0.5 + _MortarThickness * 0.5) && 
                        distanceFromWallEnd > (_BrickLength * 0.5 - _MortarThickness * 0.5)) {
                        return true;
                    }
                } else {
                    if (distanceFromWallEnd <= (_BrickLength + _MortarThickness) && 
                        distanceFromWallEnd > _BrickLength) {
                        return true;
                    }
                }
                
                // Calculate pattern mortar lines with flip consideration
                float offsetX;
                if (_StartWithHalfBrick > 0) {
                    // Flip the offset logic - start with half brick pattern
                    offsetX = isOffsetRow ? 0.0 : _BrickLength * 0.5 + _MortarThickness * 0.5;
                } else {
                    // Normal pattern - start with full brick
                    offsetX = isOffsetRow ? _BrickLength * 0.5 + _MortarThickness * 0.5 : 0.0;
                }
                
                float cellX, cellY;
                
                if (jointInfo.isValid) {
                    float segmentStartX = jointInfo.xPosition + jointInfo.thickness * 0.5;
                    float relativeX = pos.x - segmentStartX;
                    
                    // NEW: Determine restart pattern based on left-side brick length
                    bool restartWithFull = shouldRestartWithFullBrick(jointInfo.xPosition);
                    
                    // Calculate alternating pattern for each row based on restart type
                    bool isRestartOffsetRow;
                    if (restartWithFull) {
                        // Restart with full brick: row 0=non-offset, row 1=offset, row 2=non-offset...
                        isRestartOffsetRow = (row % 2) == 1;
                    } else {
                        // Restart with half brick: row 0=offset, row 1=non-offset, row 2=offset...
                        isRestartOffsetRow = (row % 2) == 0;
                    }
                    
                    // Special handling for motion joint restart pattern
                    if (isRestartOffsetRow && relativeX < (_BrickLength * 0.5 - _MortarThickness * 0.5)) {
                        float halfBrickCellX = fmod(relativeX, (_BrickLength * 0.5));
                        cellY = fmod(pos.y, totalBrickHeight);
                        return halfBrickCellX > (_BrickLength * 0.5) || cellY > _BrickHeight;
                    }
                    
                    // Calculate cell position with proper alternating offset
                    if (isRestartOffsetRow) {
                        float adjustedX = relativeX - (_BrickLength * 0.5 + _MortarThickness * 0.5);
                        cellX = fmod(adjustedX, totalBrickWidth);
                    } else {
                        cellX = fmod(relativeX, totalBrickWidth);
                    }
                    cellY = fmod(pos.y, totalBrickHeight);
                } else {
                    // No motion joint - standard pattern
                    cellX = fmod(pos.x - offsetX, totalBrickWidth);
                    cellY = fmod(pos.y, totalBrickHeight);
                }
                
                if (cellX < 0) cellX += totalBrickWidth;
                
                // Apply unified ending logic
                return (!thisRowEndsWithHalf && cellX > _BrickLength && distanceFromWallEnd > _BrickLength)
                    || (thisRowEndsWithHalf && cellX > _BrickLength && distanceFromWallEnd > (_BrickLength - _MortarThickness)/2)
                    || cellY > _BrickHeight;
            }

            float4 checkBrickIdMotionJointAndCutoutEdgeBrickLength(float2 pos,
                float brickStartX, int row, int segmentId, float totalBrickHeight)
            {
                // Check if this brick gets cut by any motion joint
                float brickEndX = brickStartX + _BrickLength;

                [loop]
                for (int i = 0; i < _MotionJointCount; i++) {
                    float4 jointData = getMotionJointData(i);
                    if (jointData.y <= 0) continue;
                    
                    float jointLeftEdge = jointData.x - jointData.y * 0.5;
                    
                    // If joint cuts this brick and we're not in compensation area
                    if (jointLeftEdge > brickStartX && jointLeftEdge < brickEndX) {
                        brickEndX = jointLeftEdge;
                        break;
                    }
                }

                // Check if this brick gets cut by any cutout
                [loop] 
                for (int j = 0; j < _RectCutoutCount; j++) {
                    float4 cutoutData = getRectCutoutData(j);
                    if (cutoutData.z <= 0 || cutoutData.w <= 0) continue;
                    
                    float cutoutLeft = cutoutData.x - cutoutData.z;
                    float cutoutBottom = cutoutData.y;
                    float cutoutTop = cutoutData.y + cutoutData.w;
                    
                    // Check if cutout affects this row
                    float rowY = row * totalBrickHeight;
                    if (rowY >= cutoutBottom && rowY < cutoutTop) {
                        if (cutoutLeft > brickStartX && cutoutLeft < brickEndX) {
                            brickEndX = cutoutLeft;
                            break;
                        }
                    }
                }

                float actualLength = brickEndX - brickStartX;
                return float4(segmentId, row, actualLength, _BrickHeight);
            }

            float4 getBrickIdWithPatternRestart(float2 pos) {
                float totalBrickWidth = _BrickLength + _MortarThickness;
                float totalBrickHeight = _BrickHeight + _MortarThickness;
                
                int row = floor(pos.y / totalBrickHeight);

                float nearestCutX = _WallLength; // Default to wall end

                // Check all joints for cutting
                [loop]
                for (int i = 0; i < _MotionJointCount; i++) {
                    float4 jointData = getMotionJointData(i);
                    if (jointData.y <= 0) continue;
                    
                    float jointLeftEdge = jointData.x - jointData.y * 0.5;
                    if (jointLeftEdge > pos.x && jointLeftEdge < nearestCutX) {
                        nearestCutX = jointLeftEdge;
                    }
                }

                // Check all cutouts for cutting  
                [loop]
                for (int j = 0; j < _RectCutoutCount; j++) {
                    float4 cutoutData = getRectCutoutData(j);
                    if (cutoutData.z <= 0 || cutoutData.w <= 0) continue;
                    
                    float cutoutLeft = cutoutData.x - cutoutData.z;
                    float cutoutBottom = cutoutData.y;
                    float cutoutTop = cutoutData.y + cutoutData.w;
                    
                    float rowY = row * totalBrickHeight;
                    if (rowY >= cutoutBottom && rowY < cutoutTop) {
                        if (cutoutLeft > pos.x && cutoutLeft < nearestCutX) {
                            nearestCutX = cutoutLeft;
                        }
                    }
                }
                
                // Check for motion joint compensation areas first
                float compensationJointX, compensationCutStartX, halfBrickStartX;
                if (needsLeftSideCompensation(pos, compensationJointX, compensationCutStartX, halfBrickStartX)) {
                    // In compensation cut brick area
                    float compensationCutEndX = halfBrickStartX - _MortarThickness;
                    if (pos.x >= compensationCutStartX && pos.x <= compensationCutEndX) {
                        int compensationId = (int)(compensationJointX * 10) + row;
                        float cutBrickLength = compensationCutEndX - compensationCutStartX;
                        return float4(compensationId + 5000, row, cutBrickLength, compensationCutStartX);
                    }
                    
                    // In half brick area
                    if (pos.x >= halfBrickStartX && pos.x <= (halfBrickStartX + (_BrickLength * 0.5))) {
                        int halfBrickId = (int)(compensationJointX * 10) + row + 10000;
                        return float4(halfBrickId + 6000, row, _BrickLength * 0.5, halfBrickStartX);
                    }

                    // Handle the regular brick that gets cut by the joint
                    if (pos.x < compensationCutStartX) {
                        // Find the segment start
                        float segmentStartX = 0;
                        float jointThickness = 10.0;
                        [loop]
                        for (int k = 0; k < _MotionJointCount; k++) {
                            float4 jointData = getMotionJointData(k);
                            if (jointData.x < compensationJointX && jointData.x > segmentStartX) {
                                segmentStartX = jointData.x + jointData.y * 0.5;
                            }

                            if (abs(jointData.x - compensationJointX) < 0.1) {
                                jointThickness = jointData.y;
                            }
                        }
                        
                        float jointLeftEdge = compensationJointX - (jointThickness * 0.5);
                        
                        // Add pattern restart logic based on the segment start joint
                        bool restartWithFull = shouldRestartWithFullBrick(segmentStartX - 5.0); // Approximate the joint position
                        bool isRestartOffsetRow = restartWithFull ? ((row % 2) == 1) : ((row % 2) == 0);
                        
                        float relativeX = pos.x - segmentStartX;
                        int col;
                        float brickStartX;
                        
                        if (isRestartOffsetRow) {
                            float adjustedX = relativeX - (_BrickLength * 0.5 + _MortarThickness * 0.5);
                            col = floor(adjustedX / totalBrickWidth);
                            brickStartX = segmentStartX + (_BrickLength * 0.5 + _MortarThickness * 0.5) + (col * totalBrickWidth);
                        } else {
                            col = floor(relativeX / totalBrickWidth);
                            brickStartX = segmentStartX + (col * totalBrickWidth);
                        }
                        
                        if (jointLeftEdge - brickStartX < _BrickLength * 1.5 && brickStartX < jointLeftEdge)
                        {
                            float actualLength = jointLeftEdge - brickStartX - _BrickLength * 0.5 - _MortarThickness;
                            int segmentId = (int)(segmentStartX * 10);
                            return float4(segmentId + col + (isRestartOffsetRow ? 2000 : 3000), row, actualLength, brickStartX);
                        }
                    }
                }
                
                // Check for cutout compensation areas
                float cutoutLeftX, cutoutCompensationCutStartX, cutoutHalfBrickStartX;
                if (needsLeftSideCompensationForCutout(pos, cutoutLeftX, cutoutCompensationCutStartX, cutoutHalfBrickStartX)) {
                    // In cutout compensation cut brick area
                    float cutoutCompensationCutEndX = cutoutHalfBrickStartX - _MortarThickness;
                    if (pos.x >= cutoutCompensationCutStartX && pos.x <= cutoutCompensationCutEndX) {
                        int cutoutCompId = (int)(cutoutLeftX * 10) + row;
                        float cutBrickLength = cutoutCompensationCutEndX - cutoutCompensationCutStartX;
                        return float4(cutoutCompId + 7000, row, cutBrickLength, cutoutCompensationCutStartX);
                    }
                    
                    // In cutout compensation half brick area
                    if (pos.x >= cutoutHalfBrickStartX && pos.x <= (cutoutHalfBrickStartX + (_BrickLength * 0.5))) {
                        int cutoutHalfId = (int)(cutoutLeftX * 10) + row + 10000;
                        return float4(cutoutHalfId + 8000, row, _BrickLength * 0.5, cutoutHalfBrickStartX);
                    }
                }
                
                // Standard pattern logic
                MotionJointInfo jointInfo = getMotionJointToLeft(pos);
                
                if (jointInfo.isValid)
                {
                    float segmentStartX = jointInfo.xPosition + jointInfo.thickness * 0.5;
                    float relativeX = pos.x - segmentStartX;
                    
                    bool restartWithFull = shouldRestartWithFullBrick(jointInfo.xPosition);
                    bool isRestartOffsetRow = restartWithFull ? row % 2 == 1 : row % 2 == 0;
                    
                    int segmentId = (int)(jointInfo.xPosition * 10);

                    // Use original row offset for wall ending, just like mortar logic
                    bool originalIsOffsetRow = row % 2 == 1;
                    bool wallShouldEndWithHalf = shouldEndWithHalfBrick(_WallLength);
                    bool thisRowEndsWithHalf = wallShouldEndWithHalf ? !originalIsOffsetRow : originalIsOffsetRow;
                    
                    if (isRestartOffsetRow)
                    {
                        if (relativeX < _BrickLength * 0.5 + _MortarThickness * 0.5) {
                            return float4(segmentId + 1000, row, _BrickLength * 0.5, segmentStartX);
                        }
                        else
                        {
                            float adjustedX = relativeX - (_BrickLength * 0.5 + _MortarThickness * 0.5);
                            int col = floor(adjustedX / totalBrickWidth);
                            float brickStartX = segmentStartX + (_BrickLength * 0.5 + _MortarThickness * 0.5) + (col * totalBrickWidth);
                            
                            if (thisRowEndsWithHalf) {
                                float finalMortarX = _WallLength - (_BrickLength * 0.5 + _MortarThickness * 0.5);
                                float finalHalfBrickStart = _WallLength - (_BrickLength * 0.5);
                                
                                if (pos.x >= finalHalfBrickStart) {
                                    return float4(_EdgeBrickId, row, _BrickLength * 0.5, finalHalfBrickStart);
                                } else if (brickStartX + _BrickLength > finalMortarX) {
                                    float actualLength = finalMortarX - brickStartX;
                                    return float4(segmentId + col + 2000, row, actualLength, brickStartX);
                                }
                            }
                            else {
                                float finalMortarX = _WallLength - (_BrickLength + _MortarThickness);
                                float finalBrickStart = _WallLength - _BrickLength;
                                
                                if (pos.x >= finalBrickStart) {
                                    return float4(_EdgeBrickId, row, _BrickLength, finalBrickStart);
                                } else if (brickStartX + _BrickLength > finalMortarX) {
                                    float actualLength = finalMortarX - brickStartX;
                                    return float4(segmentId + col + 2000, row, actualLength, brickStartX);
                                }
                            }

                            float brickEndX = min(brickStartX + _BrickLength, nearestCutX);
                            float actualLength = brickEndX - brickStartX;
                            return float4(segmentId + col + 2000, row, actualLength, brickStartX);
                        }
                    }
                    else
                    {
                        int col = floor(relativeX / totalBrickWidth);
                        float brickStartX = segmentStartX + (col * totalBrickWidth);
                        
                        if (thisRowEndsWithHalf) {
                            float finalMortarX = _WallLength - (_BrickLength * 0.5 + _MortarThickness * 0.5);
                            float finalHalfBrickStart = _WallLength - (_BrickLength * 0.5);
                            
                            if (pos.x >= finalHalfBrickStart) {
                                return float4(_EdgeBrickId, row, _BrickLength * 0.5, finalHalfBrickStart);
                            } else if (brickStartX + _BrickLength > finalMortarX) {
                                float actualLength = finalMortarX - brickStartX;
                                return float4(segmentId + col + 3000, row, actualLength, brickStartX);
                            }
                        } else {
                            float finalMortarX = _WallLength - (_BrickLength + _MortarThickness);
                            float finalBrickStart = _WallLength - _BrickLength;
                            
                            if (pos.x >= finalBrickStart) {
                                return float4(_EdgeBrickId, row, _BrickLength, finalBrickStart);
                            } else if (brickStartX + _BrickLength > finalMortarX) {
                                float actualLength = finalMortarX - brickStartX;
                                return float4(segmentId + col + 3000, row, actualLength, brickStartX);
                            }
                        }

                        float brickEndX = min(brickStartX + _BrickLength, nearestCutX);
                        float actualLength = brickEndX - brickStartX;
                        return float4(segmentId + col + 3000, row, actualLength, brickStartX);
                    }
                }
                else
                {
                    bool baseIsOffsetRow = _StartWithHalfBrick > 0 ? row % 2 == 0 : row % 2 == 1;
                    float offsetX = baseIsOffsetRow ? _BrickLength * 0.5 + _MortarThickness * 0.5 : 0.0;
                    
                    if (baseIsOffsetRow && pos.x < offsetX) {
                        // return float4(9200 + row, row, _BrickLength * 0.5, 0.0);
                        return float4(_EdgeBrickId, row, _BrickLength * 0.5, 0.0);
                    }
                    
                    // Wall ending from mortar logic
                    bool originalIsOffsetRow = row % 2 == 1;
                    bool wallShouldEndWithHalf = shouldEndWithHalfBrick(_WallLength);
                    bool thisRowEndsWithHalf = wallShouldEndWithHalf ? !originalIsOffsetRow : originalIsOffsetRow;
                    
                    float relativeX = pos.x - offsetX;
                    int col = floor(relativeX / totalBrickWidth);
                    float brickStartX = offsetX + (col * totalBrickWidth);
                    
                    // Based on the mortar line positions in isMortarWithPatternRestart:
                    if (thisRowEndsWithHalf) {
                        // Mortar line at _WallLength - (_BrickLength * 0.5 + _MortarThickness * 0.5)
                        float finalMortarX = _WallLength - (_BrickLength * 0.5 + _MortarThickness * 0.5);
                        float finalHalfBrickStart = _WallLength - _BrickLength * 0.5;
                        
                        if (pos.x >= finalHalfBrickStart) {
                            // Final half brick
                            return float4(_EdgeBrickId, row, _BrickLength * 0.5, finalHalfBrickStart);
                        }
                        if (brickStartX + _BrickLength > finalMortarX) {
                            // Cut brick before final half brick
                            float actualLength = finalMortarX - brickStartX;
                            return float4(col + (baseIsOffsetRow ? 4000 : 0), row, actualLength, brickStartX);
                        }
                    } else {
                        // Mortar line at _WallLength - (_BrickLength + _MortarThickness)
                        float finalMortarX = _WallLength - (_BrickLength + _MortarThickness);
                        float finalBrickStart = _WallLength - _BrickLength;
                        
                        if (pos.x >= finalBrickStart) {
                            // Final full brick
                            return float4(_EdgeBrickId, row, _BrickLength, finalBrickStart);
                        }
                        if (brickStartX + _BrickLength > finalMortarX) {
                            // Cut brick before final brick
                            float actualLength = finalMortarX - brickStartX;
                            return float4(col + (baseIsOffsetRow ? 4000 : 0), row, actualLength, brickStartX);
                        }
                    }
                    
                    // Standard free length brick
                    float brickEndX = min(brickStartX + _BrickLength, nearestCutX);
                    float actualLength = brickEndX - brickStartX;

                    float idX = brickStartX < _BrickLength ? _EdgeBrickId : col + (baseIsOffsetRow ? 4000 : 0);
                    // float idX = col + (baseIsOffsetRow ? 4000 : 0);
                    
                    return float4(idX, row, actualLength, brickStartX);
                }
            }

            float2 getFaultyBrickRangesMm()
            {
                // For a 210mm whole length, this range comes out to be (105, 139)mm.
                float rangeBottom = round(_BrickLength * 0.5f);
                return int2(rangeBottom, rangeBottom + 34);
            }

            bool isPitchCutout(float2 pos)
            {
                bool isInsideLeft = false;
                bool isInsideRight = false;
                
                if (_HasLeftPitchCutout == 1)
                {
                    float ySlope = _LeftPitchCutoutPitchTan * (pos.x / 1000) + _LeftPitchCutoutWallLevelHeightPointMeters;
                    isInsideLeft = pos.x >= 0 && pos.x < _LeftPitchCutoutWallCenterOffsetPointMm.x
                        && pos.y > ySlope * 1000 && pos.y <= _WallHeight;
                }

                if (_HasRightPitchCutout == 1)
                {
                    // Measure from right edge for symmetry
                    float distanceFromRightEdge = _WallLength - pos.x;
                    float ySlope = _RightPitchCutoutPitchTan * (distanceFromRightEdge / 1000) + _RightPitchCutoutWallLevelHeightPointMeters;
                    
                    isInsideRight = pos.x > _RightPitchCutoutWallCenterOffsetPointMm.x && pos.x <= _WallLength
                        && pos.y > ySlope * 1000 && pos.y <= _WallHeight;
                }

                return isInsideLeft || isInsideRight;
            }

            float distanceToPitchCutoutLine(float2 pos)
            {
                float minDistance = 1000000.0;
                
                if (_HasLeftPitchCutout == 1 && pos.x > 0 && pos.x < _LeftPitchCutoutWallCenterOffsetPointMm.x)
                {
                    float slope = _LeftPitchCutoutPitchTan;
                    float yIntercept = _LeftPitchCutoutWallLevelHeightPointMeters * 1000;
                    float lineY = slope * pos.x + yIntercept;
                    
                    // Just use vertical distance, adjust threshold accordingly
                    float distance = abs(pos.y - lineY);
                    minDistance = min(minDistance, distance);
                }

                if (_HasRightPitchCutout == 1 && pos.x > _RightPitchCutoutWallCenterOffsetPointMm.x && pos.x < _WallLength)
                {
                    // Measure from right edge, use positive tan (same as left side)
                    float distanceFromRightEdge = _WallLength - pos.x;
                    float slope = _RightPitchCutoutPitchTan;
                    float yIntercept = _RightPitchCutoutWallLevelHeightPointMeters * 1000;
                    float lineY = slope * distanceFromRightEdge + yIntercept;
                    
                    float distance = abs(pos.y - lineY);
                    minDistance = min(minDistance, distance);
                }
                
                return minDistance;
            }

            float4 checkAndRenderPitchCutoutLines(float2 pos, float4 finalColor)
            {
                float lineDistance = distanceToPitchCutoutLine(pos);

                // Calculate screen-space derivative to adapt to zoom level
                float2 screenDerivative = fwidth(pos);
                float pixelSize = length(screenDerivative);

                // Adaptive line width based on zoom level
                float adaptiveLineWidth = max(0.1, pixelSize * _PitchCutoutLineWidth);
                float adaptiveAAWidth = max(0.25, pixelSize * _PitchCutoutLineAAWidth);

                if (lineDistance < adaptiveLineWidth + adaptiveAAWidth)
                {
                    float lineAlpha = 1.0 - smoothstep(adaptiveLineWidth - adaptiveAAWidth, 
                                                       adaptiveLineWidth + adaptiveAAWidth, 
                                                       lineDistance);
                    return lerp(finalColor, _PitchCutoutLineColor, lineAlpha);
                }
                return finalColor;
            }

            float4 renderBrick(float2 pos) {
                float4 brickData = getBrickIdWithPatternRestart(pos);
                int2 brickId = int2(brickData.x, brickData.y);
                float brickLength = brickData.z;
                float brickStartX = brickData.w;

                float4 pitchCutoutCheck = float4(1,1,1,1);
                
                // Check if brick is fully in pitch cutout using the already calculated data
                float totalBrickHeight = _BrickHeight + _MortarThickness;
                float brickStartY = brickId.y * totalBrickHeight;
                float brickEndX = brickStartX + brickLength;
                float brickEndY = brickStartY + _BrickHeight;

                // First check if all four points of a brick are fully inside pitch cutout area.
                if (isPitchCutout(float2(brickStartX, brickStartY + _MortarThickness))
                    && isPitchCutout(float2(brickEndX, brickStartY + _MortarThickness))
                    && isPitchCutout(float2(brickStartX, brickEndY))
                    && isPitchCutout(float2(brickEndX, brickEndY)))
                {
                    // If yes, then also check whether all four brick points reside within the same pitch cutout or not, in the case of both side pitch cutouts being present.
                    // (If not, then this brick is overlapped by two adjacent pitch cutouts, which means it needs to be excluded from pitch cutout area).
                    // This situation is Conceptually ONLY possible when the center offsets for both side pitch cutouts are zero,
                    // and the center topmost brick is being overlapped by both of them, in which case, the center brick is to be excluded.
                    if (_HasLeftPitchCutout && _HasRightPitchCutout)
                    {
                        if ((brickStartX < _LeftPitchCutoutWallCenterOffsetPointMm.x && brickEndX < _LeftPitchCutoutWallCenterOffsetPointMm.x)
                            || (brickStartX > _RightPitchCutoutWallCenterOffsetPointMm.x && brickEndX > _RightPitchCutoutWallCenterOffsetPointMm.x)) {
                            pitchCutoutCheck.a = _PitchCutoutOpacity; }
                    }
                    // Otherwise normally if only one pitch cutout is present, include brick inside whatever pitch cutout it is fully enclosed in.
                    else {
                        pitchCutoutCheck.a = _PitchCutoutOpacity; }
                }
                
                int lengthMM = (int)round(brickLength);

                if (_ShowDebugLengthColors)
                {
                    // DEBUG: More granular length visualization
                    float2 faultyRange = getFaultyBrickRangesMm();
                    
                    // Very specific length ranges
                    if (lengthMM < _MinimumBrickLength) {
                        return float4(1, 0, 0, 1) * pitchCutoutCheck; // Red: < 45mm (FAULT)
                    }
                    if (lengthMM >= _MinimumBrickLength && lengthMM < getHalfBrickLength() - _BrickLengthCheckThreshold) {
                        return float4(1, 0.4, 0.4, 1) * pitchCutoutCheck; // Light red: 45-99.99mm
                    }
                    if (lengthMM >= getHalfBrickLength() - _BrickLengthCheckThreshold && lengthMM < faultyRange[0] + 0.99) {
                        return float4(0, 0, 1, 1) * pitchCutoutCheck; // Blue: 99.99-100.99mm (half brick range)
                    }
                    if (lengthMM >= getHalfBrickLength() + 1 - _BrickLengthCheckThreshold && lengthMM < faultyRange[0] - _BrickLengthCheckThreshold) {
                        return float4(0, 1, 1, 1) * pitchCutoutCheck; // Cyan: 100.99-104.99mm
                    }
                    if (lengthMM >= faultyRange[0] - _BrickLengthCheckThreshold && lengthMM < faultyRange[1] + 0.99) {
                        return float4(1, 0, 1, 1) * pitchCutoutCheck; // Magenta: 104.99-139.99mm (FAULT)
                    }
                    if (lengthMM >= _BrickLength - _BrickLengthCheckThreshold && lengthMM < _BrickLength + 1 - _BrickLengthCheckThreshold) {
                        return float4(0, 0.8, 0, 1) * pitchCutoutCheck; // Green: 209.99-210.99mm (standard brick)
                    }
                    
                    return float4(0.75, 0.75, 0, 1) * pitchCutoutCheck; // Yellow: > 210.99mm or other lengths
                }        

                // Standard coloring with variation
                float4 brickColor = _BrickColor;
                int uniqueBrickId = brickId.x * 10000 + brickId.y;
                
                // Color variation
                float variation = frac(sin(dot(float2(brickId.x, brickId.y), float2(12.9898, 78.233))) * 43758.5453);
                brickColor.rgb *= lerp(0.9, 1.1, variation);                
                
                if (uniqueBrickId == _HighlightBrickId) {
                    brickColor = lerp(brickColor, _BrickHighlightColor, 0.5);
                }
                
                return brickColor * pitchCutoutCheck;
            }
            
            float4 frag(Varyings input) : SV_Target
            {
                float2 pos = float2(input.uv.x * _WallLength * _WallQuadScaleX, input.uv.y * _WallHeight);    // Local space of wall.
                
                pos.y -= _MortarThickness;
                
                if (pos.x < 0 || pos.x > _WallLength || pos.y > _WallHeight) {
                    return float4(0, 0, 0, 0);
                }

                float4 pitchCutoutCol = float4(1, 1, 1, 1);

                if (isPitchCutout(pos)) {
                    pitchCutoutCol = float4(1, 1, 1, _PitchCutoutOpacity);
                }
                
                if (isMortarWithPatternRestart(pos)) {
                    return _MortarColor * pitchCutoutCol;
                }

                float4 finalColor = renderBrick(pos);

                // Draw pitch cutout boundary line with adaptive width                
                finalColor = checkAndRenderPitchCutoutLines(pos, finalColor);
                
                return finalColor;
            }
            ENDHLSL
        }
    }
    
    FallBack "Universal Render Pipeline/Unlit"
}