using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UIElements;

namespace UIInputExtentions
{
    public static class UIInputExtentions
    {
        private static RectInt _panelOffset = new(3, 23, 6, 26);

        public static RectInt PanelDisplayArea(this RectInt rectInt)
        {
            return new RectInt(rectInt.x + _panelOffset.x, rectInt.y + _panelOffset.y, rectInt.width - _panelOffset.width, rectInt.height - _panelOffset.height);
        }
    }
}

/// <summary>
/// Additional input helper class to provide input events to the program.
/// </summary>
public class UIInput : MonoBehaviour
{
    public static InputActionAsset InputActions;

    public delegate void MouseMoveEventHandler(object sender, MouseMoveEventArguments mouseMoveEventArgs);
    public delegate void MouseClickPressedEventHandler(object sender, MouseClickPressedEventArguments mouseMoveEventArgs);
    public delegate void MouseClickReleasedEventHandler(object sender, MouseClickReleasedEventArguments mouseClickReleasedEventArguments);
    public delegate void MouseScrolledEventHandler(object sender, MouseScrolledEventArguments mouseScrolledEventArguments);

    public static event MouseMoveEventHandler MouseMove;
    public static event MouseClickPressedEventHandler MouseClickPressed;
    public static event MouseClickReleasedEventHandler MouseClickReleased;
    public static event MouseScrolledEventHandler MouseScrolled;

    public static event EventHandler UIInputReady;
    public static bool IsReady;

    public static UIDocument UIDocument;
    [SerializeField] private UIDocument _UIDocument;

    [SerializeField] private VisualTreeAsset _panelHeaderAsset;
    [SerializeField] private VisualTreeAsset _activePanelHeaderAsset;

    public static VisualTreeAsset PanelHeaderAsset;
    public static VisualTreeAsset ActivePanelHeaderAsset;

    public static Vector2Int MousePosition { get; private set; }
    public static bool MouseMovedThisFrame { get; private set; }
    public static bool LeftMouseIsDown { get; private set; }
    public static bool RightMouseIsDown { get; private set; }
    public static bool MiddleMouseIsDown { get; private set; }

    public class MouseMoveEventArguments : EventArgs
    {
        public MouseMoveEventArguments(Vector2Int lastPosition, Vector2Int newPosition)
        {
            LastPosition = lastPosition;
            NewPosition = newPosition;
        }

        public Vector2Int LastPosition;
        public Vector2Int NewPosition;
    }

    public class MouseClickPressedEventArguments : EventArgs
    {
        public MouseClickPressedEventArguments(MouseButton mouseButton, Vector2Int position)
        {
            MouseButton = mouseButton;
            Position = position;
        }

        public MouseButton MouseButton;
        public Vector2Int Position;
    }

    public class MouseClickReleasedEventArguments : EventArgs
    {
        public MouseClickReleasedEventArguments(MouseButton mouseButton, Vector2Int position)
        {
            MouseButton = mouseButton;
            Position = position;
        }

        public MouseButton MouseButton;
        public Vector2Int Position;
    }

    public class MouseScrolledEventArguments : EventArgs
    {
        public MouseScrolledEventArguments(int amountScrolled)
        {
            AmountScrolled = amountScrolled;
        }

        public int AmountScrolled;
    }

    public enum MouseButton
    {
        LeftMouseButton,
        RightMouseButton,
        MiddleMouseButton
    }

    public static class HardCodedLayout
    {
        public static TemplateContainer RibbonElement;
        public static TemplateContainer HierarchyElement;
        public static TemplateContainer TopView_SideViewElement;
        public static TemplateContainer BillOfMaterialsElement;
        public static TemplateContainer InspectorElement;

        public static RectInt Ribbon
        {
            get => new RectInt
            (
                0,
                0,
                Screen.width,
                Mathf.RoundToInt(RibbonElement.resolvedStyle.height)
            );
        }

        public static RectInt Hierarchy =>
            new(
                0,
                Mathf.RoundToInt(RibbonElement.resolvedStyle.height),
                Mathf.RoundToInt(HierarchyElement.resolvedStyle.width),
                Screen.height - Ribbon.height
            );

        public static RectInt BasicSketchResult =>
            new(
                Hierarchy.width,
                Ribbon.height,
                //0,
                Screen.width - (Hierarchy.width + Inspector.width),
                Screen.height - Ribbon.height
                //Screen.height - Rapport.height
            );

        public static RectInt Rapport =>
            new(
                Screen.width - Inspector.width,
                Ribbon.height,
                Inspector.width,
                Screen.height - Ribbon.height - Inspector.height
            );

