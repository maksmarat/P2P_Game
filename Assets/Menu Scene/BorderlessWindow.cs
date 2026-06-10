using UnityEngine;
using UnityEngine.UI;
using System;
using System.Runtime.InteropServices;

public class BorderlessWindowUI : MonoBehaviour
{
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
    [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hWnd, int nIndex, uint dwNewLong);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hWnd, uint Msg, int wParam, int lParam);

    const int GWL_STYLE = -16;
    const uint WS_POPUP = 0x80000000;
    const int SW_MINIMIZE = 6;
    const uint WM_CLOSE = 0x0010;

    private IntPtr hWnd;
#endif

    void Awake()
    {
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        Screen.SetResolution(1920, 1080, false);
        hWnd = GetActiveWindow();
        int style = GetWindowLong(hWnd, GWL_STYLE);
        SetWindowLong(hWnd, GWL_STYLE, WS_POPUP);
#endif
    }

    // Ёти методы будут видны в редакторе!
    public void MinimizeWindow()
    {
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        ShowWindow(hWnd, SW_MINIMIZE);
#else
        Debug.Log("MinimizeWindow called (Editor Mode Ч nothing happens)");
#endif
    }

    public void CloseWindow()
    {
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        PostMessage(hWnd, WM_CLOSE, 0, 0);
#else
        Debug.Log("CloseWindow called (Editor Mode Ч nothing happens)");
#endif
    }
}
