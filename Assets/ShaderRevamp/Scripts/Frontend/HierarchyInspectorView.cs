using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ShaderRevamp.Scripts.Frontend.SideView;
using ShaderRevamp.Scripts.Frontend.Utilities;
using ShaderRevamp.Scripts.Localization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;
using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts.Frontend
{
    public static class ClickUtil
    {
        public static void Click(this VisualElement element)
        {
            // For RegisterCallback<ClickEvent>
            using var mouseDownEvent = MouseDownEvent.GetPooled();
            mouseDownEvent.target = element;
            element.panel.visualTree.SendEvent(mouseDownEvent);
        }
    }
    
    /// <summary>
    /// Primary manager class for the runtime Hierarchy and Inspector panels to handle object listing, rendering, and interactions.
    /// Handles selection and navigation over listed items and parameters using keyboard shift, arrow, enter keys, mouse hovering or clicks.
    /// Also handles adding/removing inspector views based on what's selected in Hierarchy, deletion of features from the design.
    /// </summary>
    public class HierarchyInspectorView : MonoBehaviour
    {
        private static HierarchyInspectorView _instance;

        [SerializeField] private UIDocument doc;

        [SerializeField] private Color actionButtonColor =
            new(0.27450980392156865f, 0.3764705882352941f, 0.48627450980392156f);

        [SerializeField] private Color hierarchyItemBackground = new(0.27f, 0.27f, 0.27f);
        
        private SideView.SideView _sideView;
    
        private VisualElement _root;
        private VisualElement _hierarchyContainer;
        private ScrollView _inspectorScrollView;
        private GameObject _selectedObject;
    
        private readonly Dictionary<GameObject, VisualElement> _hierarchyItems = new();
    
        private readonly HashSet<GameObject> _selectedObjects = new();
    
        private GameObject _lastSelectedObject; // To track shift selection ranges

        private readonly HashSet<string> _expandedItems = new();

        // Track both wall segments and their relevant children
        private readonly Dictionary<GameObject, HashSet<GameObject>> _wallsHierarchy = new();

        public static readonly UnityEvent OnSelectObject = new();

        public delegate void WallHoverCallback(int wallIndex);
        public WallHoverCallback OnWallHover;
    
        public delegate void WallHoverExitCallback();
        public WallHoverExitCallback OnWallHoverExit;
    
        public delegate void CutoutHoverCallback(UnityRectCutout rectCutout);
        public CutoutHoverCallback OnRectCutoutHoverEnter;
    
        public delegate void CutoutHoverExitCallback(UnityRectCutout rectCutout);
        public CutoutHoverExitCallback OnRectCutoutHoverExit;
        
        public delegate void MotionJointHoverCallback(UnityMotionJoint motionJoint);
        public MotionJointHoverCallback OnMotionJointHoverEnter;
    
        public delegate void MotionJointHoverExitCallback(UnityMotionJoint motionJoint);
        public MotionJointHoverExitCallback OnMotionJointHoverExit;
        
        public delegate void RefGridLineHoverCallback(UnityReferenceGridLine referenceGridLine);
        public RefGridLineHoverCallback OnRefGridLineHoverEnter;
    
        public delegate void RefGridLineHoverExitCallback(UnityReferenceGridLine referenceGridLine);
        public RefGridLineHoverExitCallback OnRefGridLineHoverExit;
    
        private BrickWallFacadeManager _wallFacadeManager;
        private InterfaceManager _interfaceManager;
        
        private LocalizationData _localizationData;
        
        private bool _isShiftPressed;
        private bool _isControlPressed;
    
        // Add field to track if we're clicking empty space
#pragma warning disable CS0414 // Field is assigned but its value is never used
        private bool _isHierarchyActive;
#pragma warning restore CS0414 // Field is assigned but its value is never used
        private bool _clickedEmptySpace;

        public static bool IsHoveringHierarchy { get; private set; }
        public static bool IsHoveringInspector { get; private set; }
        public static bool IsHoveringRibbon { get; private set; }
        public static bool IsHoveringBom { get; private set; }

        private void Awake()
        {
            _instance = this;

            _sideView = GetComponent<SideView.SideView>();
        }

        private void Start()
        {
            _wallFacadeManager = BrickWallFacadeManager.Instance;
            _interfaceManager = InterfaceManager.Instance;
            
            _root = doc.rootVisualElement;
            _localizationData = LocalizationManager.LocalizationData;
        
            SetupHierarchyView();
            SetupInspectorView();
            RefreshHierarchy();

            // Register for input events when UIInput is ready
            if (UIInput.IsReady)
                RegisterInputHandlers();
            else
                UIInput.UIInputReady += (_, _) => RegisterInputHandlers();
        }

        private void OnDestroy()
        {
            // Clean up input action registrations
            if (UIInput.InputActions != null)
            {
                var removeAction = UIInput.InputActions.FindAction("Remove");
                if (removeAction != null)
                {
                    removeAction.performed -= _ => HandleDeletion();
                    removeAction.Disable();
                }

                var navigateAction = UIInput.InputActions.FindAction("Navigate");
                navigateAction?.Disable();
            }
        }

        private void RegisterInputHandlers()
        {
            // Register shift and control handlers
            UIInput.InputActions["Shift"].performed += _ => _isShiftPressed = true;
            UIInput.InputActions["Shift"].canceled += _ => _isShiftPressed = false;
        
            UIInput.InputActions["Control"].performed += _ => _isControlPressed = true;
            UIInput.InputActions["Control"].canceled += _ => _isControlPressed = false;

            // Register for Remove (Delete) action
            UIInput.InputActions["Remove"].Enable();
            UIInput.InputActions["Remove"].performed += _ => 
            {
                if (_selectedObjects.Count > 0)
                    HandleDeletion();
            };

            // Register for navigation actions
            UIInput.InputActions["Navigate"].Enable();
            UIInput.InputActions["Navigate"].performed += ctx =>
            {
                var value = ctx.ReadValue<Vector2>();

                switch (value.y)
                {
                    case > 0:
                        HandleVerticalNavigation(-1);  // Up
                        break;
                    case < 0:
                        HandleVerticalNavigation(1);   // Down
                        break;
                    default:
                    {
                        switch (value.x)
                        {
                            case < 0:
                                HandleHorizontalNavigation(false);  // Left
                                break;
                            case > 0:
                                HandleHorizontalNavigation(true);   // Right
                                break;
                        }

                        break;
                    }
                }
            };
        }
    
        private void HandleVerticalNavigation(int direction)
        {
            if (ProjectSettingsView.IsVisible)
                return;
        
            if (_selectedObjects.Count == 0) return;

            var allVisibleItems = GetVisibleHierarchyItems();
            if (allVisibleItems.Count == 0) return;

            var lastSelected = _lastSelectedObject ?? _selectedObjects.Last();
            var currentIndex = allVisibleItems.FindIndex(item => item == lastSelected);
    
            if (currentIndex == -1) return;

            var targetIndex = currentIndex + direction;
            if (targetIndex >= 0 && targetIndex < allVisibleItems.Count)
            {
                var targetObject = allVisibleItems[targetIndex];
        
                if (_isShiftPressed)
                {
                    if (_selectedObjects.Contains(targetObject))
                        _selectedObjects.Remove(lastSelected);
                    else
                        _selectedObjects.Add(targetObject);
                }
                else
                {
                    _selectedObjects.Clear();
                    _selectedObjects.Add(targetObject);
                }

                _lastSelectedObject = targetObject;

                UpdateSelectionVisuals();
                RefreshInspector();
            }
        }

        private void HandleHorizontalNavigation(bool expand)
        {
            if (ProjectSettingsView.IsVisible)
                return;
        
            if (_selectedObjects.Count != 1) return;
    
            var selected = _selectedObjects.First();
            if (!selected.name.StartsWith(_localizationData.wallSegment)) return;

            var hierarchyItem = _hierarchyItems[selected];
            var childContainer = hierarchyItem.Q<VisualElement>($"hierarchy-children-{selected.GetInstanceID()}");
    
            if (childContainer != null)
            {
                var foldout = hierarchyItem.Q<VisualElement>().Children().First().Q<Label>();
                if (expand && childContainer.style.display != DisplayStyle.Flex)
                {
                    childContainer.style.display = DisplayStyle.Flex;
                    foldout.text = "▼";
                    _expandedItems.Add(selected.name);
                }
                else if (!expand && childContainer.style.display == DisplayStyle.Flex)
                {
                    childContainer.style.display = DisplayStyle.None;
                    foldout.text = "►";
                    _expandedItems.Remove(selected.name);
                }
            }
        }

        private List<GameObject> GetVisibleHierarchyItems()
        {
            var visibleItems = new List<GameObject>();
    
            foreach (var wallSegment in _wallsHierarchy.Keys)
            {
                visibleItems.Add(wallSegment);
        
                if (_expandedItems.Contains(wallSegment.name))
                    visibleItems.AddRange(_wallsHierarchy[wallSegment]);
            }
    
            return visibleItems;
        }

        private void HandleDeletion()
        {
            if (ProjectSettingsView.IsVisible)
                return;
        
            if (_selectedObjects.Count == 0) return;
        
            var wallSegmentsToDelete = new List<UnityWallFacade>();
            var rectCutOutsToDelete = new List<UnityRectCutout>();
            var pitchCutoutsToDelete = new List<UnityPitchCutout>();
            var motionJointsToDelete = new List<UnityMotionJoint>();
            var refGridLinesToDelete = new List<UnityReferenceGridLine>();

            foreach (var obj in _selectedObjects)
            {
                if (obj.name.StartsWith(_localizationData.wallSegment))
                {
                    var unityWallSegment = obj.GetComponent<UnityWallFacade>();
                    if (unityWallSegment != null)
                        wallSegmentsToDelete.Add(unityWallSegment);
                }
                else if (obj.name.StartsWith(_localizationData.rectCutout))
                {
                    var unityCutout = obj.GetComponent<UnityRectCutout>();
                    if (unityCutout != null)
                        rectCutOutsToDelete.Add(unityCutout);
                }
                else if (obj.name.StartsWith(_localizationData.motionJoint))
                {
                    var unityMotionJoint = obj.GetComponent<UnityMotionJoint>();
                    if (unityMotionJoint != null)
                        motionJointsToDelete.Add(unityMotionJoint);
                }
                else if (obj.name.StartsWith(_localizationData.pitchCutout))
                {
                    var unityPitchCutout = obj.GetComponent<UnityPitchCutout>();
                    if (unityPitchCutout != null)
                        pitchCutoutsToDelete.Add(unityPitchCutout);
                }
                else if (obj.name.StartsWith(_localizationData.referenceGridLine))
                {
                    var unityRefGridLine = obj.GetComponent<UnityReferenceGridLine>();
                    if (unityRefGridLine != null)
                        refGridLinesToDelete.Add(unityRefGridLine);
                }
            }

            MainProgram.DeleteWallSegmentElements(wallSegmentsToDelete, rectCutOutsToDelete,
                pitchCutoutsToDelete, motionJointsToDelete, refGridLinesToDelete);
        
            _selectedObjects.Clear();
            _lastSelectedObject = null;
        
            RefreshInspector();
        }

        private void UpdateSelectionVisuals()
        {
            foreach (var kvp in _hierarchyItems)
            {
                if (kvp.Value == null)
                    continue;
                    
                if (_selectedObjects.Contains(kvp.Key))
                {
                    kvp.Value.style.backgroundColor = new Color(0.17f, 0.36f, 0.53f);
                    kvp.Value.AddToClassList("selected");
                }
                else
                {
                    kvp.Value.style.backgroundColor = Color.clear;
                    kvp.Value.RemoveFromClassList("selected");
                }
            }
        }

        internal void UpdateHierarchyViewAndRefresh() => StartCoroutine(UpdateHierarchyViewAndRefreshCoroutine());
        
        private IEnumerator UpdateHierarchyViewAndRefreshCoroutine()
        {
            yield return new WaitForSeconds(0.01f);
            
            UpdateHierarchyView();
            RefreshHierarchy();
        }
    
        // Only check for new/deleted objects without refreshing the UI
        private void UpdateHierarchyView()
        {
            var currentWalls = _wallFacadeManager.Walls;
            var needsRefresh = false;

            // Check each current wall segment
            if (currentWalls != null)
            {
                foreach (var wall in currentWalls)
                {
                    if (!_wallsHierarchy.ContainsKey(wall.gameObject))
                    {
                        needsRefresh = true;
                        break;
                    }

                    // Get all current children
                    var currentChildren = new HashSet<GameObject>();
                    foreach (Transform child in wall.transform)
                    {
                        if (child.name.StartsWith(_localizationData.motionJoint)
                            || child.name.StartsWith(_localizationData.pitchCutout)
                            || child.name.StartsWith(_localizationData.rectCutout)
                            || child.name.StartsWith(_localizationData.referenceGridLine))
                        {
                            currentChildren.Add(child.gameObject);
                        }
                    }

                    var trackedChildren = _wallsHierarchy[wall.gameObject];
        
                    // Check if children count changed
                    if (currentChildren.Count != trackedChildren.Count)
                    {
                        needsRefresh = true;
                        break;
                    }

                    // Check if children themselves changed
                    foreach (var child in currentChildren)
                    {
                        if (!trackedChildren.Contains(child))
                        {
                            needsRefresh = true;
                            break;
                        }
                    }

                    if (needsRefresh) break;
                }
                
                // Check if any tracked walls were deleted
                if (!needsRefresh)
                {
                    foreach (var trackedWalls in _wallsHierarchy.Keys.ToList())
                    {
                        if (trackedWalls == null || currentWalls.All(ws => ws.gameObject != trackedWalls))
                        {
                            needsRefresh = true;
                            break;
                        }
                    }
                }
            }

            if (needsRefresh)
                RefreshHierarchy();
        }
    
        private HashSet<GameObject> GetRelevantChildren(GameObject wallSegment)
        {
            var children = new HashSet<GameObject>();
    
            foreach (Transform child in wallSegment.transform)
            {
                if (ShouldShowObject(child.gameObject))
                    children.Add(child.gameObject);
            }
    
            return children;
        }

        private VisualElement CreateHierarchyItem(GameObject go, int depth)
        {
            var item = new VisualElement();
        
            item.RegisterCallback<MouseEnterEvent>(_ => {
                item.style.backgroundColor = hierarchyItemBackground;
            
                if (go != null && go.name.StartsWith(_localizationData.wallSegment))
                {
                    if (int.TryParse(go.name.Replace($"{_localizationData.wallSegment} ", ""), out var wallIndex))
                        OnWallHover?.Invoke(wallIndex - 1);
                }
            
                if (go != null && go.name.StartsWith(_localizationData.rectCutout))
                {
                    var cutoutComponent = go.GetComponent<UnityRectCutout>();
                    OnRectCutoutHoverEnter?.Invoke(cutoutComponent);
                }
                
                if (go != null && go.name.StartsWith(_localizationData.motionJoint))
                {
                    var motionJointComponent = go.GetComponent<UnityMotionJoint>();
                    OnMotionJointHoverEnter?.Invoke(motionJointComponent);
                }
                
                if (go != null && go.name.StartsWith(_localizationData.referenceGridLine))
                {
                    var referenceGridLineComponent = go.GetComponent<UnityReferenceGridLine>();
                    OnRefGridLineHoverEnter?.Invoke(referenceGridLineComponent);
                }
            });
        
            item.RegisterCallback<MouseLeaveEvent>(_ => 
            {
                if (!item.ClassListContains("selected"))
                    item.style.backgroundColor = Color.clear;
            
                if (go != null && go.name.StartsWith(_localizationData.wallSegment))
                    OnWallHoverExit?.Invoke();

                if (go != null && go.name.StartsWith(_localizationData.rectCutout))
                {
                    var cutoutComponent = go.GetComponent<UnityRectCutout>();
                    OnRectCutoutHoverExit?.Invoke(cutoutComponent);
                }
                
                if (go != null && go.name.StartsWith(_localizationData.motionJoint))
                {
                    var motionJointComponent = go.GetComponent<UnityMotionJoint>();
                    OnMotionJointHoverExit?.Invoke(motionJointComponent);
                }
                
                if (go != null && go.name.StartsWith(_localizationData.referenceGridLine))
                {
                    var referenceGridLineComponent = go.GetComponent<UnityReferenceGridLine>();
                    OnRefGridLineHoverExit?.Invoke(referenceGridLineComponent);
                }
            });
    
            var row = new VisualElement
            {
                style =
                {
                    flexDirection = FlexDirection.Row,
                    height = 20,
                    paddingLeft = depth * 15,
                    alignItems = Align.Center
                }
            };

            if (go != null && go.transform.childCount > 0 && ShouldShowChildren(go))
            {
                var foldout = new Label("►") 
                { 
                    style = 
                    {
                        width = 15, 
                        fontSize = 10,
                        unityTextAlign = TextAnchor.MiddleCenter,
                        color = new Color(0.5f, 0.5f, 0.5f)
                    }
                };
            
                var childContainer = new VisualElement 
                { 
                    name = $"hierarchy-children-{go.GetInstanceID()}"
                };
                item.Add(row);
                item.Add(childContainer);
            
                foldout.RegisterCallback<ClickEvent>(evt => 
                {
                    evt.StopPropagation();
                    var specificChildContainer = item.Q<VisualElement>($"hierarchy-children-{go.GetInstanceID()}");
                    if (specificChildContainer != null)
                    {
                        bool isExpanded = specificChildContainer.style.display == DisplayStyle.Flex;
                        specificChildContainer.style.display = isExpanded ? DisplayStyle.None : DisplayStyle.Flex;
                        foldout.text = isExpanded ? "►" : "▼";
                    
                        if (isExpanded)
                            _expandedItems.Remove(go.name);
                        else
                            _expandedItems.Add(go.name);
                    }
                });
                row.Add(foldout);
            }
            else
            {
                var spacer = new VisualElement { style = { width = 20 } };
                row.Add(spacer);
                item.Add(row);
            }
        
            var nameInHierarchy = go.name;
        
            if (go != null && go.name.StartsWith(_localizationData.rectCutout))
            {
                var indexOfCutout = MainProgram.GetRectCutoutIndexFromWallSegment(go.GetComponent<UnityRectCutout>());
            
                if (indexOfCutout == -1)
                    return null;
            
                nameInHierarchy = $"{_localizationData.rectCutout} {indexOfCutout + 1}";
            }
            else if (go != null && go.name.StartsWith(_localizationData.pitchCutout))
            {
                var directionOfPitchCutout = go.GetComponent<UnityPitchCutout>().Data.isLeftSideDirection ? ": Left": ": Right";
                nameInHierarchy = $"{_localizationData.pitchCutout} {directionOfPitchCutout}";
            }
            else if (go != null && go.name.StartsWith(_localizationData.motionJoint))
            {
                var indexOfMotionJoint = MainProgram.GetMotionJointIndexFromWallSegment(go.GetComponent<UnityMotionJoint>());

                if (indexOfMotionJoint == -1)
                    return null;
            
                nameInHierarchy = $"{_localizationData.motionJoint} {indexOfMotionJoint + 1}";
            }
            else if (go != null && go.name.StartsWith(_localizationData.referenceGridLine))
            {
                var comp = go.GetComponent<UnityReferenceGridLine>();
                var index = MainProgram.GetReferenceGridLineIndexFromWallSegment(comp);

                if (index == -1)
                    return null;
            
                nameInHierarchy = (comp.Data.isHorizontal ? "H." : "V.") + $" {_localizationData.referenceGridLine} {index + 1}";
            }

            var label = new Label(nameInHierarchy) 
            { 
                style = 
                {
                    color = new Color(0.77f, 0.77f, 0.77f),
                    unityTextAlign = TextAnchor.MiddleLeft,
                    fontSize = 12
                } 
            };
            row.Add(label);
        
            row.RegisterCallback<MouseDownEvent>(evt => 
            {
                evt.StopPropagation(); // Prevent empty space click detection
            });

            // Click handler for hierarchy items
            row.RegisterCallback<ClickEvent>(evt => 
            {
                evt.StopPropagation();
                _isHierarchyActive = true;
    
                if (_isShiftPressed)
                {
                    HandleShiftSelection(go);
                }
                else if (_isControlPressed)
                {
                    if (_selectedObjects.Contains(go))
                        _selectedObjects.Remove(go);
                    else
                        _selectedObjects.Add(go);
                
                    _lastSelectedObject = go;
                }
                else
                {
                    _selectedObjects.Clear();
                    _selectedObjects.Add(go);
                    _lastSelectedObject = go;
                }
    
                UpdateSelectionVisuals();
                SelectObject(go);
            });

            return item;
        }
    
        private void HandleShiftSelection(GameObject go)
        {
            if (_lastSelectedObject != null)
            {
                var allItems = GetVisibleHierarchyItems();
                var lastIndex = allItems.FindIndex(item => item == _lastSelectedObject);
                var currentIndex = allItems.FindIndex(item => item == go);

                if (lastIndex != -1 && currentIndex != -1)
                {
                    var start = Math.Min(lastIndex, currentIndex);
                    var end = Math.Max(lastIndex, currentIndex);

                    _selectedObjects.Clear();
                    for (var i = start; i <= end; i++)
                        _selectedObjects.Add(allItems[i]);
                }
            }
            else
                _selectedObjects.Add(go);
        
            _lastSelectedObject = go;
        }

        private void AddFilteredGameObjectToHierarchy(GameObject go, VisualElement parent, int depth)
        {
            if (!ShouldShowObject(go)) return;

            var item = CreateHierarchyItem(go, depth);
            parent.Add(item);
            _hierarchyItems[go] = item;

            if (ShouldShowChildren(go))
            {
                // Get the child container we created in CreateHierarchyItem
                var childContainer = item.Q<VisualElement>($"hierarchy-children-{go.GetInstanceID()}");
            
                // Add filtered children
                foreach (Transform child in go.transform)
                {
                    if (child.name.StartsWith(_localizationData.motionJoint)
                        || child.name.StartsWith(_localizationData.pitchCutout)
                        || child.name.StartsWith(_localizationData.rectCutout)
                        || child.name.StartsWith(_localizationData.referenceGridLine))
                    {
                        AddFilteredGameObjectToHierarchy(child.gameObject, childContainer, depth + 1);
                    }
                }

                // Handle expanded state
                childContainer.style.display = _expandedItems.Contains(go.name) ? DisplayStyle.Flex : DisplayStyle.None;
        
                // Update foldout arrow if expanded
                if (_expandedItems.Contains(go.name))
                {
                    var row = item.Q<VisualElement>().Children().First();
                    if (row.Children().FirstOrDefault(x => x is Label) is Label foldout)
                        foldout.text = "▼";
                }
            }
        }

        private void RefreshHierarchy()
        {
            var previouslySelected = _selectedObject;
        
            _hierarchyContainer.Clear();
            _hierarchyItems.Clear();
            _wallsHierarchy.Clear();

            // Add header
            var headerContainer = new VisualElement();
            headerContainer.AddToClassList("hierarchy-header-container");
        
            var headerLabel = new Label("");
            // headerLabel.AddToClassList("hierarchy-header-label");
            headerContainer.Add(headerLabel);
        
            _hierarchyContainer.Add(headerContainer);

            // Get all wall segments
            var wallSegments = _wallFacadeManager.Walls
                .Select(w => w.gameObject)
                .OrderBy(go => go.name);

            foreach (var wall in wallSegments)
            {
                // Track the wall segment and its children.
                _wallsHierarchy[wall] = GetRelevantChildren(wall);
            
                // Add to hierarchy
                AddFilteredGameObjectToHierarchy(wall, _hierarchyContainer, 0);

                ReOrderWallChildElements(wall);
            }

            // Restore selection
            if (previouslySelected != null && _hierarchyItems.ContainsKey(previouslySelected))
                SelectObject(previouslySelected);
        }

        private static void ReOrderWallChildElements(GameObject wall)
        {
            // Re-order children.
            var childrenOrdered = wall.GetComponentsInChildren<Transform>().ToList();
            childrenOrdered.Sort((p1,p2) => string.Compare(p1.name, p2.name, StringComparison.OrdinalIgnoreCase));
            for (var i = 0; i < childrenOrdered.Count; i++)
                childrenOrdered[i].SetSiblingIndex(i);
        }

        private bool ShouldShowObject(GameObject obj)
        {
            if (obj.name.StartsWith(_localizationData.wallSegment))
                return true;
            
            // Check if parent is a Wall Segment and object is of correct type
            var parent = obj.transform.parent;
            if (parent != null && parent.name.StartsWith(_localizationData.wallSegment))
            {
                return obj.name.StartsWith(_localizationData.motionJoint) ||
                       obj.name.StartsWith(_localizationData.pitchCutout) ||
                       obj.name.StartsWith(_localizationData.rectCutout) ||
                       obj.name.StartsWith(_localizationData.referenceGridLine);
            }
        
            return false;
        }

        private bool ShouldShowChildren(GameObject obj)
        {
            var isWallSegment = obj.name.StartsWith(_localizationData.wallSegment);
        
            if (!isWallSegment) return false;
        
            var ws = obj.GetComponent<UnityWallFacade>();

            var childCount = 0;
        
            if (ws.UnityRectCutouts is {Count: > 0})
                childCount += ws.UnityRectCutouts.Count;
            if (ws.UnityMotionJoints is {Count: > 0})
                childCount += ws.UnityMotionJoints.Count;
            if (ws.UnityReferenceGridLinesHorizontal is {Count: > 0})
                childCount += ws.UnityReferenceGridLinesHorizontal.Count;
            if (ws.UnityReferenceGridLinesVertical is {Count: > 0})
                childCount += ws.UnityReferenceGridLinesVertical.Count;
            
            if (ws.WallData.leftPitchCutout.isPlaced)
                childCount++;
            if (ws.WallData.rightPitchCutout.isPlaced)
                childCount++;

            return childCount > 0;
        }
    
        private void SetupHierarchyView()
        {
            var hierarchyPanel = _root.Q<VisualElement>(StringConstants.HierarchyKey).Q(StringConstants.ViewportDisplayAreaKey);
        
            _hierarchyContainer = new ScrollView(ScrollViewMode.Vertical);
            // _hierarchyContainer.AddToClassList("hierarchy-container");
            hierarchyPanel.AddToClassList("hierarchy-container");
            hierarchyPanel.style.paddingTop = 7;
            hierarchyPanel.style.paddingLeft = 14;
        
            // Add click handler for empty space in hierarchy
            _hierarchyContainer.RegisterCallback<ClickEvent>(evt => 
            {
                _isHierarchyActive = true;
            
                // If clicked directly on container (empty space)
                if (evt.target == _hierarchyContainer)
                {
                    if (!_isControlPressed)
                    {
                        _selectedObjects.Clear();
                        _lastSelectedObject = null;
                        UpdateSelectionVisuals();
                        ClearInspectorGlobal();
                    }
                    evt.StopPropagation();
                }
            });
        
            hierarchyPanel.Add(_hierarchyContainer);
        }
    
        private void SetupInspectorView()
        {
            var inspectorPanel = _root.Q<VisualElement>(StringConstants.InspectorKey).Q(StringConstants.ViewportDisplayAreaKey);
            var hierarchyPanel = _root.Q<VisualElement>(StringConstants.HierarchyKey).Q(StringConstants.ViewportDisplayAreaKey);
            var ribbonPanel = _root.Q<VisualElement>(StringConstants.RibbonKey).Q(StringConstants.ViewportDisplayAreaKey);
            var bomPanel = _root.Q<VisualElement>(StringConstants.BillOfMaterialsKey);
    
            _inspectorScrollView = new ScrollView(ScrollViewMode.Vertical);
            _inspectorScrollView.AddToClassList("inspector-container");
    
            // Add hover tracking
            inspectorPanel.RegisterCallback<MouseEnterEvent>(_ => IsHoveringInspector = true);
            inspectorPanel.RegisterCallback<MouseLeaveEvent>(_ => IsHoveringInspector = false);
            
            hierarchyPanel.RegisterCallback<MouseEnterEvent>(_ => IsHoveringHierarchy = true);
            hierarchyPanel.RegisterCallback<MouseLeaveEvent>(_ => IsHoveringHierarchy = false);
            
            ribbonPanel.RegisterCallback<MouseEnterEvent>(_ => IsHoveringRibbon = true);
            ribbonPanel.RegisterCallback<MouseLeaveEvent>(_ => IsHoveringRibbon = false);
            
            bomPanel.RegisterCallback<MouseEnterEvent>(_ => IsHoveringBom = true);
            bomPanel.RegisterCallback<MouseLeaveEvent>(_ => IsHoveringBom = false);
    
            inspectorPanel.Add(_inspectorScrollView);
        }

        private void SelectObject(GameObject go)
        {
            // Update visual selection
            foreach (var item in _hierarchyItems.Values)
                item?.RemoveFromClassList("selected");
        
            if (_hierarchyItems.TryGetValue(go, out var hierarchyItem))
                hierarchyItem?.AddToClassList("selected");

            _selectedObject = go;
        
            OnSelectObject?.Invoke();
        
            RefreshInspector();
        }

        public static void ClearInspectorGlobal()
        {
            _instance._selectedObject = null;
            _instance.RefreshInspector();
        }
    
        public static void ClearInspectorEmptyGlobal()
        {
            if (_instance == null)
                return;
            
            _instance._selectedObject = null;
            _instance._selectedObjects.Clear();
            _instance._inspectorScrollView.Clear();
            _instance.RefreshInspector();
        }
    
        public static void RefreshInspectorGlobal() => _instance.RefreshInspector();

        /// <summary>
        /// Selects a UnityRectCutout in the hierarchy by its data
        /// </summary>
        /// <param name="data">The data of the rect cutout to select</param>
        public static void SelectRectCutoutByUuidGlobal(RectCutout data)
        {
            if (_instance == null) return;

            // Look through all wall segments' children tracked in _wallSegmentHierarchy
            foreach (var (parent, value) in _instance._wallsHierarchy)
            {
                foreach (var childObj in value)
                {
                    var cutoutComponent = childObj.GetComponent<UnityRectCutout>();
                    if (cutoutComponent != null && cutoutComponent.Data.Equals(data))
                    {
                        SelectObjectExternal(childObj, parent);
                        return;
                    }
                }
            }
        }
        
        /// <summary>
        /// Selects a UnityMotionJoint in the hierarchy by its data
        /// </summary>
        /// <param name="data">The data of the motion joint to select</param>
        public static void SelectMotionJointByUuidGlobal(MotionJoint data)
        {
            if (_instance == null) return;

            // Look through all wall segments' children tracked in _wallSegmentHierarchy
            foreach (var (parent, value) in _instance._wallsHierarchy)
            {
                foreach (var childObj in value)
                {
                    var motionJointComponent = childObj.GetComponent<UnityMotionJoint>();
                    if (motionJointComponent != null && motionJointComponent.Data.Equals(data))
                    {
                        SelectObjectExternal(childObj, parent);
                        return;
                    }
                }
            }
        }
        
        /// <summary>
        /// Selects a UnityReferenceGridLine in the hierarchy by its data
        /// </summary>
        /// <param name="data">The data of the motion joint to select</param>
        public static void SelectRefGridLineByUuidGlobal(ReferenceGridLine data)
        {
            if (_instance == null) return;

            // Look through all wall segments' children tracked in _wallSegmentHierarchy
            foreach (var (parent, value) in _instance._wallsHierarchy)
            {
                foreach (var childObj in value)
                {
                    var referenceGridLineComponent = childObj.GetComponent<UnityReferenceGridLine>();
                    if (referenceGridLineComponent != null && referenceGridLineComponent.Data.Equals(data))
                    {
                        SelectObjectExternal(childObj, parent);
                        return;
                    }
                }
            }
        }

        /// <summary>
        /// Selects an object in the hierarchy from its parent.
        /// </summary>
        /// <param name="childObj">The child gameObject.</param>
        /// <param name="parent">The corresponding parent gameObject.</param>
        private static void SelectObjectExternal(GameObject childObj, GameObject parent)
        {
            // Explicitly clear selection collection and add new object
            _instance._selectedObjects.Clear();
            _instance._selectedObjects.Add(childObj);
            _instance._lastSelectedObject = childObj;
                        
            // Update visual selection state in hierarchy
            _instance.UpdateSelectionVisuals();
                        
            // Then do regular selection logic
            _instance.SelectObject(childObj);
                        
            // Additionally, ensure hierarchy item is visible by expanding parent
            if (!_instance._expandedItems.Contains(parent.name))
            {
                _instance._expandedItems.Add(parent.name);
                            
                // Find and expand the hierarchy item
                if (_instance._hierarchyItems.TryGetValue(parent, out var hierarchyItem))
                {
                    var childContainer = hierarchyItem.Q<VisualElement>($"hierarchy-children-{parent.GetInstanceID()}");
                    if (childContainer != null)
                    {
                        childContainer.style.display = DisplayStyle.Flex;
                                    
                        // Update foldout arrow
                        var row = hierarchyItem.Q<VisualElement>().Children().First();
                        if (row.Children().FirstOrDefault(x => x is Label) is Label foldout)
                            foldout.text = "▼";
                    }
                }
            }
        }

        public static void AddNewObjectInspectorGlobal(InteractionMode mode)
            => _instance.StartCoroutine(AddNewObjectInspectorGlobalCoroutine(mode));
        
        private static IEnumerator AddNewObjectInspectorGlobalCoroutine(InteractionMode mode)
        {
            yield return new WaitForSeconds(0.05f);
            
            _instance._selectedObject = null;
            _instance._inspectorScrollView.Clear();

            switch (mode)
            {
                case InteractionMode.None:
                    break;
                case InteractionMode.PlaceRectangularCutout:
                    _instance.AddNewRectCutoutInspector();
                    break;
                case InteractionMode.PlacePitchCutout:
                    _instance.AddNewPitchCutoutInspector();
                    break;
                case InteractionMode.PlaceMotionJoint:
                case InteractionMode.PlaceHorizontalGridLine:
                case InteractionMode.PlaceVerticalGridLine:
                default:
                    break;
            }
        }

        private void RefreshInspector()
        {
            _inspectorScrollView.Clear();

            if (_selectedObjects.Count == 0) return;

            if (_selectedObjects.Count > 1)
            {
                var label = new Label(_localizationData.cannotEditMultipleItemsTogether);
                label.AddToClassList("inspector-header");
                _inspectorScrollView.Add(label);
                return;
            }

            var selectedObj = _selectedObjects.First();
        
            if (selectedObj == null) return;

            if (selectedObj.name.StartsWith(_localizationData.motionJoint))
            {
                var component = selectedObj.GetComponent<UnityMotionJoint>();
                if (component != null)
                    AddMotionJointInspector(component);
            }
            else if (selectedObj.name.StartsWith(_localizationData.rectCutout))
            {
                var component = selectedObj.GetComponent<UnityRectCutout>();
                if (component != null)
                    AddRectCutoutInspector(component);
            }
            else if (selectedObj.name.StartsWith(_localizationData.pitchCutout))
            {
                var component = selectedObj.GetComponent<UnityPitchCutout>();
                if (component != null)
                    AddPitchCutoutInspector(component);
            }
            else if (selectedObj.name.StartsWith(_localizationData.referenceGridLine))
            {
                var component = selectedObj.GetComponent<UnityReferenceGridLine>();
                if (component != null)
                    AddReferenceGridLineInspector(component);
            }
            else if (selectedObj.name.StartsWith(_localizationData.wallSegment))
            {
                var component = selectedObj.GetComponent<UnityWallFacade>();
                if (component != null)
                    AddWallSegmentInspector(component);
            }
        }
    
        private void AddNewRectCutoutInspector()
        {
            var container = new VisualElement();
            container.AddToClassList("inspector-container");

            AddInspectorHeading(container, _localizationData.newRectCutout);

            var content = new VisualElement();
            content.AddToClassList("inspector-content");

            // Size
            AddInspectorVector2Field(content, _localizationData.sizeMm, "W", "H",
                MainProgram.MainParameters.newRectCutoutSizeMm,
                val => MainProgram.MainParameters.newRectCutoutSizeMm = val);

            container.Add(content);
            
            AddInspectorRoundingNoteLabel(container);

            _inspectorScrollView.Add(container);
        }
        
        private void AddNewPitchCutoutInspector()
        {
            var container = new VisualElement();
            container.AddToClassList("inspector-container");

            AddInspectorHeading(container, _localizationData.newPitchCutout);

            var content = new VisualElement();
            content.AddToClassList("inspector-content");

            if (_sideView.enabled)
            {
                AddInspectorFloatField(content, _localizationData.centerOffsetMm, "X", Mathf.RoundToInt(_interfaceManager.NewPitchCutoutCenterOffsetMm), 
                    val =>
                    {
                        _interfaceManager.NewPitchCutoutCenterOffsetMm = Mathf.RoundToInt(val);
                        _wallFacadeManager.RecalculateNewPitchCutoutAngle();
                    });
            
                AddInspectorFloatField(content, _localizationData.pitchAngleDegrees, "Degrees", Mathf.RoundToInt(_interfaceManager.NewPitchCutoutDegrees), 
                    val =>
                    {
                        _interfaceManager.NewPitchCutoutDegrees = Mathf.RoundToInt(val);
                        // _wallManager.RecalculateNewPitchCutoutAngle();
                    });
            
                AddInspectorFloatField(content, _localizationData.levelHeightMm, "H", Mathf.RoundToInt(_interfaceManager.NewPitchCutoutLevelHeightMm), 
                    val =>
                    {
                        _interfaceManager.NewPitchCutoutLevelHeightMm = Mathf.RoundToInt(val);
                        _wallFacadeManager.RecalculateNewPitchCutoutAngle();
                    });
                
                container.Add(content);
            }

            _inspectorScrollView.Add(container);
        }

        private void AddInspectorRoundingNoteLabel(VisualElement container)
        {
            var roundingNoteLabel = AddInspectorLabelItem(container, _localizationData.inspectorChangesWillBeRoundedDialog);
            roundingNoteLabel.style.color = Color.gray;
            roundingNoteLabel.style.marginLeft = 12;
            roundingNoteLabel.style.whiteSpace = WhiteSpace.PreWrap;
        }

        private void AddRectCutoutInspector(UnityRectCutout component)
        {
            var container = new VisualElement();
            container.AddToClassList("inspector-container");

            var indexOfCutout = MainProgram.GetRectCutoutIndexFromWallSegment(component);
            AddInspectorHeading(container, $"{_localizationData.rectCutout} {indexOfCutout + 1}");

            var content = new VisualElement();
            content.AddToClassList("inspector-content");
            
            // Store initial displayed values to detect what changed
            var displayedPosition = component.Data.finalBottomRightPosMm;
            var displayedSize = component.Data.finalClampedSizeMm;

            // Origin Position - display final, but update only changed axis
            AddInspectorVector2Field(content, _localizationData.originPositionMm,  "X", "Y",
                displayedPosition,
                val =>
                {
                    var newData = component.Data;
                    var currentRequested = newData.userReqBottomRightPosMm;
            
                    // Only update the axis that actually changed
                    if (!MainProgram.IsFloatApproximatelyEqualTo(val.x, displayedPosition.x))
                        currentRequested.x = Mathf.RoundToInt(val.x);
            
                    if (!MainProgram.IsFloatApproximatelyEqualTo(val.y, displayedPosition.y))
                        currentRequested.y = Mathf.RoundToInt(val.y);
            
                    newData.userReqBottomRightPosMm = currentRequested;
                    component.SetData(newData);
                });

            // Size - display final clamped, but update only changed axis
            AddInspectorVector2Field(content, _localizationData.sizeMm, "W", "H",
                displayedSize,
                val =>
                {
                    var newData = component.Data;
                    var currentRequested = newData.userReqSizeMm;
            
                    // Only update the axis that actually changed
                    if (!MainProgram.IsFloatApproximatelyEqualTo(val.x, displayedSize.x))
                        currentRequested.x = Mathf.RoundToInt(val.x);
            
                    if (!MainProgram.IsFloatApproximatelyEqualTo(val.y, displayedSize.y))
                        currentRequested.y = Mathf.RoundToInt(val.y);
            
                    newData.userReqSizeMm = currentRequested;
                    component.SetData(newData);
                });
            
            // Lintel Type
            AddInspectorEnumField(
                _localizationData.lintelType, 
                component.Data.lintelType, 
                content, 
                LintelType.None, 
                newValue =>
                {
                    var data = component.Data;
                    data.lintelType = newValue;
                    component.SetData(data);
                });

            container.Add(content);
            
            if (_sideView.enabled)
            {
                AddInspectorRoundingNoteLabel(container);
                
                var applyButton = AddInspectorApplyButton(component.UpdateComponent);
                container.Add(applyButton);
            }
            else
            {
                var label = AddInspectorLabelItem(container, _localizationData.topViewApplyButtonDialog, true);
                label.style.marginLeft = 12;
                label.style.whiteSpace = WhiteSpace.PreWrap;
            }

            _inspectorScrollView.Add(container);
        }
        
        private void AddPitchCutoutInspector(UnityPitchCutout component)
        {
            var container = new VisualElement();
            container.AddToClassList("inspector-container");

            AddInspectorHeading(container, $"{CultureInfo.CurrentCulture.TextInfo.ToTitleCase(component.Data.isLeftSideDirection ? _localizationData.left : _localizationData.right)}" +
                                           $" {_localizationData.pitchCutout}");

            var content = new VisualElement();
            content.AddToClassList("inspector-content");
            
            // Pitch cutout data
            AddInspectorEnumField(
                _localizationData.direction, 
                component.Data.isLeftSideDirection ? PitchCutoutDirection.Left : PitchCutoutDirection.Right, 
                content,
                PitchCutoutDirection.Left, 
                newValue =>
                {
                    var newData = component.Data;
                    newData.isLeftSideDirection = newValue == PitchCutoutDirection.Left;
                    component.SetData(newData);
                });

            AddInspectorFloatField(content, _localizationData.centerOffsetMm, "X", Mathf.RoundToInt(component.Data.centerOffsetMm), 
                val =>
                {
                    var newData = component.Data;
                    newData.centerOffsetMm = Mathf.RoundToInt(val);
                    component.SetData(newData);
                });
            
            AddInspectorFloatField(content, _localizationData.pitchAngleDegrees, "Degrees", Mathf.RoundToInt(component.Data.pitchDegree), 
                val =>
                {
                    var newData = component.Data;
                    newData.pitchDegree = Mathf.RoundToInt(val);
                    component.SetData(newData);
                });
            
            AddInspectorFloatField(content, _localizationData.levelHeightMm, "Y", Mathf.RoundToInt(component.Data.levelHeightMm), 
                val =>
                {
                    var newData = component.Data;
                    newData.levelHeightMm = Mathf.RoundToInt(val);
                    component.SetData(newData);
                });
                
            container.Add(content);
            
            if (_sideView.enabled)
            {
                AddInspectorRoundingNoteLabel(container);
                
                var applyButton = AddInspectorApplyButton(component.UpdateComponent);
                container.Add(applyButton);
            }
            else
            {
                var label = AddInspectorLabelItem(container, _localizationData.topViewApplyButtonDialog, true);
                label.style.marginLeft = 12;
                label.style.whiteSpace = WhiteSpace.PreWrap;
            }

            _inspectorScrollView.Add(container);
        }
        
        private void AddMotionJointInspector(UnityMotionJoint component)
        {
            var container = new VisualElement();
            container.AddToClassList("inspector-container");

            var indexOfMotionJoint = MainProgram.GetMotionJointIndexFromWallSegment(component);
            AddInspectorHeading(container, $"{_localizationData.motionJoint} {indexOfMotionJoint + 1}");

            var content = new VisualElement();
            content.AddToClassList("inspector-content");

            AddInspectorFloatField(content, _localizationData.positionMm, "X", Mathf.RoundToInt(component.Data.xPositionMm), 
                val =>
                {
                    var newData = component.Data;
                    newData.xPositionMm = Mathf.RoundToInt(val);
                    component.SetData(newData);
                    // component.UpdateComponentPreview();
                });

            container.Add(content);

            if (_sideView.enabled)
            {
                AddInspectorRoundingNoteLabel(container);
                
                var applyButton = AddInspectorApplyButton(component.UpdateComponent);
                container.Add(applyButton);
            }
            else
            {
                var label = AddInspectorLabelItem(container, _localizationData.topViewApplyButtonDialog, true);
                label.style.marginLeft = 12;
                label.style.whiteSpace = WhiteSpace.PreWrap;
            }

            _inspectorScrollView.Add(container);
        }
        
        private void AddReferenceGridLineInspector(UnityReferenceGridLine component)
        {
            var container = new VisualElement();
            container.AddToClassList("inspector-container");

            AddInspectorHeading(container, component.gameObject.name);

            var content = new VisualElement();
            content.AddToClassList("inspector-content");

            AddInspectorFloatField(content, _localizationData.positionMm, component.Data.isHorizontal ? "Y" : "X",
                component.Data.isHorizontal ? Mathf.RoundToInt(component.Data.positionMm.y) : Mathf.RoundToInt(component.Data.positionMm.x), 
                val =>
                {
                    var curData = component.Data;
                    
                    if (component.Data.isHorizontal) curData.positionMm.y = Mathf.RoundToInt(val);
                    else curData.positionMm.x = Mathf.RoundToInt(val);
                    
                    component.SetData(curData);
                });
                
            container.Add(content);
            
            if (_sideView.enabled)
            {
                AddInspectorRoundingNoteLabel(container);
                
                var applyButton = AddInspectorApplyButton(component.UpdateComponent);
                container.Add(applyButton);
            }
            else
            {
                var label = AddInspectorLabelItem(container, _localizationData.topViewApplyButtonDialog, true);
                label.style.marginLeft = 12;
                label.style.whiteSpace = WhiteSpace.PreWrap;
            }

            _inspectorScrollView.Add(container);
        }

        private void AddWallSegmentInspector(UnityWallFacade component)
        {
            var container = new VisualElement();
            container.AddToClassList("inspector-container");

            AddInspectorHeading(container, BrickWallFacadeManager.GetWallHierarchyName(component.WallData));

            var content = new VisualElement();
            content.AddToClassList("inspector-content");

            // Commented code is for editable fields.
            // Length
            var lengthField = new FloatField(_localizationData.lengthMm) { value = Mathf.RoundToInt(component.WallData.lengthMm) };
            lengthField.RegisterValueChangedCallback(evt => component.ToChangeToLengthMm = Mathf.RoundToInt(evt.newValue));
            content.Add(lengthField);
            
            // Direction
            var directionField = new EnumField(_localizationData.direction, Direction.North) { value = component.WallData.floorPlanWallDirection };
            directionField.SetEnabled(false);
            // directionField.RegisterValueChangedCallback(evt => component.WallData.floorPlanWallDirection = (Direction)evt.newValue);
            content.Add(directionField);
            
            container.Add(content);
            
            // if (_sideView.enabled)
            // {
            AddInspectorRoundingNoteLabel(container);
            
            var applyButton = AddInspectorApplyButton(component.UpdateComponent);
            container.Add(applyButton);
            // }
            // else
            // {
            //     var label = AddInspectorLabelItem(container, _localizationData.topViewApplyButtonDialog, true);
            //     label.style.marginLeft = 12;
            //     label.style.whiteSpace = WhiteSpace.PreWrap;
            // }

            _inspectorScrollView.Add(container);
        }
        
        /// <summary>
        /// Either spawns an Apply button if in side view, or shows a label if in top view.
        /// </summary>
        /// <param name="onApply"></param>
        /// <returns></returns>
        private Button AddInspectorApplyButton(Action onApply)
        {
            var button = new Button(onApply)
            {
                text = _localizationData.apply,
                name = "InspectorApplyButton"
            };
            button.AddToClassList("apply-button");
            button.style.backgroundColor = new StyleColor(actionButtonColor);
            button.style.height = 20;
            button.style.fontSize = 11;
            button.style.marginLeft = 8;
            button.style.marginRight = button.style.marginTop = 5;
            return button;
        }

        private static void AddInspectorHeading(VisualElement container, string heading)
        {
            var header = new Label(heading);
            header.AddToClassList("inspector-header");
            header.style.unityFontStyleAndWeight = FontStyle.Bold;
            header.style.paddingLeft = 5;
            container.Add(header);
        }
        
        private static Label AddInspectorLabelItem(VisualElement container, string label, bool isBold = false)
        {
            var labelElement = new Label(label);
            labelElement.AddToClassList("field-label");
            
            if (isBold)
                labelElement.style.unityFontStyleAndWeight = FontStyle.Bold;
        
            container.Add(labelElement);

            return labelElement;
        }
        
        private static VisualElement CreateInspectorFieldContainer()
        {
            var fieldContainer = new VisualElement {style =
                {
                    alignItems = Align.Center,
                    height = 25,
                    flexDirection = FlexDirection.Row,
                    paddingLeft = 10
                }
            };
            fieldContainer.AddToClassList("field-container");
            return fieldContainer;
        }
        
        private void AddInspectorFloatField(VisualElement container, string label, string valueLabel, float value, 
            Action<float> onValueChanged = null, bool isReadOnly = false)
        {
            var fieldContainer = CreateInspectorFieldContainer();
            
            var labelElement = new Label(label) {style = {width = 173}};
            labelElement.AddToClassList("field-label");
            labelElement.style.overflow = Overflow.Visible;
            
            var field = VectorFieldCustomizer.CreateCustomizedFloatField(_root, label, valueLabel, value, 25);
            field.style.width = new StyleLength(Length.Percent(100));
            field.style.maxWidth = 100;
            field.style.height = new StyleLength(Length.Percent(100));
            field.style.alignItems = Align.Center;
            field.style.height = 21;
            field.style.marginRight = 5;
            
            if (isReadOnly) field.SetEnabled(false);
        
            if (onValueChanged != null)
                field.RegisterValueChangedCallback(evt => onValueChanged(evt.newValue));
            
            fieldContainer.Add(labelElement);
            fieldContainer.Add(field);
        
            container.Add(fieldContainer);
        }
        
        private void AddInspectorVector2Field(VisualElement container, string label, string xLabel, string yLabel,
            Vector2 value, Action<Vector2> onValueChanged)
        {
            var fieldContainer = CreateInspectorFieldContainer();

            var field = VectorFieldCustomizer.CreateCustomizedVector2Field(_root, label, xLabel, yLabel, value, 25);
            field.style.width = new StyleLength(Length.Percent(100));
            field.style.height = new StyleLength(Length.Percent(100));
            field.style.alignItems = Align.Center;
            field.style.height = 21;
            field.style.marginRight = 5;
    
            if (onValueChanged != null)
                field.RegisterValueChangedCallback(evt => onValueChanged(evt.newValue));

            fieldContainer.Add(field);
        
            container.Add(fieldContainer);
        }

        private static void AddInspectorEnumField<T>(string label, T currentValue, VisualElement content, T defaultValue, Action<T> onValueChanged) where T : Enum
        {
            var enumField = new EnumField(label, defaultValue)
            {
                value = currentValue,
                style =
                {
                    alignItems = Align.Center,
                    paddingLeft = 5,
                    height = 21,
                    marginRight = 5
                }
            };
    
            enumField.RegisterValueChangedCallback(evt => onValueChanged((T)evt.newValue));

            var inputDropdown = enumField.Q(className: "unity-enum-field__input");
            inputDropdown.style.height = 19;
            
            content.Add(enumField);
        }
    }
}