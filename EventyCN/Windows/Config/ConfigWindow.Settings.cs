namespace EventyCN.Windows.Config;

public partial class ConfigWindow
{
    private void Settings()
    {
        var changed = false;

        changed |= Glass.GlassCheckbox("show_dtr", "显示服务器栏", ref Plugin.Configuration.ShowDtrEntry);
        changed |= Glass.GlassCheckbox("short_version", "使用简短版本", ref Plugin.Configuration.UseShortVersion);
        changed |= Glass.GlassCheckbox("hide_empty", "无活动时隐藏", ref Plugin.Configuration.HideForZeroEvents);

        ImGui.Spacing();
        ImGui.TextDisabled("点击活动标签中的条目可打开对应活动页面。");

        if (changed)
        {
            Plugin.Configuration.Save();
            Plugin.ServerBar.Refresh();
        }
    }
}
