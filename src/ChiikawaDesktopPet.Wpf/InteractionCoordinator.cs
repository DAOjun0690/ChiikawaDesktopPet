// src/ChiikawaDesktopPet.Wpf/InteractionCoordinator.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using ChiikawaDesktopPet.Core;

namespace ChiikawaDesktopPet.Wpf;

public sealed class InteractionCoordinator
{
    public static InteractionCoordinator Instance { get; } = new();

    public const int CMD_QUERY = 1;
    public const int CMD_ENTER_INTERACTION = 2;
    public const int CMD_EXIT_INTERACTION = 3;
    public const int CMD_MOVE_TO = 4;

    public uint MessageId { get; }

    private readonly List<CharacterWindow> _localPets = [];
    private readonly HashSet<CharacterWindow> _activeParticipants = [];
    private readonly DispatcherTimer _scanTimer = new();
    private InteractionWindow? _activeInteractionWindow;
    private int _convergenceVersion;
    private DateTime _lastTriggerTime = DateTime.MinValue;
    private bool _isInteractionPlaying;

    public bool IsScanningActive => _scanTimer.IsEnabled;
    internal bool IsInteractionPlaying => _isInteractionPlaying;

    public void PauseScanning()
    {
        _scanTimer.Stop();
        CancelActiveInteraction();
    }

    public void CancelActiveInteraction()
    {
        _convergenceVersion++;

        var activeWindow = _activeInteractionWindow;
        _activeInteractionWindow = null;
        if (activeWindow != null)
        {
            try
            {
                activeWindow.Cancel();
            }
            catch
            {
                // Ignore close failure if already closed
            }
        }

        if (_activeParticipants.Count > 0)
        {
            var participants = _activeParticipants.ToList();
            _activeParticipants.Clear();
            foreach (var pet in participants)
            {
                try
                {
                    pet.CancelInteractionState();
                }
                catch
                {
                    // Ignore closed/disposed pet
                }
            }
        }

        _isInteractionPlaying = false;
    }

    public void ResumeScanning()
    {
        if (!_scanTimer.IsEnabled)
        {
            _scanTimer.Start();
        }
    }

    public InteractionCoordinator()
    {
        MessageId = NativeMethods.RegisterWindowMessage("ChiikawaDesktopPet_InterProcessCoordination");

        _scanTimer.Interval = TimeSpan.FromMilliseconds(400);
        _scanTimer.Tick += OnScanTimerTick;
        _scanTimer.Start();
    }

    public static int GetCharacterTypeId(string characterName) => CharacterRegistry.GetTypeId(characterName);

    public static string? GetCharacterNameFromTypeId(int typeId) => CharacterRegistry.GetKeyFromTypeId(typeId);

    public void RegisterPet(CharacterWindow pet)
    {
        if (!_localPets.Contains(pet))
        {
            _localPets.Add(pet);
        }
    }

    public void UnregisterPet(CharacterWindow pet)
    {
        _localPets.Remove(pet);
        if (_activeParticipants.Contains(pet))
        {
            _activeParticipants.Remove(pet);
            CancelActiveInteraction();
        }
    }

    public sealed class PetCandidate
    {
        public IntPtr Hwnd { get; set; }
        public string CharacterName { get; set; } = "";
        public bool IsLocal { get; set; }
        public CharacterWindow? LocalWindow { get; set; }
        public PetPoint Position { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public bool IsReady { get; set; }
    }

