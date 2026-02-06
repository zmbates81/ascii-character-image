using System.Windows.Input;

namespace AsciiRender.App.ViewModels;

/// <summary>
/// A general-purpose <see cref="ICommand"/> implementation that delegates execution
/// and can-execute logic to provided delegates. Supports both synchronous and
/// parameterless command patterns commonly used in WPF MVVM applications.
/// </summary>
public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    /// <summary>
    /// Initializes a new <see cref="RelayCommand"/> with the specified execute action.
    /// </summary>
    /// <param name="execute">The action to execute when the command is invoked.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="execute"/> is <c>null</c>.
    /// </exception>
    public RelayCommand(Action<object?> execute)
        : this(execute, null)
    {
    }

    /// <summary>
    /// Initializes a new <see cref="RelayCommand"/> with the specified execute action
    /// and optional can-execute predicate.
    /// </summary>
    /// <param name="execute">The action to execute when the command is invoked.</param>
    /// <param name="canExecute">
    /// An optional predicate that determines whether the command can execute.
    /// When <c>null</c>, the command is always executable.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="execute"/> is <c>null</c>.
    /// </exception>
    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    /// <summary>
    /// Initializes a new <see cref="RelayCommand"/> with a parameterless execute action.
    /// </summary>
    /// <param name="execute">The action to execute when the command is invoked.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="execute"/> is <c>null</c>.
    /// </exception>
    public RelayCommand(Action execute)
        : this(_ => execute(), null)
    {
        ArgumentNullException.ThrowIfNull(execute);
    }

    /// <summary>
    /// Initializes a new <see cref="RelayCommand"/> with a parameterless execute action
    /// and can-execute predicate.
    /// </summary>
    /// <param name="execute">The action to execute when the command is invoked.</param>
    /// <param name="canExecute">
    /// A predicate that determines whether the command can execute.
    /// </param>
    public RelayCommand(Action execute, Func<bool> canExecute)
        : this(_ => execute(), _ => canExecute())
    {
        ArgumentNullException.ThrowIfNull(execute);
        ArgumentNullException.ThrowIfNull(canExecute);
    }

    /// <inheritdoc />
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    /// <inheritdoc />
    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;

    /// <inheritdoc />
    public void Execute(object? parameter) => _execute(parameter);

    /// <summary>
    /// Forces re-evaluation of <see cref="CanExecute"/> for all commands
    /// by raising <see cref="CommandManager.RequerySuggested"/>.
    /// </summary>
    public static void RaiseCanExecuteChanged()
    {
        CommandManager.InvalidateRequerySuggested();
    }
}

/// <summary>
/// An asynchronous <see cref="ICommand"/> implementation that executes an async delegate.
/// Prevents concurrent execution by default.
/// </summary>
public class AsyncRelayCommand : ICommand
{
    private readonly Func<object?, Task> _execute;
    private readonly Func<object?, bool>? _canExecute;
    private bool _isExecuting;

    /// <summary>
    /// Initializes a new <see cref="AsyncRelayCommand"/> with the specified async execute action.
    /// </summary>
    /// <param name="execute">The async action to execute when the command is invoked.</param>
    /// <param name="canExecute">
    /// An optional predicate that determines whether the command can execute.
    /// </param>
    public AsyncRelayCommand(Func<object?, Task> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    /// <summary>
    /// Initializes a new <see cref="AsyncRelayCommand"/> with a parameterless async execute action.
    /// </summary>
    /// <param name="execute">The async action to execute when the command is invoked.</param>
    /// <param name="canExecute">
    /// An optional predicate that determines whether the command can execute.
    /// </param>
    public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
        : this(_ => execute(), canExecute is not null ? _ => canExecute() : null)
    {
        ArgumentNullException.ThrowIfNull(execute);
    }

    /// <inheritdoc />
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    /// <inheritdoc />
    public bool CanExecute(object? parameter) => !_isExecuting && (_canExecute?.Invoke(parameter) ?? true);

    /// <inheritdoc />
    public async void Execute(object? parameter)
    {
        if (_isExecuting)
            return;

        _isExecuting = true;
        RelayCommand.RaiseCanExecuteChanged();

        try
        {
            await _execute(parameter);
        }
        finally
        {
            _isExecuting = false;
            RelayCommand.RaiseCanExecuteChanged();
        }
    }
}
