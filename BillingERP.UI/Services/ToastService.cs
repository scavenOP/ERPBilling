namespace BillingERP.UI.Services;

public enum ToastLevel { Success, Error, Warning, Info }

public class ToastMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public ToastLevel Level { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public bool IsExiting { get; set; }
}

public class ToastService
{
    private readonly List<ToastMessage> _toasts = new();
    private readonly object _lock = new();

    public IReadOnlyList<ToastMessage> Toasts
    {
        get { lock (_lock) return _toasts.ToList(); }
    }

    public event Action? OnChange;

    public void ShowSuccess(string title, string body = "")
        => Show(title, body, ToastLevel.Success);

    public void ShowError(string title, string body = "")
        => Show(title, body, ToastLevel.Error);

    public void ShowWarning(string title, string body = "")
        => Show(title, body, ToastLevel.Warning);

    public void ShowInfo(string title, string body = "")
        => Show(title, body, ToastLevel.Info);

    public void Show(string title, string body, ToastLevel level)
    {
        var toast = new ToastMessage { Title = title, Body = body, Level = level };
        lock (_lock) _toasts.Add(toast);
        OnChange?.Invoke();
        _ = ScheduleRemoval(toast, 4500);
    }

    public void Dismiss(Guid id)
    {
        lock (_lock)
        {
            var toast = _toasts.FirstOrDefault(t => t.Id == id);
            if (toast != null) toast.IsExiting = true;
        }
        OnChange?.Invoke();
        _ = Task.Delay(350).ContinueWith(_ =>
        {
            lock (_lock) _toasts.RemoveAll(t => t.Id == id);
            OnChange?.Invoke();
        });
    }

    private async Task ScheduleRemoval(ToastMessage toast, int delayMs)
    {
        await Task.Delay(delayMs);
        Dismiss(toast.Id);
    }
}

public class LoadingService
{
    private int _counter;
    public bool IsLoading => _counter > 0;
    public event Action? OnChange;

    public void Show()
    {
        Interlocked.Increment(ref _counter);
        OnChange?.Invoke();
    }

    public void Hide()
    {
        var val = Interlocked.Decrement(ref _counter);
        if (val < 0) Interlocked.Exchange(ref _counter, 0);
        OnChange?.Invoke();
    }

    public IDisposable Scope()
    {
        Show();
        return new LoadingScope(this);
    }

    private class LoadingScope : IDisposable
    {
        private readonly LoadingService _svc;
        private bool _disposed;
        public LoadingScope(LoadingService svc) => _svc = svc;
        public void Dispose() { if (!_disposed) { _disposed = true; _svc.Hide(); } }
    }
}