    public List<PetCandidate> DiscoverAllActivePets()
    {
        var result = new List<PetCandidate>();
        var localHwnds = new HashSet<IntPtr>();

        // 1. Add all local pets (ignoring hidden or unloaded ones)
        foreach (var pet in _localPets)
        {
            if (!pet.IsLoaded || pet.IsPetHidden) continue;
            var hwnd = new WindowInteropHelper(pet).Handle;
            if (hwnd != IntPtr.Zero)
            {
                localHwnds.Add(hwnd);
            }

            result.Add(new PetCandidate
            {
                Hwnd = hwnd,
                CharacterName = pet.CharacterName,
                IsLocal = true,
                LocalWindow = pet,
                Position = new PetPoint((int)pet.Left, (int)pet.Top),
                Width = (int)pet.Width,
                Height = (int)pet.Height,
                IsReady = pet.IsReadyForInteraction
            });
        }

        // 2. Discover remote pets in other processes via EnumWindows
        NativeMethods.EnumWindows((hWnd, _) =>
        {
            try
            {
                if (localHwnds.Contains(hWnd)) return true;
                if (!NativeMethods.IsWindow(hWnd) || !NativeMethods.IsWindowVisible(hWnd)) return true;

                IntPtr typeProp = NativeMethods.GetProp(hWnd, "ChiikawaDesktopPet_PetType");
                int typeId = (int)typeProp;
                if (typeId <= 0) return true;

                string? charName = GetCharacterNameFromTypeId(typeId);
                if (string.IsNullOrEmpty(charName)) return true;

                if (NativeMethods.TryGetWindowBounds(hWnd, out var rect))
                {
                    var primaryScreen = System.Windows.Forms.Screen.PrimaryScreen;
                    double dipScale = (primaryScreen != null && primaryScreen.Bounds.Width > 0)
                        ? SystemParameters.PrimaryScreenWidth / primaryScreen.Bounds.Width
                        : 1.0;

                    int leftDip = (int)(rect.Left * dipScale);
                    int topDip = (int)(rect.Top * dipScale);
                    int widthDip = (int)(rect.Width * dipScale);
                    int heightDip = (int)(rect.Height * dipScale);

                    IntPtr readyProp = NativeMethods.GetProp(hWnd, "ChiikawaDesktopPet_IsReady");
                    bool isReady = readyProp == (IntPtr)1;

                    result.Add(new PetCandidate
                    {
                        Hwnd = hWnd,
                        CharacterName = charName,
                        IsLocal = false,
                        LocalWindow = null,
                        Position = new PetPoint(leftDip, topDip),
                        Width = widthDip,
                        Height = heightDip,
                        IsReady = isReady
                    });
                }
            }
            catch (Exception ex)
            {
                CrashLogger.Log(ex, "InteractionCoordinator.EnumWindows");
            }

            return true;
        }, IntPtr.Zero);

        return result;
    }

    public bool HasBothChiikawaAndMomonga(out PetCandidate? chiikawa, out PetCandidate? momonga)
    {
        var allPets = DiscoverAllActivePets();
        chiikawa = allPets.FirstOrDefault(p => p.CharacterName.Equals("chiikawa", StringComparison.OrdinalIgnoreCase));
        momonga = allPets.FirstOrDefault(p => p.CharacterName.Equals("momonga", StringComparison.OrdinalIgnoreCase));
        return chiikawa != null && momonga != null;
    }

    private void OnScanTimerTick(object? sender, EventArgs e)
    {
        if (App.IsAllHidden) return;
        if (_isInteractionPlaying) return;
        if (InteractionPlanner.IsCooldownActive(_lastTriggerTime, DateTime.UtcNow, InteractionPlanner.DefaultCooldown)) return;

        if (!HasBothChiikawaAndMomonga(out var chiikawa, out var momonga)) return;
        if (chiikawa == null || momonga == null) return;

        // Ensure at least one is local so this process acts as the initiator
        if (!chiikawa.IsLocal && !momonga.IsLocal) return;

        // If both are local, only the lower ID initiates; if one is local, local initiates
        if (chiikawa.IsLocal && momonga.IsLocal)
        {
            // Both local: this process is in full control
        }

        if (!chiikawa.IsReady || !momonga.IsReady) return;

        // Check distance
        bool inRange = InteractionPlanner.IsInRange(chiikawa.Position, momonga.Position, InteractionPlanner.DefaultDistanceThreshold) ||
                       InteractionPlanner.IsOverlapping(chiikawa.Position, chiikawa.Width, chiikawa.Height,
                                                        momonga.Position, momonga.Width, momonga.Height);

        if (inRange)
        {
            if (InteractionPlanner.ShouldTrigger(SystemRandomSource.Shared, InteractionPlanner.DefaultTriggerProbabilityPercent))
            {
                ExecuteInteraction(chiikawa, momonga);
            }
        }
    }

    public bool TriggerManualInteraction(CharacterWindow? sourceWindow = null)
    {
        if (_isInteractionPlaying) return true;

        if (!HasBothChiikawaAndMomonga(out var chiikawa, out var momonga) || chiikawa == null || momonga == null)
        {
            return false;
        }

        // Move them towards midpoint first if separated
        ExecuteInteractionWithConvergence(chiikawa, momonga);
        return true;
    }

