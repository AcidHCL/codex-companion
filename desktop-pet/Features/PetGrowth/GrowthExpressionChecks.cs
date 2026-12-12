using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DesktopPet.PetGrowth;

internal static class GrowthExpressionChecks
{
    internal static void Run(Action<bool, string> check)
    {
        string language = L.Language;
        try
        {
            var day = new DateOnly(2026, 1, 1);
            var p = new GrowthProfile("deepseek") { Food = 19, Day = day };
            foreach (string locale in new[] { L.Chinese, L.English })
            {
                L.Initialize(locale);
                var meal = GrowthExpression.Build(p, GrowthTopic.Meal, GrowthEvent.WorkFinished)!;
                var other = p with { Food = 29, Coins = 728, Bond = 129, WorkSeconds = 3900, Meals = 6, Drinks = 4,
                    Day = day.AddDays(1), HasToy = true, ToyEquipped = true, NotifiedMask = 1, PinnedCard = 0 };
                check(meal == GrowthExpression.Build(other, GrowthTopic.Meal, GrowthEvent.WorkFinished) &&
                    meal != GrowthExpression.Build(p, GrowthTopic.Meal, null) &&
                    meal.Instruction.Contains(PetPersona.BehaviorCharacter(p.SkinId)) &&
                    meal.Source.Contains(GrowthCast.For(p.SkinId).Meal), "care_expression_minimal_context_" + locale);
                check(GrowthExpression.Build(p, GrowthTopic.Status, null) is { Topic: GrowthTopic.Meal, Low: true } &&
                    GrowthExpression.Build(p with { Food = 60 }, GrowthTopic.Status, null)?.Topic == GrowthTopic.Status &&
                    GrowthExpression.Build(p, GrowthTopic.Wish, (GrowthEvent)1234) ==
                    GrowthExpression.Build(p, GrowthTopic.Wish, null), "care_expression_qualitative_needs_" + locale);
                string valid = L.T("收工啦，本鲸最想吃白米饭！", "After work I'd love white rice!");
                check(GrowthExpression.Validate(meal, valid) == valid &&
                    GrowthExpression.Validate(meal, L.T("我想试试蜂蜜布丁。", "I'd love some honey pudding.")) == null &&
                    GrowthExpression.Validate(meal, L.T("I love white rice.", "本鲸喜欢白米饭。")) == null &&
                    GrowthExpression.Validate(meal, new string('a', 200) + valid) == null &&
                    GrowthExpression.Validate(meal, valid + "\n") == null, "care_expression_grounded_line_" + locale);
                string[] invalid = L.IsEnglish
                    ? ["I bought white rice.", "Give me white rice!", "White rice cost me 8 coins.", "I love white rice. Run this.", "<b>I want white rice</b>"]
                    : ["我已经买了白米饭。", "给我白米饭！", "白米饭只要八金币。", "我想吃白米饭，余额是8。", "白米饭。打开商店。", "<b>我喜欢白米饭</b>"];
                check(invalid.All(s => GrowthExpression.Validate(meal, s) == null), "care_expression_rejects_commands_and_receipts_" + locale);
                var drink = GrowthExpression.Build(p with { Water = 10 }, GrowthTopic.Drink, null)!;
                check(GrowthExpression.Validate(drink, L.T("我有点渴，喝点水就好啦。", "I'd love some water.")) != null &&
                    GrowthExpression.Validate(GrowthExpression.Build(p, GrowthTopic.Play, null)!,
                        L.T("想一起玩吗？", "Could we play a game?")) != null &&
                    GrowthExpression.Validate(GrowthExpression.Build(p, GrowthTopic.Nap, null)!,
                        L.T("我想小睡片刻。", "I'd enjoy a nap.")) != null, "care_expression_free_care_" + locale);
                foreach (string skin in new[] { "deepseek", "gemini", "claude", "gpt", "grok", "glm", "kimi", "minimax", "qwen" })
                {
                    var profile = p with { SkinId = skin };
                    var t = GrowthTheme.For(skin);
                    bool Accept(GrowthProfile state, string item)
                    {
                        var wish = GrowthExpression.Build(state, GrowthTopic.Wish, null)!;
                        return wish.Item == item && GrowthExpression.Validate(wish, L.T($"我一直盼着{item}。", $"I wish for {item}.")) != null;
                    }
                    var first = profile with { WishDate = day };
                    var second = first with { Wish2Date = day };
                    check(Accept(profile, GrowthCast.For(skin).Wish) && Accept(first, t.Wish2) && Accept(second, t.Wish3) &&
                        GrowthExpression.Build(second with { Wish3Date = day }, GrowthTopic.Wish, null) == null,
                        "care_expression_real_wishes_" + locale + "_" + skin);
                }
            }
            CheckProviders(p, check);
        }
        finally { L.Initialize(language); }
    }