        public static RectInt Inspector =>
            new(
                Screen.width - Mathf.RoundToInt(InspectorElement.resolvedStyle.width),
                Ribbon.height,
                Mathf.RoundToInt(InspectorElement.resolvedStyle.width),
                Screen.height - Ribbon.height
            );
    }

    private void Awake()
    {
        InputActions = GetComponent<InputSystemUIInputModule>().actionsAsset;

        InputActions["Click"].performed += LeftClick_Performed;
        InputActions["Click"].canceled += LeftClick_Canceled;

        InputActions["RightClick"].performed += RightClick_Performed;
        InputActions["RightClick"].canceled += RightClick_Canceled;

        InputActions["MiddleClick"].performed += MiddleClick_Performed;
        InputActions["MiddleClick"].canceled += MiddleClick_Canceled;

        InputActions["ScrollWheel"].performed += ScrollWheel_Performed;

        UIDocument = _UIDocument;
        HardCodedLayout.RibbonElement = UIDocument.rootVisualElement.Q<TemplateContainer>("Ribbon");
        HardCodedLayout.HierarchyElement = UIDocument.rootVisualElement.Q<TemplateContainer>("Hierarchy");
        HardCodedLayout.TopView_SideViewElement = UIDocument.rootVisualElement.Q<TemplateContainer>("TopView_SideView");
        HardCodedLayout.BillOfMaterialsElement = UIDocument.rootVisualElement.Q<TemplateContainer>("BillOfMaterials");
        HardCodedLayout.InspectorElement = UIDocument.rootVisualElement.Q<TemplateContainer>("Inspector");

        PanelHeaderAsset = _panelHeaderAsset;
        ActivePanelHeaderAsset = _activePanelHeaderAsset;

        UIInputReady += OnUIInputGereed;
        UIInputReady?.Invoke(this, EventArgs.Empty);
    }

    private void OnUIInputGereed(object sender, EventArgs eventArgs)
    {
        IsReady = true;
    }

    private void LeftClick_Performed(InputAction.CallbackContext callbackContext)
    {
        LeftMouseIsDown = true;
        MouseClickPressed?.Invoke(this, new MouseClickPressedEventArguments(MouseButton.LeftMouseButton, MousePosition));
    }

    private void LeftClick_Canceled(InputAction.CallbackContext callbackContext)
    {
        LeftMouseIsDown = false;
        MouseClickReleased?.Invoke(this, new MouseClickReleasedEventArguments(MouseButton.LeftMouseButton, MousePosition));
    }

    private void RightClick_Performed(InputAction.CallbackContext callbackContext)
    {
        RightMouseIsDown = true;
        MouseClickPressed?.Invoke(this, new MouseClickPressedEventArguments(MouseButton.RightMouseButton, MousePosition));
    }

    private void RightClick_Canceled(InputAction.CallbackContext callbackContext)
    {
        RightMouseIsDown = false;
        MouseClickReleased?.Invoke(this, new MouseClickReleasedEventArguments(MouseButton.RightMouseButton, MousePosition));
    }

    private void MiddleClick_Performed(InputAction.CallbackContext callbackContext)
    {
        MiddleMouseIsDown = true;
        MouseClickPressed?.Invoke(this, new MouseClickPressedEventArguments(MouseButton.MiddleMouseButton, MousePosition));
    }

    private void MiddleClick_Canceled(InputAction.CallbackContext callbackContext)
    {
        MiddleMouseIsDown = false;
        MouseClickReleased?.Invoke(this, new MouseClickReleasedEventArguments(MouseButton.MiddleMouseButton, MousePosition));
    }

    private void ScrollWheel_Performed(InputAction.CallbackContext callbackContext)
    {
        int scrollAmount = Mathf.RoundToInt(callbackContext.ReadValue<Vector2>().y);

        if (scrollAmount != 0)
            MouseScrolled?.Invoke(this, new MouseScrolledEventArguments(scrollAmount));
    }

    void Update()
    {
        Vector2 newMousePosition = InputActions["Point"].ReadValue<Vector2>();
        Vector2Int newMousePositionInt = new Vector2Int((int)newMousePosition.x, Screen.height - (int)newMousePosition.y);

        if (newMousePositionInt != MousePosition)
        {
            MouseMove?.Invoke(this, new MouseMoveEventArguments(MousePosition, newMousePositionInt));
            MouseMovedThisFrame = true;
        }
        else
        {
            MouseMovedThisFrame = false;
        }

        MousePosition = newMousePositionInt;
    }
}