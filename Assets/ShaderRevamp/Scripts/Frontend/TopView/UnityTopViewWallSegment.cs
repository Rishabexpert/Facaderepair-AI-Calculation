using System.Collections.Generic;
using ShaderRevamp.Scripts.Frontend.SideView;
using UnityEngine;
using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts.Frontend.TopView
{
    /// <summary>
    /// Component class attached to every drawn top view floor plan line,
    /// Defines top view lines behaviour, setting sizing, coloring, rotations and connection states.
    /// </summary>
    public class UnityTopViewWallSegment : MonoBehaviour
    {
        internal UnityWallFacade Wall;
        
        [SerializeField] internal Renderer rend;
        
        [SerializeField] private Material normalMaterial;
        [SerializeField] private Material highlightMaterial;

        [SerializeField] private float normalLocalYHeight;
        [SerializeField] private float highlightedLocalYHeight = 0.6f;

        internal void Initialize(UnityWallFacade wall)
        {
            Wall = wall;
            UpdatePositionRotationByConnected();
        }

        internal void SetHighlight(bool isHighlighted)
        {
            transform.localPosition = new Vector3(
                transform.localPosition.x,
                isHighlighted ? highlightedLocalYHeight : normalLocalYHeight,
                transform.localPosition.z);
            
            rend.sharedMaterial = isHighlighted ? highlightMaterial : normalMaterial;
        }

        internal void UpdatePositionRotationByConnected()
        {
            var thisData = Wall.WallData;
            transform.rotation = thisData.floorPlanWallDirection switch
            {
                Direction.North => Quaternion.Euler(0, 0, 0),
                Direction.East => Quaternion.Euler(0, 90, 0),
                Direction.South => Quaternion.Euler(0, 180, 0),
                Direction.West => Quaternion.Euler(0, 270, 0),
                _ => new Quaternion()
            };

            var firstLinePos = new Vector3(Wall.WallData.floorPlanVisualPosition.x, 0, Wall.WallData.floorPlanVisualPosition.z);

            var index = BrickWallFacadeManager.GetIndexOfWallSegment(Wall);

            if (index < 1)
                transform.position = firstLinePos;
            else
            {
                // If this wall's start side has another wall connected to it, adjust position and rotation.
                if (Wall.ConnectedStartSideWall)
                {
                    var connectedWall = Wall.ConnectedStartSideWall;
                    var connectedLine = connectedWall.TopViewDrawingLine;
                            
                    var connectedLineAnchorPos = connectedLine.rend.transform.position;      // lineAnchorPos starts from Bottom left anchor position of wall segment line.
                    var connectedLineMeshExtents = connectedLine.rend.bounds.extents;
                    var connectedData = connectedWall.WallData;
                
                    var connectedWallDirection = connectedData.floorPlanWallDirection;

                    var brickThicknessHalfMeters = MainProgram.MainParameters.BrickThicknessMm / 1000 / 2f;
                    
                    var thisWallStartsAtConnectedWallEndSide = TopViewManager.IsLoadingDesignFromFile || (connectedWall.ConnectedEndSideWall && connectedWall.ConnectedEndSideWall == Wall);
                    var newWallDirection = thisData.floorPlanWallDirection;
                    
                    var dirVectors = new Dictionary<Direction, (Vector3 forward, Vector3 right)>
                    {
                        { Direction.North, (Vector3.forward, Vector3.right) },
                        { Direction.East, (Vector3.right, Vector3.back) },
                        { Direction.South, (Vector3.back, Vector3.left) },
                        { Direction.West, (Vector3.left, Vector3.forward) }
                    };

                    var (forward, right) = dirVectors[connectedWallDirection];
                    var length = connectedWallDirection == Direction.North || connectedWallDirection == Direction.South 
                        ? connectedLineMeshExtents.z 
                        : connectedLineMeshExtents.x;

                    var centerOffset = forward * (length - brickThicknessHalfMeters);
                    var thicknessOffset = right * brickThicknessHalfMeters;

                    // Edge cases.
                    if (connectedWallDirection == Direction.North && newWallDirection == Direction.North)
                        thicknessOffset = new Vector3(0, 0, -brickThicknessHalfMeters);
                    else if (connectedWallDirection == Direction.East && newWallDirection == Direction.East)
                        thicknessOffset = new Vector3(-brickThicknessHalfMeters, 0, 0);
                    else if (connectedWallDirection == Direction.West && newWallDirection == Direction.West)
                        thicknessOffset = new Vector3(brickThicknessHalfMeters, 0, 0);
                    else if (connectedWallDirection == Direction.South && newWallDirection == Direction.South)
                        thicknessOffset = new Vector3(0, 0, brickThicknessHalfMeters);
                    else if (connectedWallDirection == Direction.North && newWallDirection == Direction.East)
                        thicknessOffset = new Vector3(-brickThicknessHalfMeters, 0, 0);
                    else if (connectedWallDirection == Direction.South && newWallDirection == Direction.West)
                        thicknessOffset = new Vector3(brickThicknessHalfMeters, 0, 0);
                    else if ((connectedWallDirection == Direction.East && newWallDirection == Direction.South) ||
                             (connectedWallDirection == Direction.West && newWallDirection == Direction.North))
                    {
                        thicknessOffset.z = -thicknessOffset.z;
                    }

                    var newLineStartSnapWorldPos = connectedLineAnchorPos + centerOffset - thicknessOffset;
                    var newLineEndSnapWorldPos = connectedLineAnchorPos + centerOffset + thicknessOffset;
                
                    var thisWallSnapWorldPos = thisWallStartsAtConnectedWallEndSide ? newLineEndSnapWorldPos : newLineStartSnapWorldPos;
                    
                    transform.position = new Vector3(thisWallSnapWorldPos.x, 0, thisWallSnapWorldPos.z);
                }
            }

            UpdateConnectionsState();
        }

        internal void UpdateConnectionsState()
        {
            Wall.IsLeftOpen = !Wall.ConnectedStartSideWall;
            Wall.IsRightOpen = Wall.WallData.isDesignClosingWall ? false : !Wall.ConnectedEndSideWall;
        }

        internal void UpdateLength()
        {
            transform.localScale = new Vector3
            (
                MainProgram.MainParameters.BrickThicknessMm / 1000f,
                1,
                Wall.WallData.lengthMeters
            );
            
            // Update connected wall positions.
            if (Wall && Wall.ConnectedStartSideWall&&  Wall.ConnectedStartSideWall.TopViewDrawingLine)
                Wall.ConnectedStartSideWall.TopViewDrawingLine.UpdatePositionRotationByConnected();
            
            if (Wall && Wall.ConnectedEndSideWall&&  Wall.ConnectedEndSideWall.TopViewDrawingLine)
                Wall.ConnectedEndSideWall.TopViewDrawingLine.UpdatePositionRotationByConnected();
        }
    }
}