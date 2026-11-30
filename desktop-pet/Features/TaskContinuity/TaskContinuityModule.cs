using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using DesktopPet.WorkCompanion;

namespace DesktopPet.TaskContinuity;

// Decorates the existing observation/model lane. This module never samples a window itself.
internal sealed class TaskContinuityModule : IWorkContextExtension, ITaskContinuityChat, ITaskContinuitySettingsHost, IDisposable
{
    private sealed record Visit(ContinuityScope Scope, ContinuityScene Scene, string Id);
    private sealed record Offer(Visit Visit, ContinuityItem Item, string RequestKey);
    private const string Prefix = "resume-task:";
    private static readonly TimeSpan ChatSceneLifetime = TimeSpan.FromMinutes(5);
    private readonly DesktopSettings _settings;
    private readonly IWorkContextExtension? _screen;
    private readonly Lazy<TaskContinuityStore> _store;
    private readonly TaskContinuityOptionsStore _options;
    private readonly Func<DateTimeOffset> _now;
    private readonly WorkResidentRequest? _testRequest;
    private readonly PetWindow? _pet;
    private OllamaChatWindow? _chat;
    private ContinuityScope _selectedScope;
    private WorkCompanionOptions _companion = new();
    private Visit? _visit;
    private Offer? _offer;
    private DateTimeOffset _lastExternalSample;
    private DateTimeOffset _nextStoreRetry;
    private long _generation;
    private bool _paused, _disposed;

    internal TaskContinuityModule(PetWindow pet, IWorkContextExtension? screen) : this(pet.Settings, screen)
    {
        _pet = pet;
        _pet.SettingsChanged += RefreshScope;
    }

    internal TaskContinuityModule(DesktopSettings settings, IWorkContextExtension? screen,
        TaskContinuityOptionsStore? options = null, TaskContinuityStore? store = null,
        Func<DateTimeOffset>? now = null, WorkResidentRequest? modelRequest = null)
    {
        _settings = settings;
        _selectedScope = Scope;
        _screen = screen;
        _options = options ?? new TaskContinuityOptionsStore();
        _store = new(() => store ?? new TaskContinuityStore());
        _now = now ?? (() => DateTimeOffset.UtcNow);
        _testRequest = modelRequest;
        Enabled = _options.Load();
        ScreenTasksEnabled = _options.LoadScreenTasks();
        if (_screen != null) _screen.Invalidated += ForwardInvalidation;
    }

    public bool Enabled { get; private set; }
    public bool ScreenTasksEnabled { get; private set; }
    public bool ScreenUnderstandingAvailable => _screen != null;
    public bool WindowTitlesEnabled => _companion.IncludeWindowTitles;
    bool ITaskContinuityChat.Enabled => Active;
    public bool WorkCompanionEnabled => _companion.Enabled && _companion.ObserveApplications && !_paused &&
        (_companion.WorkEnabled || _companion.GameEnabled || _companion.MediaEnabled || _companion.DailyEnabled);
    private bool Active => !_disposed && Enabled && WorkCompanionEnabled;
    private ContinuityScope Scope => ContinuityScope.From(
        ChatModelConnection.Scope(ChatModelConnection.ActiveEndpoint(_settings), _settings.UseChatApi), _settings.SkinId);
    public event Action? Changed;
    public event Action? Invalidated;
    public bool HasExplicitRequest => _screen?.HasExplicitRequest == true;
    public TimeSpan ResponseTimeout => _screen?.ResponseTimeout ?? OllamaWorkReactionPlanner.Timeout;
    internal FrameworkElement CreateSettingsView() => new TaskContinuitySettingsView(this);

    internal void AttachChat(OllamaChatWindow chat)
    {
        if (ReferenceEquals(_chat, chat)) return;
        if (_chat != null) { _chat.ModelSelectionChanged -= RefreshScope; _chat.TaskContinuityChat = null; }
        _chat = chat;
        chat.TaskContinuityChat = this;
        chat.ModelSelectionChanged += RefreshScope;
        RefreshScope();
    }

    private void RefreshScope()
    {
        var current = Scope;
        if (_selectedScope == current) return;
        _selectedScope = current;
        ForgetScene();
        ForwardInvalidation();
        Changed?.Invoke();
    }

    public void Configure(WorkCompanionOptions options, bool paused)
    {
        _companion = options;
        _paused = paused;
        ForgetScene();
        _screen?.Configure(options, paused);
        Changed?.Invoke();
    }

    public void SetEnabled(bool enabled)
    {
        if (_disposed || Enabled == enabled) return;
        _options.Save(enabled);
        Enabled = enabled;
        ForgetScene();
        ForwardInvalidation();
        Changed?.Invoke();
    }

    public IReadOnlyList<ContinuityItem> GetItems() => _store.Value.List(Scope);

