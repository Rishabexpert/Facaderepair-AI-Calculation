using Plugins.Line_Renderer;
using Unity.Mathematics;
using UnityEngine;
using WindowsImport.User32;
using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts.Frontend.SideView
{
    /// <summary>
    /// Behaviour to handle the actual horizontal/vertical reference grid line visuals in scene.
    /// </summary>
    public class UnityReferenceGridLine : UnityWallObject
    {
        internal UnityWallFacade Wall;

        internal ReferenceGridLine Data
        {
            get
            {
                var returnedVal = new ReferenceGridLine { positionMm = -1000000 };         // Safe default so faulty element is never visible.

                if (Wall == null) return returnedVal;
                
                var selectedDataRefLinesList = InitializedIsHorizontal ? Wall.WallData.referenceGridLinesHorizontal : Wall.WallData.referenceGridLinesVertical;
                var selectedUnityObjectsRefLinesList = InitializedIsHorizontal ? Wall.UnityReferenceGridLinesHorizontal : Wall.UnityReferenceGridLinesVertical;

                if (selectedDataRefLinesList.Count == selectedUnityObjectsRefLinesList.Count
                    && selectedUnityObjectsRefLinesList.Contains(this))
                    returnedVal = selectedDataRefLinesList[selectedUnityObjectsRefLinesList.IndexOf(this)];
                
                return returnedVal;
            }
        }

        internal void SetData(ReferenceGridLine newData)
        {
            if (newData.isHorizontal)
                Wall.WallData.referenceGridLinesHorizontal[Wall.UnityReferenceGridLinesHorizontal.IndexOf(this)] = newData;
            else
                Wall.WallData.referenceGridLinesVertical[Wall.UnityReferenceGridLinesVertical.IndexOf(this)] = newData;
        }
        
        private Renderer _lineRenderer;
        
        private LineMesh _lineMesh;
        
        private Color _initializedColor;
        
        private float2 InitializedPositionMm { get; set; }

        private bool InitializedIsHorizontal { get; set; }
    
        // internal bool IsHorizontalBoolChanged { get; private set; }

        private bool IsPositionChanged { get; set; }
        
        private bool _highlightingAllowed;
        
        private int _elementNumber;

        internal void Initialize(UnityWallFacade parentWall, ReferenceGridLine data)
        {
            base.Initialize();
            
            _highlightingAllowed = true;
            
            Wall = parentWall;

            _lineRenderer = GetComponent<Renderer>();
            _lineMesh = GetComponent<LineMesh>();

            InitializedIsHorizontal = data.isHorizontal;
            InitializedPositionMm = data.positionMm;
            
            _initializedColor = _lineRenderer.sharedMaterial.color;

            UpdateIndexLabel();
        }

        internal void UpdateVisualWallOrdering()
        {
            InitializedIsHorizontal = Data.isHorizontal;
            InitializedPositionMm = Data.positionMm;
            
            var wallPos = Wall.transform.position;

            var linePosMeters = Data.isHorizontal
                ? new Vector3(wallPos.x + Wall.WallData.lengthMeters, 1f, Data.positionMm.y / 1000f)
                : new Vector3(wallPos.x + Data.positionMm.x / 1000f, 1f, MainProgram.MainParameters.wallHeightMm / 1000f);
            
            DrawLines.ChangeLine(
                _lineMesh,
                new Vector3(linePosMeters.x, 1f, linePosMeters.z),
                Data.isHorizontal ? Vector3.left * (Wall.WallData.lengthMeters + 0.025f)
                    : Vector3.back * (MainProgram.MainParameters.wallHeightMm / 1000 + 0.15f));
            
            UpdateIndexLabel();
        }
        
        private void UpdateIndexLabel()
        {
            var isHorizontal = Data.isHorizontal;
            var wallPos = Wall.transform.position;
            var linePos = transform.position;
            
            var selectedUnityObjectsRefLinesList = InitializedIsHorizontal ? Wall.UnityReferenceGridLinesHorizontal : Wall.UnityReferenceGridLinesVertical;
            var index = selectedUnityObjectsRefLinesList.IndexOf(this);

            if (!Label)
            {
                var labelObj = Instantiate(interfaceManager.unityReferenceGridLineLabelPrefab).transform;
                Label = labelObj.GetComponent<NumberingObject>();
            
                labelObj.SetParent(transform,true);
                labelObj.position = new Vector3(isHorizontal ? wallPos.x - 0.13f : linePos.x, labelObj.position.y, isHorizontal ? linePos.z : -0.22f);
            
                Label.SetColor(MainProgram.GlobalColors.referenceGridLineVisualColor);
            }
            
            Label.UpdateWithIncrementedIndexAndLabel(index, (isHorizontal ? "Y" : "X")
                                                                 + $" {Mathf.RoundToInt(isHorizontal ? Data.positionMm.y : Data.positionMm.x)}");
            
            _elementNumber = index + 1;
        }
    
        internal void SetHighlighted(bool activate)
        {
            if (!_highlightingAllowed)
                return;
        
            _lineRenderer.material.color = activate ?
                MainProgram.GlobalColors.referenceGridLineVisualHighlightedColor
                : _initializedColor;
        }
    
        internal void UpdateComponent()
        {
            IsPositionChanged = !MainProgram.IsFloatApproximatelyEqualTo(InitializedIsHorizontal ?
                Data.positionMm.y : Data.positionMm.x, InitializedIsHorizontal ? InitializedPositionMm.y : InitializedPositionMm.x);

            if (!IsPositionChanged)
            {
                Debug.Log("Nothing changed on reference grid line, aborting update.");
                return;
            }
        
            if (Wall == null)
            {
                Debug.LogError("Given wall segment for reference grid line is null");
                return;
            }

            if (wallFacadeManager == null) return;
            
            var validityState = InterfaceManager.IsWallObjectPlacementOutsideWallBounds(Wall,
                new Vector2(Wall.transform.position.x * 1000f + Data.positionMm.x, Data.positionMm.y),
                InitializedIsHorizontal ? InteractionMode.PlaceHorizontalGridLine : InteractionMode.PlaceVerticalGridLine).Item1;
            
            if (!validityState.IsAnyInvalidState)
            {
                // Is a valid state, apply update.
                wallFacadeManager.UpdateRefGridLine(Wall, this);
                InitializedPositionMm = Data.positionMm;
            
                var wallPos = Wall.transform.position;
                var linePosMeters = InitializedIsHorizontal
                    ? new Vector3(wallPos.x + Wall.WallData.lengthMeters, 1f, Data.positionMm.y / 1000f)
                    : new Vector3(wallPos.x + Data.positionMm.x / 1000f, 1f, MainProgram.MainParameters.wallHeightMm / 1000f);
                    
                transform.position = new Vector3(linePosMeters.x, 1f, linePosMeters.z);

                MainProgram.ReOrderReferenceGridLinesList(Wall, InitializedIsHorizontal);
            }
            else
            {
                // Else we have a conflict, show where.
                var reason = string.Empty;

                var suffixStart = InitializedIsHorizontal ? interfaceManager.LocalizationData.bottom : interfaceManager.LocalizationData.start;
                var suffixEnd = InitializedIsHorizontal ? interfaceManager.LocalizationData.top : interfaceManager.LocalizationData.end;
                
                var directionPrefix = InitializedIsHorizontal ? interfaceManager.LocalizationData.horizontal : interfaceManager.LocalizationData.vertical;

                if (validityState.IsOutsideWallStartZoneForWallIndex.IsInvalid)
                    reason = string.Format(interfaceManager.LocalizationData.refGridLineInvalidUpdateReasonWallStartEnd, validityState.IsOutsideWallStartZoneForWallIndex.ProximityObjectIndex + 1, suffixStart);
                else if (validityState.IsOutsideWallEndZoneForWallIndex.IsInvalid)
                    reason = string.Format(interfaceManager.LocalizationData.refGridLineInvalidUpdateReasonWallStartEnd, validityState.IsOutsideWallEndZoneForWallIndex.ProximityObjectIndex + 1, suffixEnd);
                
                var message = string.Format(interfaceManager.LocalizationData.refGridLineInvalidUpdateMainMessage, directionPrefix, _elementNumber, validityState.WallIndex + 1, reason);
                
                // Use appropriate message for what is causing the invalidity.
                User32.MessageBox
                (
                    message,
                    interfaceManager.LocalizationData.updateReferenceGridLineError,
                    User32.MessageBoxType.WARNING
                );

                var data = Data;
                data.positionMm = InitializedPositionMm;
                SetData(data);
            }
            
            IsPositionChanged = false;
            
            HierarchyInspectorView.ClearInspectorEmptyGlobal();
                
            UpdateVisualWallOrdering();
        }
    }
}