    private void ExecuteInteractionWithConvergence(PetCandidate chiikawa, PetCandidate momonga)
    {
        _isInteractionPlaying = true;
        _lastTriggerTime = DateTime.UtcNow;
        int version = ++_convergenceVersion;

        _activeParticipants.Clear();
        if (chiikawa.IsLocal && chiikawa.LocalWindow != null) _activeParticipants.Add(chiikawa.LocalWindow);
        if (momonga.IsLocal && momonga.LocalWindow != null) _activeParticipants.Add(momonga.LocalWindow);

        int midX = (chiikawa.Position.X + momonga.Position.X) / 2;
        int midY = (chiikawa.Position.Y + momonga.Position.Y) / 2;

        int targetChiikawaX = midX - 60;
        int targetMomongaX = midX + 60;

        int pendingArrivals = 0;
        Action checkBothArrived = () =>
        {
            if (version != _convergenceVersion) return;

            pendingArrivals--;
            if (pendingArrivals <= 0)
            {
                if ((chiikawa.IsLocal && (chiikawa.LocalWindow == null || chiikawa.LocalWindow.IsShuttingDown || chiikawa.LocalWindow.IsPetHidden || !chiikawa.LocalWindow.IsLoaded)) ||
                    (momonga.IsLocal && (momonga.LocalWindow == null || momonga.LocalWindow.IsShuttingDown || momonga.LocalWindow.IsPetHidden || !momonga.LocalWindow.IsLoaded)))
                {
                    CancelActiveInteraction();
                    return;
                }

                chiikawa.Position = new PetPoint(targetChiikawaX, midY);
                momonga.Position = new PetPoint(targetMomongaX, midY);
                ExecuteInteraction(chiikawa, momonga);
            }
        };

        if (chiikawa.IsLocal && chiikawa.LocalWindow != null)
        {
            pendingArrivals++;
            chiikawa.LocalWindow.SmoothMoveTo(new PetPoint(targetChiikawaX, midY), checkBothArrived);
        }
        else
        {
            SendRemoteMoveTo(chiikawa.Hwnd, targetChiikawaX, midY);
        }

        if (momonga.IsLocal && momonga.LocalWindow != null)
        {
            pendingArrivals++;
            momonga.LocalWindow.SmoothMoveTo(new PetPoint(targetMomongaX, midY), checkBothArrived);
        }
        else
        {
            SendRemoteMoveTo(momonga.Hwnd, targetMomongaX, midY);
        }

        if (pendingArrivals == 0)
        {
            ExecuteInteraction(chiikawa, momonga);
        }
    }