    public void SetScreenTasksEnabled(bool enabled)
    {
        if (_disposed || enabled == ScreenTasksEnabled) return;
        _options.SaveScreenTasks(enabled);
        ScreenTasksEnabled = enabled;
        ++_generation;
        ForwardInvalidation();
        Changed?.Invoke();
    }

    public bool UpdateItem(string id, ContinuityFeedback feedback) =>
        NotifyMutation(_store.Value.SetState(Scope, id, feedback, _now(), _visit?.Id));

    public bool RemoveItem(string id) => NotifyMutation(_store.Value.Remove(Scope, id));

    private bool NotifyMutation(bool changed)
    {
        if (!changed) return false;
        ++_generation;
        _offer = null;
        ForwardInvalidation();
        Changed?.Invoke();
        return true;
    }

    public void ObserveScene(WorkObservation observation)
    {
        _screen?.ObserveScene(observation);
        if (!Active) return;
        if (observation.IsOwnApp)
        {
            // Even a long chat is part of the visit. PrepareTask separately expires its scene anchor.
            return;
        }
        bool activityAllowed = observation.Activity switch
        {
            WorkActivity.Work => _companion.WorkEnabled, WorkActivity.Game => _companion.GameEnabled,
            WorkActivity.Media => _companion.MediaEnabled, _ => _companion.DailyEnabled
        };
        if (!observation.IsAvailable || !activityAllowed || observation.IsFullscreen && _companion.QuietFullscreen ||
            observation.IdleFor >= WorkTriggerPolicy.AwayTime || string.IsNullOrWhiteSpace(observation.WindowKey))
        {
            ForgetScene();
            return;
        }
        var scene = ContinuityScene.From(observation.App, _companion.IncludeWindowTitles ? observation.WindowTitle : null);
        if (scene == null) { ForgetScene(); return; }
        var scope = Scope;
        if (_visit == null || _visit.Scope != scope || _visit.Scene.Key != scene.Key)
        {
            _visit = new(scope, scene, Guid.NewGuid().ToString("N"));
            _offer = null;
        }
        _lastExternalSample = observation.At;
    }

    public Func<bool>? PrepareTask(ContinuityScope scope, string conversationId, string summary)
    {
        var visit = _visit;
        if (!Active || visit == null || scope != Scope || scope != visit.Scope ||
            _now() - _lastExternalSample > ChatSceneLifetime) return null;
        long generation = _generation;
        return () =>
        {
            if (!Active || generation != _generation || scope != Scope) return false;
            bool saved = _store.Value.Remember(scope, visit.Scene, summary, visit.Id, _now());
            if (saved) Changed?.Invoke();
            return saved;
        };
    }

    public bool HasFeedbackTarget(ContinuityScope scope, string conversationId, long lastTurnSequence) =>
        !_disposed && Enabled && scope == Scope && _store.Value.HasFeedbackTarget(scope, conversationId, lastTurnSequence);

    public bool ApplyFeedback(ContinuityScope scope, string conversationId, long lastTurnSequence, ContinuityFeedback feedback) =>
        !_disposed && Enabled && scope == Scope && NotifyMutation(_store.Value.ApplyFeedback(scope, conversationId,
            feedback, _visit?.Id ?? Guid.NewGuid().ToString("N"), _now(), lastTurnSequence));

    public Task<WorkActivity?> RecallActivityAsync(WorkObservation observation, CancellationToken ct) =>
        _screen?.RecallActivityAsync(observation, ct) ?? Task.FromResult<WorkActivity?>(null);

