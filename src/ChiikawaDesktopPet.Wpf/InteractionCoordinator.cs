// src/ChiikawaDesktopPet.Wpf/InteractionCoordinator.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using ChiikawaDesktopPet.Core;

namespace ChiikawaDesktopPet.Wpf;

public sealed class InteractionCoordinator
{
    public static InteractionCoordinator Instance { get; } = new();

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
        _scanTimer.Interval = TimeSpan.FromMilliseconds(400);
        _scanTimer.Tick += OnScanTimerTick;
        _scanTimer.Start();
    }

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

    // 單一實例（Local mutex），只需要看本行程的角色
    public sealed class PetCandidate
    {
        public required CharacterWindow Window { get; init; }
        public string CharacterName => Window.CharacterName;
        public PetPoint Position { get; set; }
        public int Width { get; init; }
        public int Height { get; init; }
        public bool IsReady { get; init; }
    }

    public List<PetCandidate> DiscoverAllActivePets() =>
        _localPets
            .Where(pet => pet.IsLoaded && !pet.IsPetHidden)
            .Select(pet => new PetCandidate
            {
                Window = pet,
                Position = new PetPoint((int)pet.Left, (int)pet.Top),
                Width = (int)pet.Width,
                Height = (int)pet.Height,
                IsReady = pet.IsReadyForInteraction
            })
            .ToList();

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
        _activeParticipants.Add(chiikawa.Window);
        _activeParticipants.Add(momonga.Window);

        int midX = (chiikawa.Position.X + momonga.Position.X) / 2;
        int midY = (chiikawa.Position.Y + momonga.Position.Y) / 2;

        int targetChiikawaX = midX - 60;
        int targetMomongaX = midX + 60;

        int pendingArrivals = 2;
        Action checkBothArrived = () =>
        {
            if (version != _convergenceVersion) return;

            pendingArrivals--;
            if (pendingArrivals <= 0)
            {
                static bool IsGone(CharacterWindow w) => w.IsShuttingDown || w.IsPetHidden || !w.IsLoaded;
                if (IsGone(chiikawa.Window) || IsGone(momonga.Window))
                {
                    CancelActiveInteraction();
                    return;
                }

                chiikawa.Position = new PetPoint(targetChiikawaX, midY);
                momonga.Position = new PetPoint(targetMomongaX, midY);
                ExecuteInteraction(chiikawa, momonga);
            }
        };

        chiikawa.Window.SmoothMoveTo(new PetPoint(targetChiikawaX, midY), checkBothArrived);
        momonga.Window.SmoothMoveTo(new PetPoint(targetMomongaX, midY), checkBothArrived);
    }

    private void ExecuteInteraction(PetCandidate chiikawa, PetCandidate momonga)
    {
        _isInteractionPlaying = true;
        _lastTriggerTime = DateTime.UtcNow;

        _activeParticipants.Clear();
        _activeParticipants.Add(chiikawa.Window);
        _activeParticipants.Add(momonga.Window);

        // Command both pets to enter interaction state (hide & pause)
        chiikawa.Window.EnterInteractionState();
        momonga.Window.EnterInteractionState();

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
                    chiikawa.Window.ExitInteractionState(reappearChiikawa);
                }
                catch (Exception ex)
                {
                    CrashLogger.Log(ex, "InteractionCoordinator.ExitChiikawa");
                }

                try
                {
                    momonga.Window.ExitInteractionState(reappearMomonga);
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
}