    private void ExecuteInteraction(PetCandidate chiikawa, PetCandidate momonga)
    {
        _isInteractionPlaying = true;
        _lastTriggerTime = DateTime.UtcNow;

        _activeParticipants.Clear();
        if (chiikawa.IsLocal && chiikawa.LocalWindow != null) _activeParticipants.Add(chiikawa.LocalWindow);
        if (momonga.IsLocal && momonga.LocalWindow != null) _activeParticipants.Add(momonga.LocalWindow);

        // Command both pets to enter interaction state (hide & pause)
        if (chiikawa.IsLocal && chiikawa.LocalWindow != null)
        {
            chiikawa.LocalWindow.EnterInteractionState();
        }
        else
        {
            SendRemoteEnterInteraction(chiikawa.Hwnd);
        }

        if (momonga.IsLocal && momonga.LocalWindow != null)
        {
            momonga.LocalWindow.EnterInteractionState();
        }
        else
        {
            SendRemoteEnterInteraction(momonga.Hwnd);
        }

        // Calculate screen bounds safely
        var primary = System.Windows.Forms.Screen.PrimaryScreen;
        double dipScale = (primary != null && primary.Bounds.Width > 0)
            ? SystemParameters.PrimaryScreenWidth / primary.Bounds.Width
            : 1.0;
        var screenPoint = new System.Drawing.Point((int)(chiikawa.Position.X / dipScale), (int)(chiikawa.Position.Y / dipScale));
        var workingArea = (primary != null)
            ? System.Windows.Forms.Screen.FromPoint(screenPoint).WorkingArea
            : new System.Drawing.Rectangle(0, 0, (int)SystemParameters.PrimaryScreenWidth, (int)SystemParameters.PrimaryScreenHeight);
        var bounds = new PetBounds(
            (int)(workingArea.Left * dipScale),
            (int)(workingArea.Top * dipScale),
            (int)(workingArea.Right * dipScale),
            (int)(workingArea.Bottom * dipScale));

        int windowW = 472; // 440 + 32 margin
        int windowH = 280; // 248 + 32 margin

        var windowPos = InteractionPlanner.CalculateInteractionWindowPosition(
            chiikawa.Position, chiikawa.Width, chiikawa.Height,
            momonga.Position, momonga.Width, momonga.Height,
            windowW, windowH, bounds);

        var interactionWindow = new InteractionWindow(fps: 15);
        _activeInteractionWindow = interactionWindow;
        interactionWindow.Completed += () =>
        {
            try
            {
                int petWA = chiikawa.Width > 0 ? chiikawa.Width : (int)(SystemParameters.PrimaryScreenWidth / 10);
                int petHA = chiikawa.Height > 0 ? chiikawa.Height : (int)(SystemParameters.PrimaryScreenHeight / 10);
                int petWB = momonga.Width > 0 ? momonga.Width : (int)(SystemParameters.PrimaryScreenWidth / 10);
                int petHB = momonga.Height > 0 ? momonga.Height : (int)(SystemParameters.PrimaryScreenHeight / 10);

                // Calculate reappear positions
                var (reappearChiikawa, reappearMomonga) = InteractionPlanner.CalculateReappearPositions(
                    new PetPoint(windowPos.X + windowW / 2, windowPos.Y + windowH / 2),
                    spacing: 140,
                    bounds,
                    petWA, petHA,
                    petWB, petHB);

                try
                {
                    if (chiikawa.IsLocal && chiikawa.LocalWindow != null)
                    {
                        chiikawa.LocalWindow.ExitInteractionState(reappearChiikawa);
                    }
                    else
                    {
                        SendRemoteExitInteraction(chiikawa.Hwnd, reappearChiikawa.X, reappearChiikawa.Y);
                    }
                }
                catch (Exception ex)
                {
                    CrashLogger.Log(ex, "InteractionCoordinator.ExitChiikawa");
                }

                try
                {
                    if (momonga.IsLocal && momonga.LocalWindow != null)
                    {
                        momonga.LocalWindow.ExitInteractionState(reappearMomonga);
                    }
                    else
                    {
                        SendRemoteExitInteraction(momonga.Hwnd, reappearMomonga.X, reappearMomonga.Y);
                    }
                }
                catch (Exception ex)
                {
                    CrashLogger.Log(ex, "InteractionCoordinator.ExitMomonga");
                }
            }
            finally
            {
                _activeInteractionWindow = null;
                _activeParticipants.Clear();
                _isInteractionPlaying = false;
                _lastTriggerTime = DateTime.UtcNow;
            }
        };

        interactionWindow.Play(windowPos.X, windowPos.Y);
    }

    private void SendRemoteEnterInteraction(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return;
        NativeMethods.PostMessage(hwnd, MessageId, (IntPtr)CMD_ENTER_INTERACTION, IntPtr.Zero);
    }

    private void SendRemoteExitInteraction(IntPtr hwnd, int targetX, int targetY)
    {
        if (hwnd == IntPtr.Zero) return;
        NativeMethods.SetProp(hwnd, "ChiikawaDesktopPet_TargetX", (IntPtr)targetX);
        NativeMethods.SetProp(hwnd, "ChiikawaDesktopPet_TargetY", (IntPtr)targetY);
        NativeMethods.PostMessage(hwnd, MessageId, (IntPtr)CMD_EXIT_INTERACTION, IntPtr.Zero);
    }

    private void SendRemoteMoveTo(IntPtr hwnd, int targetX, int targetY)
    {
        if (hwnd == IntPtr.Zero) return;
        NativeMethods.SetProp(hwnd, "ChiikawaDesktopPet_TargetX", (IntPtr)targetX);
        NativeMethods.SetProp(hwnd, "ChiikawaDesktopPet_TargetY", (IntPtr)targetY);
        NativeMethods.PostMessage(hwnd, MessageId, (IntPtr)CMD_MOVE_TO, IntPtr.Zero);
    }
}
