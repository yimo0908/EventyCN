using Dalamud.Interface.Windowing;
using EventyCN.Windows;

namespace EventyCN.Windows.Config;

public partial class ConfigWindow : Window, IDisposable
{
    private readonly Plugin Plugin;
    private readonly GlassUi Glass = new();
    private int selectedTab;

    public ConfigWindow(Plugin plugin) : base(
        "EventyCN##EventyCN",
        ImGuiWindowFlags.NoTitleBar |
        ImGuiWindowFlags.NoBackground |
        ImGuiWindowFlags.NoCollapse)
    {
        Plugin = plugin;
        IsOpen = false;

        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(320, 240),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue)
        };

        AllowBackgroundBlur = false;
        BgAlpha = 0f;
    }

    public void Dispose() { }

    public override void PreDraw()
    {
        Glass.PushWindowStyle();
    }

    public override void PostDraw()
    {
        Glass.PopWindowStyle();
    }

    public override void Draw()
    {
        Glass.DrawGlassBackdrop();

        if (Glass.DrawTitle("EventyCN"))
            IsOpen = false;

        ImGui.Spacing();
        Glass.GlassSegmented("config_tabs", ["活动", "设置"], ref selectedTab, 32f);
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        if (selectedTab == 0)
            Completed();
        else
            Settings();
    }
}