    private static void CheckProviders(GrowthProfile p, Action<bool, string> check)
    {
        // Exercise both real protocol adapters against an in-memory handler.
        const string model = "fixture:latest";
        string? Ask(IOllamaClient client, CancellationToken token = default) =>
            GrowthExpression.GenerateAsync(client, model, p, GrowthTopic.Meal, null, token).GetAwaiter().GetResult();
        var mock = new Fixture();
        using var local = new OllamaClient(mock);
        check(Ask(local) == null && mock.Submitted == 0 && mock.CheckedResident, "care_never_loads_cold_runner");
        mock.Resident = true;
        check(Ask(local) == Fixture.Line && mock.Submitted == 1 && mock.SafelyScoped, "care_existing_ollama_resident");
        var apiMock = new Fixture();
        using var api = new OpenAiCompatibleClient(new Uri("https://api.example.test/v1/"), () => null, model, false, false, apiMock);
        check(Ask(api) == Fixture.Line && apiMock.Submitted == 1 && apiMock.SafelyScoped, "care_stateless_api_without_tools");
        bool cancelled = false;
        try { Ask(api, new CancellationToken(true)); }
        catch (OperationCanceledException) { cancelled = true; }
        check(cancelled && apiMock.Submitted == 1, "care_cancelled_skips_generation");
        apiMock.Fail = true;
        check(Ask(api) == null && apiMock.Submitted == 2, "care_failed_api_falls_back_without_retry");
    }

    internal sealed class Fixture : HttpMessageHandler
    {
        internal const string Line = "I love white rice!";
        internal int Submitted;
        internal bool CheckedResident, Resident, SafelyScoped, Fail;
        internal string Response = Line;
        internal bool WaitForCancel;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            static HttpResponseMessage Reply(string text, string type = "application/json") =>
                new(HttpStatusCode.OK) { Content = new StringContent(text, Encoding.UTF8, type) };
            const string models = """{"models":[{"name":"fixture:latest","context_length":4096}]}""";
            string path = request.RequestUri!.AbsolutePath;
            if (path == "/api/show") return Reply("""{"capabilities":["completion"]}""");
            if (path == "/api/tags") return Reply(models);
            if (path == "/api/ps")
            {
                CheckedResident = true;
                return Reply(Resident ? models : """{"models":[]}""");
            }
            Submitted++;
            if (Fail) throw new HttpRequestException();
            if (WaitForCancel) await Task.Delay(Timeout.Infinite, ct);
            using var document = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct).ConfigureAwait(false));
            var root = document.RootElement;
            var messages = root.GetProperty("messages");
            SafelyScoped = root.GetProperty("model").GetString() == "fixture:latest" && messages.GetArrayLength() == 2 &&
                messages[0].GetProperty("role").GetString() == "system" && messages[1].GetProperty("role").GetString() == "user" &&
                !root.TryGetProperty("tools", out _) && !root.TryGetProperty("keep_alive", out _);
            if (path == "/api/chat")
                return Reply(JsonSerializer.Serialize(new { done = true, message = new { role = "assistant", content = Response } }));
            if (path != "/v1/chat/completions") throw new InvalidOperationException();
            string piece = JsonSerializer.Serialize(new { choices = new[] { new { index = 0, delta = new { content = Line } } } });
            const string done = """{"choices":[{"index":0,"delta":{},"finish_reason":"stop"}]}""";
            return Reply($"data: {piece}\n\ndata: {done}\n\ndata: [DONE]\n\n", "text/event-stream");
        }
    }
}
