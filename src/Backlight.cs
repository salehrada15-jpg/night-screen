namespace NightScreen;

/// <summary>
/// Controls the laptop panel's real brightness through WMI. WMI calls are slow, so they run on
/// their own thread and only the most recent requested value is applied.
/// </summary>
public sealed class Backlight : IDisposable
{
    // Panels may round to their nearest step; differences this small are not outside changes.
    const int Tolerance = 2;

    readonly AutoResetEvent _wake = new(false);
    readonly ManualResetEventSlim _ready = new();
    readonly Thread _thread;
    volatile bool _stop;
    int _target = -1;
    int _original = -1;

    public bool Available { get; private set; }
    public int Original => _original;

    /// <summary>Raised on the worker thread when something else changed the brightness.</summary>
    public event Action<int>? ChangedOutside;

    public Backlight()
    {
        _thread = new Thread(Run) { IsBackground = true, Name = "Backlight" };
        _thread.SetApartmentState(ApartmentState.MTA);
        _thread.Start();
        _ready.Wait(5000);
    }

    public void Set(int percent)
    {
        if (!Available || Interlocked.Exchange(ref _target, percent) == percent) return;
        _wake.Set();
    }

    /// <summary>Puts the original brightness back and stops.</summary>
    public void Dispose()
    {
        if (_stop) return;
        if (Available) Interlocked.Exchange(ref _target, _original);
        _stop = true;
        _wake.Set();
        _thread.Join(3000);
    }

    void Run()
    {
        dynamic wmi;
        int applied;
        try
        {
            dynamic locator = Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator", true)!)!;
            wmi = locator.ConnectServer(".", @"root\wmi");
            applied = Read(wmi);
            _original = _target = applied;
            Available = applied >= 0;
        }
        catch (Exception)
        {
            return; // No controllable panel: the app falls back to darkening the picture.
        }
        finally
        {
            _ready.Set();
        }
        if (!Available) return;

        int candidate = -1;
        while (true)
        {
            _wake.WaitOne(1500);
            bool stopping = _stop;
            int target = Volatile.Read(ref _target);
            try
            {
                if (target != applied)
                {
                    Write(wmi, target);
                    applied = target;
                    candidate = -1;
                }
                else if (!stopping)
                {
                    int actual = Read(wmi);
                    if (actual < 0 || Math.Abs(actual - applied) <= Tolerance)
                        candidate = -1;
                    else if (actual != candidate)
                        candidate = actual; // May be mid-fade; accept it once it holds still.
                    else if (Interlocked.CompareExchange(ref _target, actual, target) == target)
                    {
                        applied = _original = actual;
                        candidate = -1;
                        ChangedOutside?.Invoke(actual);
                    }
                }
            }
            catch (Exception)
            {
                // The panel can be briefly unavailable (lid closed, waking up). Retried next time round.
            }
            if (stopping) return;
        }
    }

    static int Read(dynamic wmi)
    {
        foreach (dynamic monitor in wmi.ExecQuery("SELECT * FROM WmiMonitorBrightness WHERE Active = TRUE"))
            return Convert.ToInt32(monitor.Properties_.Item("CurrentBrightness").Value);
        return -1;
    }

    static void Write(dynamic wmi, int percent)
    {
        foreach (dynamic monitor in wmi.ExecQuery("SELECT * FROM WmiMonitorBrightnessMethods WHERE Active = TRUE"))
        {
            // Direct calls such as monitor.WmiSetBrightness(...) only work once per process, so this
            // class goes through Properties_ and ExecMethod_ instead.
            dynamic args = monitor.Methods_.Item("WmiSetBrightness").InParameters.SpawnInstance_();
            args.Properties_.Item("Timeout").Value = 0;
            args.Properties_.Item("Brightness").Value = percent;
            monitor.ExecMethod_("WmiSetBrightness", args);
        }
    }
}