    public string? RequestContext(WorkObservation observation)
    {
        string? screenKey = _screen?.RequestContext(observation);
        if (screenKey != null && HasExplicitRequest) return screenKey;
        var visit = _visit;
        if (!Active || visit == null || observation.IsOwnApp || !observation.IsAvailable || Scope != visit.Scope || _now() < _nextStoreRetry)
            return screenKey;
        ContinuityItem? item;
        try { item = _store.Value.FindReminder(visit.Scope, visit.Scene, visit.Id, _now()); }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex))
        {
            // Keep screen understanding and ordinary companionship available during a storage failure.
            _nextStoreRetry = _now().AddMinutes(1);
            _offer = null;
            LifecycleLog.RecordException(LifecycleEvent.ChatStorageFailure, ex);
            return screenKey;
        }
        if (item == null) { _offer = null; return screenKey; }
        // If the selected model is briefly unavailable, allow another attempt after the usual cooldown.
        long bucket = _now().ToUnixTimeSeconds() / (60 * Math.Max(3, _companion.CooldownMinutes));
        string key = $"{Prefix}{visit.Id}:{item.Id}:{item.Version}:{bucket}";
        _offer = new(visit, item, key);
        return key;
    }

    public bool IsExplicitRequest(WorkReactionCandidate candidate) => _screen?.IsExplicitRequest(candidate) == true;

    public async Task<WorkReactionReply?> GenerateAsync(IOllamaClient client, string model, string persona,
        WorkReactionCandidate candidate, Func<WorkReactionCandidate, Task<WorkReactionReply?>> fallback, CancellationToken ct)
    {
        if (candidate.ContextRequestKey?.StartsWith(Prefix, StringComparison.Ordinal) != true)
            return await GenerateOtherReactionAsync(client, model, persona, candidate, fallback, ct);
        var offer = _offer;
        if (offer == null || offer.RequestKey != candidate.ContextRequestKey || !IsCurrent(offer)) return null;
        bool english = L.IsEnglish;
        var request = _testRequest ?? ((string selected, string instruction, string source, CancellationToken token) =>
            BackgroundModelRequests.GenerateTextAsync(client, selected, instruction, source, token,
                requireWholeSource: true, onSubmit: CompanionDiagnostics.ModelRequestStarted));
        string? question = await TaskReminderQuestion.GenerateAsync(request, model, persona, offer.Item.Summary, english, ct);
        ct.ThrowIfCancellationRequested();
        if (question == null || !IsCurrent(offer) || candidate.ExpiresAt <= _now()) return null;
        return new WorkReactionReply(question, null)
        {
            EventSummary = english ? "The user returned to a scene with an unfinished task." : "用户回到了有一项事情没做完的场景。",
            CanPresent = () => IsCurrent(offer),
            OnShown = (chatId, sequence) =>
            {
                try
                {
                    if (_store.Value.MarkShown(offer.Visit.Scope, offer.Item, offer.Visit.Scene, offer.Visit.Id, chatId, _now(), sequence))
                        Changed?.Invoke();
                }
                catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { LifecycleLog.RecordException(LifecycleEvent.ChatStorageFailure, ex); }
            }
        };
    }

    private bool IsCurrent(Offer offer) => Active && _visit == offer.Visit && Scope == offer.Visit.Scope &&
        _store.Value.IsEligible(offer.Visit.Scope, offer.Item, offer.Visit.Scene, offer.Visit.Id, _now());

    private async Task<WorkReactionReply?> GenerateOtherReactionAsync(IOllamaClient client, string model, string persona,
        WorkReactionCandidate candidate, Func<WorkReactionCandidate, Task<WorkReactionReply?>> fallback, CancellationToken ct)
    {
        if (_screen == null) return await fallback(candidate);
        var visit = _visit;
        long generation = _generation;
        bool eligible = Active && ScreenTasksEnabled && visit != null && visit.Scope == Scope;
        var reply = await _screen.GenerateAsync(client, model, persona, candidate with { AllowTaskHint = eligible }, fallback, ct);
        ct.ThrowIfCancellationRequested();
        if (!eligible || visit == null || reply is not { ContextOnly: false, UnfinishedTask: { } summary, TaskEvidenceKey: { } key } ||
            string.IsNullOrWhiteSpace(reply.Text)) return reply;
        return reply with
        {
            OnShown = (chatId, sequence) =>
            {
                reply.OnShown?.Invoke(chatId, sequence);
                if (!Active || !ScreenTasksEnabled || _generation != generation || _visit != visit || Scope != visit.Scope) return;
                try
                {
                    if (_store.Value.Remember(visit.Scope, visit.Scene, summary, visit.Id, _now(), key)) Changed?.Invoke();
                }
                catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { LifecycleLog.RecordException(LifecycleEvent.ChatStorageFailure, ex); }
            }
        };
    }

    public void FinishCandidate(WorkReactionCandidate candidate, bool accepted)
    {
        if (candidate.ContextRequestKey?.StartsWith(Prefix, StringComparison.Ordinal) != true)
            _screen?.FinishCandidate(candidate, accepted);
    }

    private void ForgetScene() { ++_generation; _visit = null; _offer = null; }
    private void ForwardInvalidation() => Invalidated?.Invoke();
    public void HostContextChanged()
    {
        // Refreshing the host/model does not mean the user left the project.
        // Revoke in-flight prompts while keeping a same-scope snooze on this visit.
        ++_generation;
        _offer = null;
        if (_visit is { } visit && visit.Scope != Scope) _visit = null;
        _screen?.HostContextChanged();
        Changed?.Invoke();
    }
    public void ClearTransientState()
    {
        ForgetScene();
        _screen?.ClearTransientState();
        Changed?.Invoke();
    }
    public void Dispose()
    {
        _disposed = true;
        if (_pet != null) _pet.SettingsChanged -= RefreshScope;
        if (_chat != null) { _chat.ModelSelectionChanged -= RefreshScope; _chat.TaskContinuityChat = null; _chat = null; }
        if (_screen != null) _screen.Invalidated -= ForwardInvalidation;
        ForgetScene();
        if (_store.IsValueCreated) _store.Value.Dispose();
    }
}
