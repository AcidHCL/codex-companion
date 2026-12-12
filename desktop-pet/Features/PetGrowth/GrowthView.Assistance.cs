using System;
using System.Windows;
using System.Windows.Controls;

namespace DesktopPet.PetGrowth;

internal sealed partial class GrowthView
{
    private readonly CheckBox _useModel, _autoFood, _autoWater, _autoNap;
    private readonly TextBlock _autoTitle;

    private CheckBox AutoOption(string key, string label, FreeCare kind) =>
        Toggle(key, label, on =>
        {
            if (_character.SelectedItem is SkinInfo skin) _module.SetAutomatic(skin.Id, kind, on);
        });

    private FrameworkElement AssistancePanel()
    {
        var box = new StackPanel();
        var tip = Label("ChatExamples", 13, "#405F47");
        tip.Text = L.T("聊天试试「你想吃什么」「看看背包」「给你买饭」。输入 /养成 查看指令。",
            "Try “What would you like to eat?”, “Show your bag” or “Buy a meal”. Type /care for commands.");
        tip.Margin = new Thickness(0, 0, 0, 10);
        box.Children.Add(tip);
        box.Children.Add(_useModel);
        var privacy = Label("ModelNotice", 12, "#526B56");
        privacy.Text = L.T("开启后，当前模型会收到角色设定、相关需求或心愿和最近一次养成事件。远程 Ollama 或 API 会将这些信息发往服务器，API 可能计费。",
            "Shares the persona, relevant need or wish and latest care event with the selected model. Remote Ollama or API providers receive these details. API usage may cost money.");
        privacy.Margin = new Thickness(0, 3, 0, 14);
        box.Children.Add(privacy);
        box.Children.Add(_autoTitle);
        box.Children.Add(_autoFood);
        box.Children.Add(_autoWater);
        box.Children.Add(_autoNap);
        return Identify(new Expander
        {
            Header = L.T("聊天照料与托管", "Care in chat & auto care"),
            Content = Surface(box), Foreground = Ui.Brush("#405F47"), FontSize = 13, Margin = new Thickness(4)
        }, "Assistance");
    }

    private void UpdateAssistance(SkinInfo skin)
    {
        _useModel.IsChecked = _module.ModelExpression;
        _autoTitle.Text = L.T($"{skin.Name} · 免费托管（满足度 ≤30）", $"{skin.Name} · Free auto care at 30 or below");
        var options = _module.AutomaticFor(skin.Id);
        _autoFood.IsChecked = options.HasFlag(FreeCare.Meal);
        _autoWater.IsChecked = options.HasFlag(FreeCare.Water);
        _autoNap.IsChecked = options.HasFlag(FreeCare.Nap);
    }
}
