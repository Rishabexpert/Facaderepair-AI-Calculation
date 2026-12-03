using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ShaderRevamp.Scripts.Frontend.SideView;
using ShaderRevamp.Scripts.Localization;
using UnityEngine;
using UnityEngine.UIElements;
using WindowsImport.User32;
using Position = UnityEngine.UIElements.Position;

using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts.Frontend
{
    /// <summary>
    /// Primary class to create/update/export Bill of materials (BOM) for the entire design.
    /// </summary>
    public class BomView : MonoBehaviour
    {
        internal static bool IsPointerOverScrollView { get; private set; }
    
        [SerializeField] private UIDocument uIDocument;
        
        private VisualElement _root;
        private LocalizationData _localizationData;
    
        private ScrollView _bomScrollView;
        private VisualElement _bomScrollContent;
        private Button _exportButton;
        
        private bool _isDragging;
        private Vector2 _lastMousePosition;

        private string _pcsSuffix;

        private readonly List<BomRow> _bomData = new();
        
        private BrickWallFacadeManager _wallFacadeManager;

        private void Awake()
        {
            _root = uIDocument.rootVisualElement;
            _localizationData = LocalizationManager.LocalizationData;
            
            _pcsSuffix = _localizationData.pcs;
        
            _bomScrollView = _root.Q<ScrollView>(StringConstants.BomBomScrollViewKey);
            _bomScrollContent = _bomScrollView.contentContainer;
            
            // Add mouse event handlers for drag scrolling
            _bomScrollView.RegisterCallback<MouseDownEvent>(OnMouseDown);
            _bomScrollView.RegisterCallback<MouseMoveEvent>(OnMouseMove);
            _bomScrollView.RegisterCallback<MouseUpEvent>(OnMouseUp);
            _bomScrollView.RegisterCallback<MouseLeaveEvent>(OnMouseLeave);
    
            // Add hover detection
            _bomScrollView.RegisterCallback<MouseEnterEvent>(_ => IsPointerOverScrollView = true);
            _bomScrollView.RegisterCallback<MouseLeaveEvent>(_ => IsPointerOverScrollView = false);
            
            _exportButton = _root.Q<Button>(StringConstants.BomExportButtonKey);
        
            _exportButton.clicked += ExportBom;

            ClearBomRows();
        }
        
        private void Start() => _wallFacadeManager = BrickWallFacadeManager.Instance;

        private void OnMouseDown(MouseDownEvent evt)
        {
            if (evt.button == 0) // Left mouse button
            {
                _isDragging = true;
                _lastMousePosition = evt.mousePosition;
                evt.StopPropagation();
            }
        }

        private void OnMouseMove(MouseMoveEvent evt)
        {
            if (_isDragging)
            {
                Vector2 delta = evt.mousePosition - _lastMousePosition;
                _bomScrollView.scrollOffset += new Vector2(0, -delta.y);
                _lastMousePosition = evt.mousePosition;
                evt.StopPropagation();
            }
        }

        private void OnMouseUp(MouseUpEvent evt)
        {
            if (evt.button == 0)
            {
                _isDragging = false;
                evt.StopPropagation();
            }
        }

        private void OnMouseLeave(MouseLeaveEvent evt)
        {
            _isDragging = false;
        }
        
        private void OnDisable()
        {
            if (_bomScrollView != null)
            {
                _bomScrollView.UnregisterCallback<MouseDownEvent>(OnMouseDown);
                _bomScrollView.UnregisterCallback<MouseMoveEvent>(OnMouseMove);
                _bomScrollView.UnregisterCallback<MouseUpEvent>(OnMouseUp);
                _bomScrollView.UnregisterCallback<MouseLeaveEvent>(OnMouseLeave);
            }
        }

        internal void RefreshBomData()
        {
            ClearBomRows();

            // CreateEmptyRowUI();
            
            if (!_wallFacadeManager || _wallFacadeManager.Walls.Count < 1) return;
        
            // All bricks excluding the ones fully inside pitch cutouts.
            var allBricks = _wallFacadeManager.Walls
                .SelectMany(w => w.allRowBrickDataSets
                    .Select(rB => rB.RowBricks
                        .Where(b => !b.IsInsidePitchCutout)))
                .ToArray();

            var totalThreeQuarterBricksCount = allBricks.Sum(rb => rb.Where(b => b.IsThreeQuarterLength).ToArray().Length);
            
            var totalWholeBricksCount = allBricks.Sum(rb => rb.Where(b => b.IsWholeLength).ToArray().Length);
            
            AddBomRow(totalWholeBricksCount, _pcsSuffix, _localizationData.brick, "");
            
            if (totalThreeQuarterBricksCount > 1)
                AddBomRow(totalThreeQuarterBricksCount, _pcsSuffix, _localizationData.threeQuarterBrick, "");
            
            // Excludes whole or three-quarter bricks.
            var allCutBricks = allBricks.SelectMany(rb => rb
                .Where(b => b is { IsWholeLength: false, IsThreeQuarterLength: false, LengthMm: > 1 })).ToArray();
            
            var uniqueCutBricks = GroupCutBricksByLength(allCutBricks);
        
            // uniqueCutBricks contains arrays of bricks grouped by length values
            foreach (var group in uniqueCutBricks)
            {
                var cutBrickLengthMm = (int)group[0].LengthMm;      // All elements in group array item here have same lengths,
                                                                    // hence we just take the first item's length.
                
                AddBomRow(group.Length, _pcsSuffix, _localizationData.cutBrick, $"L={cutBrickLengthMm} [mm]");
                // Debug.Log($"Group with lengths {cutBrickLengthMm} has {group.Length} bricks");
            }
        
            // Rect Cutouts
            var allCutoutsInScene = BrickWallFacadeManager.Instance.Walls.SelectMany(w => w.UnityRectCutouts).ToArray();
            
            // Lintels
            if (MainProgram.MainParameters.defaultRectCutoutLintelType != LintelType.None && allCutoutsInScene.Length > 0)
            {
                var lintelTypeLabel = MainProgram.MainParameters.defaultRectCutoutLintelType switch
                {
                    LintelType.TType => "T-Type",
                    LintelType.LType => "L-Type",
                    _ => "No"
                };
                
                var uniqueCutoutsByLength = GroupRectCutoutsByLength(allCutoutsInScene);
            
                var uniqueLintelCutoutLengthsInMm = new Dictionary<int, int>();
            
                foreach (var sameLengthCutouts in uniqueCutoutsByLength)
                {
                    if (!uniqueLintelCutoutLengthsInMm.ContainsKey(sameLengthCutouts.Length))
                        uniqueLintelCutoutLengthsInMm.Add(sameLengthCutouts.Length, Mathf.RoundToInt(sameLengthCutouts[0].Data.userReqSizeMm.x));
                }
            
                if (uniqueLintelCutoutLengthsInMm.Count > 0)
                {
                    foreach (var lintelUniqueLengthGroup in uniqueLintelCutoutLengthsInMm)
                        AddBomRow(lintelUniqueLengthGroup.Key, _pcsSuffix,
                            string.Format(_localizationData.lintelFormattedType, lintelTypeLabel),
                            $"L={lintelUniqueLengthGroup.Value} [mm]");
                }
            }
        
            // Layers
            var allWallsTotalAreaMm = Mathf.RoundToInt(BrickWallFacadeManager.Instance.Walls
                .Sum(w => w.WallData.lengthMm * MainProgram.MainParameters.wallHeightMm));
        
            // print($"BOM Calc, allWallsTotalAreaMm: {allWallsTotalAreaMm}");
        
            var allCutoutsTotalAreaMm = Mathf.RoundToInt(_wallFacadeManager.Walls.Sum(w => w.UnityRectCutouts.Sum(c
                => c.Data.userReqSizeMm.x * c.Data.finalClampedSizeMm.y)));
        
            // print($"BOM Calc, allCutoutsTotalAreaMm: {allCutoutsTotalAreaMm}");

            var allWallsTotalSurfaceAreaWithoutCutoutsInMm =
                Mathf.Clamp(allWallsTotalAreaMm - allCutoutsTotalAreaMm, 0, Mathf.Infinity);
        
            // print($"BOM Calc, allWallsTotalSurfaceAreaWithoutCutoutsInMm: {allWallsTotalSurfaceAreaWithoutCutoutsInMm}");

            var singleBrickHeightMm = MainProgram.MainParameters.brickHeightMm;
            var basicLayerTotalLengthMm = Mathf.RoundToInt(Mathf.Clamp(allWallsTotalSurfaceAreaWithoutCutoutsInMm / singleBrickHeightMm,
                500f, Mathf.Infinity));      // Keeping 500mm as safe minimum.
            
            // var basicLayerCount = (int)Mathf.Clamp(Mathf.RoundToInt(allBricks.Length / 2f), 0, Mathf.Infinity);
            
            // print($"BOM Calc, basicLayerTotalLengthMm: {basicLayerTotalLengthMm}");
        
            AddBomRow(Mathf.RoundToInt(basicLayerTotalLengthMm / 1000f), "m",
                $"{MainProgram.MainParameters.defaultLayerType.ToString().Replace('_',' ')}", "");
            
            // AddBomRow(basicLayerCount, _pcsSuffix, $"{BrickWallManager.MainParameters.defaultLayerType.ToString().Replace('_',' ')}", "");
        
            // Bridge
            // The number of bridges can be determined by dividing the total layer length by 2.
            // This is based on the assumption that layers have a length of around 2000 mm.
            var bridgePieces = Mathf.RoundToInt(basicLayerTotalLengthMm / 2000f);         
            AddBomRow(bridgePieces, _pcsSuffix, _localizationData.bridge, "");
            
            // Stand
            // The number of stands can be determined by dividing the total layer length (mm) by 5000.
            // This is based on the assumption that every layer m^2 is coupled to another layer with 5 stands.
            var standPieces = Mathf.RoundToInt(basicLayerTotalLengthMm / 5000f);       // Converting m^2 to mm^2
            var standBomNameLabel = MainProgram.MainParameters.defaultStandType.ToString();
            
            var standBomNameLabelBuilder = new StringBuilder(standBomNameLabel);
            standBomNameLabelBuilder[^2] = ',';
            standBomNameLabel = standBomNameLabelBuilder.ToString();
            standBomNameLabel = standBomNameLabel.Replace('_', ' ');
            AddBomRow(standPieces, _pcsSuffix, $"{standBomNameLabel}", "");

            // Stopper
            // To determine the total number of stoppers, multiply the total wall bricks area by 5.
            // This is based on the assumption that every m^2 of wall will be completed with 5 stoppers.
            var stopperPieces = Mathf.RoundToInt(allWallsTotalSurfaceAreaWithoutCutoutsInMm * 0.000005f);       // Converting m^2 to mm^2
            AddBomRow(stopperPieces, _pcsSuffix, _localizationData.stopper, "");
            
            // Joint Filler
            // To determine the total number of joint fillers, multiply the total reference fields area by 5.
            // This is based on the assumption that every m^2 of wall will be completed with 5 joint fillers.
            var jointFillerPieces = Mathf.RoundToInt(allWallsTotalSurfaceAreaWithoutCutoutsInMm * 0.000005f);       // Converting m^2 to mm^2
            AddBomRow(jointFillerPieces, _pcsSuffix, _localizationData.jointFiller, "");
        }
        
        private static List<BrickData[]> GroupCutBricksByLength(IEnumerable<BrickData> allCutBricks)
        {
            // Group cut bricks by length
            var groupedBricks = allCutBricks
                .GroupBy(brick => (int)brick.LengthMm)
                .Select(group => group.ToArray())
                .ToList();
            return groupedBricks;
        }
        
        private static List<UnityRectCutout[]> GroupRectCutoutsByLength(IEnumerable<UnityRectCutout> allCutouts)
        {
            // Group cutouts by rounded horizontal size
            var groupedCutouts = allCutouts
                .GroupBy(c => (int)c.Data.userReqSizeMm.x)
                .Select(group => group.ToArray())
                .ToList();
            return groupedCutouts;
        }

        private void AddBomRow(int qty, string unit, string desc, string remark)
        {
            var newRow = new BomRow
            {
                quantity = qty,
                unit = unit,
                description = desc,
                remark = remark
            };
            _bomData.Add(newRow);
            CreateRowUI(newRow);
        }
    
        // private void CreateEmptyRowUI()
        // {
        //     // Create row container
        //     var rowElement = new VisualElement
        //     {
        //         name = "BOMRow",
        //         style =
        //         {
        //             marginLeft = 5,
        //             flexDirection = FlexDirection.Row,
        //             height = 30
        //         }
        //     };
        //
        //     // Add row to BOM container
        //     _bomScrollContent.Add(rowElement);
        // }

        private void CreateRowUI(BomRow data)
        {
            // Create row container
            var rowElement = new VisualElement
            {
                name = "BOMRow",
                style =
                {
                    marginLeft = 5,
                    flexDirection = FlexDirection.Row,
                    height = 20
                }
            };

            // Create and setup quantity label
            var qtyLabel = CreateLabel(data.quantity.ToString(), 0);
        
            // Create and setup unit label
            var unitLabel = CreateLabel(data.unit, 50);
        
            // Create and setup description label
            var descLabel = CreateLabel(data.description, 107);
        
            // Create and setup remark label
            var remarkLabel = CreateLabel(data.remark, 210);

            // Add all elements to row
            rowElement.Add(qtyLabel);
            rowElement.Add(unitLabel);
            rowElement.Add(descLabel);
            rowElement.Add(remarkLabel);

            // Add row to BOM container
            _bomScrollContent.Add(rowElement);
        }

        private static Label CreateLabel(string text, float leftPosition)
        {
            var label = new Label(text)
            {
                style =
                {
                    position = Position.Absolute,
                    left = leftPosition,
                    unityTextAlign = TextAnchor.MiddleLeft
                }
            };
            return label;
        }

        private void ClearBomRows()
        {
            // Get all child elements except the header
            var rowsToRemove = _bomScrollContent.Children()
                .Where(element => element.name == "BOMRow")
                .ToList();

            // Remove each row
            foreach (var row in rowsToRemove)
            {
                _bomScrollContent.Remove(row);
            }

            // Clear the data list
            _bomData.Clear();
        }
    
        private void ExportBom()
        {
            try
            {
                var content = new StringBuilder();
                content.AppendLine(_localizationData.bomBillOfMaterials);
                content.AppendLine("----------------------");
                content.AppendLine($"{_localizationData.qty}" +
                                   $"\t\t{_localizationData.unit}" +
                                   $"\t\t{_localizationData.description}" +
                                   $"\t\t\t{_localizationData.remark}");
        
                foreach (var row in _bomData)
                    content.AppendLine($"{row.quantity}\t\t\t{row.unit}\t\t\t{row.description}\t\t{row.remark}");

                var path = StandaloneFileBrowser.StandaloneFileBrowser.SaveFilePanel(
                    _localizationData.exportBom,
                    "",
                    $"{_localizationData.bom}.txt",
                    "txt");

                if (!string.IsNullOrEmpty(path))
                {
                    File.WriteAllText(path, content.ToString());
                    Debug.Log($"BOM exported to: {path}");
                    ShowBomExportStatusDialog(true);
                }
                else
                    ShowBomExportStatusDialog(false);
            }
            catch (Exception e)
            {
                ShowBomExportStatusDialog(false);
                Debug.LogError($"BOM Export failed: {e.Message}");
            }
        }

        private void ShowBomExportStatusDialog(bool isSuccess)
        {
            User32.MessageBox(
                isSuccess ? _localizationData.bomExportedSuccessfullyDialogMessage
                    : _localizationData.bomExportFailedDialogMessage,
                _localizationData.exportBom,
                isSuccess ? User32.MessageBoxType.OK : User32.MessageBoxType.WARNING
            );
        }
    }
}