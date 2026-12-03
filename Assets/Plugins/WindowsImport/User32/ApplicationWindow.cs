using System;
using UnityEngine;
using System.Runtime.InteropServices;

namespace WindowsImport.User32
{
    public static partial class User32
    {
        /// <summary>
        /// Is true if the application is in a windows window frame
        /// </summary>
        public static bool IsFramed = true;

        /// <summary>
        /// Special integer type that references the applications window
        /// </summary>
        public static IntPtr ThisWindow;
        
        // Functions imported from windows user32.dll
        [DllImport("user32.dll")]
        private static extern IntPtr GetActiveWindow();
        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, uint dwNewLong);
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hwnd, int nCmdShow);
        [DllImport("user32.dll")]
        private static extern bool MoveWindow(IntPtr hWnd, int x, int y, int nWidth, int nHeight, bool bRepaint);
        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hwnd, out WinRect lpRect);

        // Recreation of one of the structs from the windows user32.dll
        private struct WinRect { public int left, top, right, bottom; }

        // Magic numbers from the windows documentation
        private const int GWL_STYLE = -16;

        private const int SW_MINIMIZE = 6;
        private const int SW_MAXIMIZE = 3;
        private const int SW_RESTORE = 9;

        private const uint WS_VISIBLE = 0x10000000;    
        private const uint WS_POPUP = 0x80000000;
        private const uint WS_BORDER = 0x00800000;
        private const uint WS_OVERLAPPED = 0x00000000;
        private const uint WS_CAPTION = 0x00C00000;
        private const uint WS_SYSMENU = 0x00080000;
        private const uint WS_THICKFRAME = 0x00040000;
        private const uint WS_MINIMIZEBOX = 0x00020000;
        private const uint WS_MAXIMIZEBOX = 0x00010000;
        private const uint WS_OVERLAPPEDWINDOW = WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_THICKFRAME | WS_MINIMIZEBOX | WS_MAXIMIZEBOX;

        /// <summary>
        /// Sets the current application window reference, for all other application window related functions
        /// </summary>
        public static void SetApplicationWindowData()
        {
            ThisWindow = GetActiveWindow();
        }
        
        /// <summary>
        /// Removes the windows window frame from the application window
        /// </summary>
        public static void SetFramelessWindow()
        {
            var hwnd = ThisWindow;
            SetWindowLong(hwnd, GWL_STYLE, WS_POPUP | WS_VISIBLE);
            IsFramed = false;
        }

        /// <summary>
        /// Adds the windows window frame to the application window
        /// </summary>
        public static void SetFramedWindow()
        {
            var hwnd = ThisWindow;
            SetWindowLong(hwnd, GWL_STYLE, WS_OVERLAPPEDWINDOW | WS_VISIBLE);
            IsFramed = true;
        }

        /// <summary>
        /// Minimizes the application window
        /// </summary>
        public static void MinimizeWindow()
        {
            var hwnd = ThisWindow;
            ShowWindow(hwnd, SW_MINIMIZE);
        }

        /// <summary>
        /// Maximizes the application window. Causes a fullscreen window effect if the application is also borderless
        /// </summary>
        public static void MaximizeWindow()
        {
            var hwnd = ThisWindow;
            ShowWindow(hwnd, SW_MAXIMIZE);
        }

        /// <summary>
        /// Sets the application to its previous non-maximized size and position
        /// </summary>
        public static void RestoreWindow()
        {
            var hwnd = ThisWindow;
            ShowWindow(hwnd, SW_RESTORE);
        }

        /// <summary>
        /// Moves the application window by a specified amount and sets a new width and height
        /// </summary>
        /// <param name="positionDelta">The amount to move from its current position</param>
        /// <param name="newWidth">The new application windows width</param>
        /// <param name="newHeight">The new application windows height</param>
        public static void MoveWindowPositionRelative(Vector2 positionDelta, int newWidth, int newHeight)
        {
            var hwnd = ThisWindow;

            var windowRect = GetWindowRect(hwnd, out WinRect winRect);

            var x = winRect.left + (int)positionDelta.x;
            var y = winRect.top - (int)positionDelta.y;
            MoveWindow(hwnd, x, y, newWidth, newHeight, false);
        }

        /// <summary>
        /// Moves the application window to a absolute position on the screen in pixels, and sets a new width and height
        /// </summary>
        /// <param name="position">The position in pixels to move to</param>
        /// <param name="newWidth">The new application windows width</param>
        /// <param name="newHeight">The new application windows height</param>
        public static void MoveWindowPositionAbsolute(Vector2 position, int newWidth, int newHeight)
        {
            var hwnd = ThisWindow;

            var x = (int)position.x;
            var y = (int)position.y;
            MoveWindow(hwnd, x, y, newWidth, newHeight, false);
        }
    }
}


