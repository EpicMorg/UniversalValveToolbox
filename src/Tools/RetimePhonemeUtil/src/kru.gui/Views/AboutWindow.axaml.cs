namespace kru.gui.Views;

using EpicMorg.VGUI.Avalonia.Controls;
using kru.gui.Core;

public partial class AboutWindow : VguiWindow
{
    public AboutWindow()
    {
        this.InitializeComponent();

        var (version, name, copyright) = ApplicationInfoProvider.GetInfo();
        this.Title = $"{name} {version} ({BitnessProvider.BitnessName})";
        this.NameText.Text = $"{name} ({BitnessProvider.BitnessName})";
        this.VersionText.Text = version;
        this.CopyrightText.Text = $"Copyright © {copyright}";

        this.OkButton.Click += (_, _) => this.Close();
    }
}
