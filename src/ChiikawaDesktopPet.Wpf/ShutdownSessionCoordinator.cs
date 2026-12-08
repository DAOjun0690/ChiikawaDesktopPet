// src/ChiikawaDesktopPet.Wpf/ShutdownSessionCoordinator.cs
using System;
using System.Threading;

namespace ChiikawaDesktopPet.Wpf;

internal sealed class ShutdownSessionCoordinator
{
    public const string DefaultBlockReason = "正在編輯設定或進行檔案操作";

    private readonly Action<string> _createBlockReason;
    private readonly Action _destroyBlockReason;
    private readonly Action<string> _performAutoSave;
    private readonly Action _requestFastShutdown;

    private int _activeEditingDialogCount;
    private bool _hasBlockReason;
    private bool _hasCompletedAutoSave;
    private bool _hasRequestedFastShutdown;

    public ShutdownSessionCoordinator(
        Action<string> createBlockReason,
        Action destroyBlockReason,
        Action<string> performAutoSave,
        Action requestFastShutdown)
    {
        _createBlockReason = createBlockReason ?? throw new ArgumentNullException(nameof(createBlockReason));
        _destroyBlockReason = destroyBlockReason ?? throw new ArgumentNullException(nameof(destroyBlockReason));
        _performAutoSave = performAutoSave ?? throw new ArgumentNullException(nameof(performAutoSave));
        _requestFastShutdown = requestFastShutdown ?? throw new ArgumentNullException(nameof(requestFastShutdown));
    }

    public int ActiveEditingDialogCount => _activeEditingDialogCount;
    public bool HasActiveEditingDialogs => _activeEditingDialogCount > 0;
    public bool HasCompletedAutoSave => _hasCompletedAutoSave;

    public IDisposable BeginEditingDialogScope()
    {
        _activeEditingDialogCount++;
        if (_activeEditingDialogCount == 1 && !_hasBlockReason)
        {
            _hasBlockReason = true;
            _createBlockReason(DefaultBlockReason);
        }

        return new EditingDialogScope(this);
    }

    private void EndEditingDialogScope()
    {
        if (_activeEditingDialogCount <= 0)
        {
            return;
        }

        _activeEditingDialogCount--;
        if (_activeEditingDialogCount == 0 && _hasBlockReason)
        {
            _hasBlockReason = false;
            _destroyBlockReason();
        }
    }

    /// <summary>
    /// Handles WM_QUERYENDSESSION. Returns true to allow shutdown immediately (without disk I/O),
    /// or false to ask Windows to prompt the user when an editing/file dialog is active.
    /// </summary>
    public bool HandleQueryEndSession()
    {
        if (HasActiveEditingDialogs)
        {
            if (!_hasBlockReason)
            {
                _hasBlockReason = true;
                _createBlockReason(DefaultBlockReason);
            }

            return false;
        }

        return true;
    }

    /// <summary>
    /// Handles WM_ENDSESSION. When sessionEnding is true, performs a single auto-save and triggers fast shutdown.
    /// </summary>
    public void HandleEndSession(bool sessionEnding, string source = "WM_ENDSESSION")
    {
        if (!sessionEnding)
        {
            return;
        }

        ClearBlockReason();
        EnsureShutdownAutoSave(source);

        if (!_hasRequestedFastShutdown)
        {
            _hasRequestedFastShutdown = true;
            _requestFastShutdown();
        }
    }

    public void EnsureShutdownAutoSave(string source)
    {
        if (_hasCompletedAutoSave)
        {
            return;
        }

        _hasCompletedAutoSave = true;
        _performAutoSave(source);
    }

    public void ClearBlockReason()
    {
        if (!_hasBlockReason)
        {
            return;
        }

        _hasBlockReason = false;
        _destroyBlockReason();
    }

    private sealed class EditingDialogScope(ShutdownSessionCoordinator owner) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                owner.EndEditingDialogScope();
            }
        }
    }
}
