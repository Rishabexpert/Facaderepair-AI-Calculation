using System;
using System.Runtime.InteropServices;

namespace WindowsImport.User32
{
    public static partial class User32
    {
        // DLL stuff
        [DllImport("user32.dll")]
        private static extern int MessageBox(IntPtr hWnd, string text, string caption, MessageBoxType type);
        
        /// <summary>
        /// Types to use for the windows message box
        /// </summary>
        public enum MessageBoxType : uint
        {
            /// <summary>
            /// The message box contains one push button: OK. This is the default.
            /// </summary>
            OK = 0x00000000,
            /// <summary>
            /// The message box contains two push buttons: OK and Cancel.
            /// </summary>
            OK_CANCEL = 0x00000001,
            /// <summary>
            /// The message box contains three push buttons: Abort, Retry, and Ignore.
            /// </summary>
            ABORT_RETRY_IGNORE = 0x00000002,
            /// <summary>
            /// The message box contains three push buttons: Yes, No, and Cancel.
            /// </summary>
            YES_NO_CANCEL = 0x00000003,
            /// <summary>
            /// The message box contains two push buttons: Yes and No.
            /// </summary>
            YES_NO = 0x00000004,
            /// <summary>
            /// The message box contains two push buttons: Retry and Cancel.
            /// </summary>
            RETRY_CANCEL = 0x00000005,
            /// <summary>
            /// The message box contains three push buttons: Cancel, Try Again, Continue. Use this message box type instead of MB_ABORTRETRYIGNORE.
            /// </summary>
            CANCEL_TRYCONTINUE = 0x00000006,
            /// <summary>
            /// Adds a Help button to the message box. When the user clicks the Help button or presses F1, the system sends a WM_HELP message to the owner.
            /// </summary>
            HELP = 0x00004000,

            /// <summary>
            /// Makes the message box a warning message box.
            /// </summary>
            WARNING = 0x00000030

        }

        /// <summary>
        /// Shows a windows message box
        /// </summary>
        /// <param name="window">Integer that represents the application window the message belongs to</param>
        /// <param name="message">The text to be displayed as the main text for the message box</param>
        /// <param name="title">The caption title for the message box</param>
        /// <param name="type">Any bitwise combination of Message Box Types, for setting various properties</param>
        /// <returns>An integer representing the result of the message box dialogue</returns>
        public static int MessageBox(int window, string message = "", string title = "", MessageBoxType type = MessageBoxType.OK)
        {
            return MessageBox((IntPtr)window, message, title, type);
        }
        
        /// <summary>
        /// Shows a windows message box
        /// </summary>
        /// <param name="message">The text to be displayed as the main text for the message box</param>
        /// <param name="title">The caption title for the message box</param>
        /// <param name="type">Any bitwise combination of Message Box Types, for setting various properties</param>
        /// <returns>An integer representing the result of the message box dialogue</returns>
        public static int MessageBox(string message = "", string title = "", MessageBoxType type = MessageBoxType.OK)
        {
            return MessageBox(ThisWindow, message, title, type);
        }
    }
}

