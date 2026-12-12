using System;
using System.Threading;
using System.Threading.Tasks;
using DesktopPet.PetGrowth;

namespace DesktopPet;

internal sealed partial class OllamaChatWindow
{
    // Share the existing cancellation and model lane with reactions. A real
    // user turn takes priority. No work credit, tools, browsing or memory.
    internal async Task<string?> GenerateCareLineAsync(GrowthProfile p, GrowthTopic topic,
        GrowthEvent? recent, bool automatic, CancellationToken ct)
    {
        if (_shutdown || _generating || _switching || _configuring || _sessionSwitching || _preparingImage ||
            VoiceInputBusy || ModelMemoryBusy || _conversation == null || _behaviorTask is { IsCompleted: false } ||
            _conversation.PersonaKey != p.SkinId || _settings.SkinId != p.SkinId ||
            _conversation.Endpoint != EndpointScope(_client.Endpoint) ||
            _model != ChatModelConnection.ActiveModel(_settings) || string.IsNullOrWhiteSpace(_model)) return null;
        if (automatic && (_userSendPending || IsVisible || _modelCallGate.CurrentCount == 0)) return null;
        var client = _client;
        string model = _model;
        string id = _conversation.Id;
        long revision = ModelConnectionRevision;
        bool english = L.IsEnglish;
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _lifetime.Token);
        _behaviorCancellation = linked;
        if (!automatic)
        {
            _generationCancellation = linked;
            _stop.IsEnabled = true;
        }
        bool Current() => !_shutdown && !_switching && !_sessionSwitching && !_configuring &&
            _settings.SkinId == p.SkinId && _conversation?.Id == id && _model == model &&
            revision == ModelConnectionRevision && ReferenceEquals(_client, client) && L.IsEnglish == english;
        async Task<string?> Request()
        {
            bool entered = false;
            try
            {
                await EnterForegroundModelLaneAsync(linked.Token);
                entered = true;
                if (!Current()) return null;
                return await GrowthExpression.GenerateAsync(client, model, p, topic, recent, linked.Token);
            }
            catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { return null; }
            finally { if (entered) _modelCallGate.Release(); }
        }
        try
        {
            _behaviorTask = Request();
            var result = await _behaviorTask;
            linked.Token.ThrowIfCancellationRequested();
            if (!Current()) throw new OperationCanceledException();
            return result;
        }
        finally
        {
            if (ReferenceEquals(_behaviorCancellation, linked)) _behaviorCancellation = null;
            if (ReferenceEquals(_generationCancellation, linked)) _generationCancellation = null;
        }
    }
}
