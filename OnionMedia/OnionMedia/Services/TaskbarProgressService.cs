using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using OnionMedia.Core.Enums;
using OnionMedia.Core.Services;

namespace OnionMedia.Services;

sealed partial class TaskbarProgressService : ITaskbarProgressService
{
    private static readonly StrategyBasedComWrappers comWrappers = new();
    private static nint taskbarUnknown;
    private static readonly Lazy<ITaskbarList3> taskbar = new(CreateTaskbar);

    private readonly IDispatcherService dispatcher;
    private Type currentVmType;

    public TaskbarProgressService(IDispatcherService dispatcher)
    {
        this.dispatcher = dispatcher;
    }

    public ProgressBarState CurrentState { get; private set; }

    public void UpdateProgress(Type senderType, float progress)
    {
        if (senderType != currentVmType) return;
        if (progress < 0) progress = 0;
        if (progress > 100) progress = 100;

        var value = (ulong)Math.Round(progress, 0);
        CurrentState = ProgressBarState.Loading;
        dispatcher.Enqueue(() =>
        {
            SetTaskbarState(TaskbarProgressFlag.TBPF_NORMAL);
            SetTaskbarProgress(value);
        });
    }

    public void UpdateState(Type senderType, ProgressBarState state)
    {
        if (senderType != currentVmType) return;

        CurrentState = state;
        dispatcher.Enqueue(() =>
        {
            if (state is ProgressBarState.Error)
                SetTaskbarProgress(100);

            if (state is ProgressBarState.None)
                SetTaskbarProgress(0);

            SetTaskbarState(ConvertToTaskbarFlag(state));
        });
    }

    public void SetType(Type type)
    {
        if (currentVmType == type) return;
        currentVmType = type;
    }

    private static void SetTaskbarProgress(ulong progress)
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow);
        Marshal.ThrowExceptionForHR(taskbar.Value.SetProgressValue(hwnd, progress, 100));
    }

    private static void SetTaskbarState(TaskbarProgressFlag state)
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow);
        Marshal.ThrowExceptionForHR(taskbar.Value.SetProgressState(hwnd, state));
    }

    private static ITaskbarList3 CreateTaskbar()
    {
        var classId = new Guid("56fdf344-fd6d-11d0-958a-006097c9a090");
        var interfaceId = new Guid("ea1afb91-9e28-4b86-90e9-9e9f8a5eefaf");
        Marshal.ThrowExceptionForHR(CoCreateInstance(in classId, nint.Zero, 1, in interfaceId, out taskbarUnknown));

        var instance = (ITaskbarList3)comWrappers.GetOrCreateObjectForComInstance(
            taskbarUnknown,
            CreateObjectFlags.None);
        Marshal.ThrowExceptionForHR(instance.HrInit());
        return instance;
    }

    private static TaskbarProgressFlag ConvertToTaskbarFlag(ProgressBarState state) => state switch
    {
        ProgressBarState.Error => TaskbarProgressFlag.TBPF_ERROR,
        ProgressBarState.Indeterminate => TaskbarProgressFlag.TBPF_INDETERMINATE,
        ProgressBarState.Loading => TaskbarProgressFlag.TBPF_NORMAL,
        ProgressBarState.None => TaskbarProgressFlag.TBPF_NOPROGRESS,
        ProgressBarState.Paused => TaskbarProgressFlag.TBPF_PAUSED,
        _ => TaskbarProgressFlag.TBPF_NOPROGRESS
    };

    [LibraryImport("ole32.dll", EntryPoint = "CoCreateInstance")]
    private static partial int CoCreateInstance(
        in Guid classId,
        nint outer,
        uint context,
        in Guid interfaceId,
        out nint instance);
}

internal enum TaskbarProgressFlag
{
    TBPF_NOPROGRESS = 0,
    TBPF_INDETERMINATE = 1,
    TBPF_NORMAL = 2,
    TBPF_ERROR = 4,
    TBPF_PAUSED = 8
}

[GeneratedComInterface]
[Guid("ea1afb91-9e28-4b86-90e9-9e9f8a5eefaf")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal partial interface ITaskbarList3
{
    [PreserveSig]
    int HrInit();
    [PreserveSig]
    int AddTab(nint hwnd);
    [PreserveSig]
    int DeleteTab(nint hwnd);
    [PreserveSig]
    int ActivateTab(nint hwnd);
    [PreserveSig]
    int SetActiveAlt(nint hwnd);
    [PreserveSig]
    int MarkFullscreenWindow(nint hwnd, int fullscreen);
    [PreserveSig]
    int SetProgressValue(nint hwnd, ulong completed, ulong total);
    [PreserveSig]
    int SetProgressState(nint hwnd, TaskbarProgressFlag state);
}
