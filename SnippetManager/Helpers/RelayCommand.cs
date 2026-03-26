using System.Windows.Input;

namespace SnippetManager.Helpers;

/// <summary>Simple ICommand that delegates to Action delegates.</summary>
public sealed class RelayCommand : ICommand
{
    private readonly Action<object?>    _execute;
    private readonly Func<object?, bool>? _canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
        : this(_ => execute(), canExecute != null ? _ => canExecute() : (Func<object?,bool>?)null)
    { }

    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute    = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add    => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;
    public void Execute(object? parameter)    => _execute(parameter);

    public void Invalidate() => CommandManager.InvalidateRequerySuggested();
}

/// <summary>Typed variant of <see cref="RelayCommand"/>.</summary>
public sealed class RelayCommand<T> : ICommand
{
    private readonly Action<T?>    _execute;
    private readonly Func<T?, bool>? _canExecute;

    public RelayCommand(Action<T?> execute, Func<T?, bool>? canExecute = null)
    {
        _execute    = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add    => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke((T?)parameter) ?? true;
    public void Execute(object? parameter)    => _execute((T?)parameter);
}
