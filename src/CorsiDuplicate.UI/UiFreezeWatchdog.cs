using System.Diagnostics;
using System.Windows.Threading;
using CorsiDuplicate.Infrastructure.Logging;

namespace CorsiDuplicate.UI;

/// <summary>
/// Registra no log quando a janela fica sem responder por mais de 5 segundos. O aviso é escrito
/// durante o congelamento (o Windows pode fechar o app antes de ele terminar) e de novo quando passa.
/// </summary>
public sealed class UiFreezeWatchdog
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);

    private readonly Dispatcher _dispatcher;
    private readonly Stopwatch _waiting = new();
    private readonly System.Threading.Timer _timer;
    private volatile bool _pinged;
    private bool _reported;

    public UiFreezeWatchdog(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _timer = new System.Threading.Timer(_ => Check(), null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
    }

    private void Check()
    {
        lock (_waiting)
        {
            if (!_pinged)
            {
                _pinged = true;
                _waiting.Restart();
                _dispatcher.BeginInvoke(DispatcherPriority.Input, Answer);
            }
            else if (!_reported && _waiting.Elapsed > Limit)
            {
                _reported = true;
                AppLogger.Warning(nameof(UiFreezeWatchdog), nameof(Check),
                    $"The window has not responded for more than {Limit.TotalSeconds:0} s ({MemoryText()}).");
            }
        }
    }

    private void Answer()
    {
        lock (_waiting)
        {
            if (_reported)
            {
                AppLogger.Warning(nameof(UiFreezeWatchdog), nameof(Answer),
                    $"The window responds again after {_waiting.Elapsed.TotalSeconds:0.0} s ({MemoryText()}).");
                _reported = false;
            }
            _pinged = false;
        }
    }

    private static string MemoryText()
    {
        using var process = Process.GetCurrentProcess();
        return $"memory {process.WorkingSet64 / 1024 / 1024} MB";
    }
}
