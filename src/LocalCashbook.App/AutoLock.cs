using System.Runtime.Versioning;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using LocalCashbook.Core.Contracts;
using Microsoft.Win32;

namespace LocalCashbook.App;

/// <summary>
/// Locks the ledger when nobody has used the keyboard or the mouse for a while. It compares times on the clock
/// instead of counting down, so it also notices that the computer has slept in between.
/// </summary>
public sealed class AutoLock : IDisposable
{
    private static readonly RoutedEvent[] Input =
    [
        InputElement.PointerMovedEvent,
        InputElement.PointerPressedEvent,
        InputElement.PointerWheelChangedEvent,
        InputElement.KeyDownEvent,
        InputElement.TextInputEvent,
    ];

    private readonly IVault _vault;
    private readonly TimeProvider _time;
    private readonly DispatcherTimer _timer;
    private DateTimeOffset _lastInput;

    public AutoLock(IVault vault, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(vault);
        ArgumentNullException.ThrowIfNull(time);
        _vault = vault;
        _time = time;
        _lastInput = time.GetUtcNow();
        _timer = new DispatcherTimer(TimeSpan.FromSeconds(5), DispatcherPriority.Background, (_, _) => Check());
        _timer.Start();

        if (OperatingSystem.IsWindows())
        {
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
        }
    }

    /// <summary>How long nobody may use the application. The choice of the owner is only known after the ledger has been opened.</summary>
    public TimeSpan Delay { get; set; } = TimeSpan.FromMinutes(Preferences.DefaultAutoLockMinutes);

    /// <summary>Counts every key press and mouse movement in the window as use, even when a control handles it.</summary>
    public void Watch(TopLevel window)
    {
        ArgumentNullException.ThrowIfNull(window);
        EventHandler<RoutedEventArgs> onInput = (_, _) => _lastInput = _time.GetUtcNow();
        foreach (var input in Input)
        {
            window.AddHandler(input, onInput, RoutingStrategies.Tunnel, handledEventsToo: true);
        }
    }

    public void Dispose()
    {
        _timer.Stop();
        if (OperatingSystem.IsWindows())
        {
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        }
    }

    internal void Check()
    {
        var idle = _time.GetUtcNow() - _lastInput;
        if (idle < TimeSpan.Zero)
        {
            // The clock was set back.
            _lastInput = _time.GetUtcNow();
        }
        else if (idle >= Delay)
        {
            _vault.Lock();
        }
    }

    // Windows announces sleep a moment before it happens, on a thread of its own.
    [SupportedOSPlatform("windows")]
    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Suspend)
        {
            Dispatcher.UIThread.Invoke(_vault.Lock);
        }
    }
}
