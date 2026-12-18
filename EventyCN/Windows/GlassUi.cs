using Dalamud.Interface.Utility;

namespace EventyCN.Windows;

/// <summary>
/// 轻量毛玻璃风格绘制辅助：仅使用 ImGui draw list 图元实现圆角、半透明、
/// 高光描边与弹簧动画，不依赖 shader、unsafe 代码或额外依赖。
/// </summary>
public sealed class GlassUi
{
    private const float WindowRounding = 18f;
    private const float ControlRounding = 9f;

    private static readonly Vector4 Text = new(0.95f, 0.96f, 1f, 0.95f);
    private static readonly Vector4 TextDim = new(0.80f, 0.85f, 0.93f, 0.74f);
    private static readonly Vector4 Accent = new(0.32f, 0.66f, 1f, 1f);
    private static readonly Vector4 PanelFill = new(0.10f, 0.13f, 0.19f, 0.86f);
    private static readonly Vector4 PanelInner = new(1f, 1f, 1f, 0.06f);
    private static readonly Vector4 Border = new(1f, 1f, 1f, 0.24f);

    private readonly Dictionary<uint, AnimState> states = [];
    private Vector2? dragStartWindowPos;

    public void PushWindowStyle()
    {
        var scale = ImGuiHelpers.GlobalScale;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, WindowRounding * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(20f, 16f) * scale);
    }

    public void PopWindowStyle() => ImGui.PopStyleVar(3);

    public void DrawGlassBackdrop()
    {
        var drawList = ImGui.GetWindowDrawList();
        var min = ImGui.GetWindowPos();
        var max = min + ImGui.GetWindowSize();
        var scale = ImGuiHelpers.GlobalScale;
        var rounding = WindowRounding * scale;
        var inset = MathF.Max(1f, 1.1f * scale);

        drawList.PushClipRect(min, max, false);
        drawList.AddRectFilled(min, max, ImGui.GetColorU32(PanelFill), rounding, ImDrawFlags.RoundCornersAll);
        drawList.AddRect(
            min + new Vector2(inset), max - new Vector2(inset),
            ImGui.GetColorU32(PanelInner),
            MathF.Max(0f, rounding - inset), ImDrawFlags.RoundCornersAll, 1f * scale);
        drawList.AddRect(
            min + new Vector2(inset), max - new Vector2(inset),
            ImGui.GetColorU32(Border),
            MathF.Max(0f, rounding - inset), ImDrawFlags.RoundCornersAll, 1.1f * scale);
        drawList.AddLine(
            new Vector2(min.X + rounding, min.Y + inset),
            new Vector2(max.X - rounding, min.Y + inset),
            ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.30f)), 1f * scale);
        drawList.PopClipRect();
    }

    /// <summary>绘制玻璃风格标题栏，返回是否点击了关闭按钮。</summary>
    public bool DrawTitle(string title)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var drawList = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        var size = new Vector2(MathF.Max(1f, ImGui.GetContentRegionAvail().X), 38f * scale);
        var max = min + size;

        var closeSize = new Vector2(22f * scale);
        var closeMin = new Vector2(max.X - closeSize.X, min.Y + ((size.Y - closeSize.Y) * 0.5f));
        var dragWidth = MathF.Max(1f, size.X - closeSize.X);

        // 拖动区与关闭区左右分开，避免两个 InvisibleButton 重叠导致关闭按钮无法被 hover/点击
        ImGui.InvisibleButton("##glass_title_drag", new Vector2(dragWidth, size.Y));
        var titleActive = ImGui.IsItemActive();
        if (titleActive)
        {
            if (ImGui.IsItemActivated())
                dragStartWindowPos = ImGui.GetWindowPos();

            if (dragStartWindowPos is { } start)
                ImGui.SetWindowPos(start + ImGui.GetMouseDragDelta(ImGuiMouseButton.Left));
        }
        else
        {
            dragStartWindowPos = null;
        }

        var textSize = ImGui.CalcTextSize(title);
        drawList.AddText(
            new Vector2(min.X + 10f * scale, min.Y + ((size.Y - textSize.Y) * 0.5f)),
            ImGui.GetColorU32(Text), title);

        ImGui.SetCursorScreenPos(closeMin);
        ImGui.InvisibleButton("##glass_title_close", closeSize);
        var closeHovered = ImGui.IsItemHovered();
        var closeClicked = ImGui.IsItemClicked(ImGuiMouseButton.Left);

        var crossAlpha = closeHovered ? 0.95f : 0.45f;
        var closeCentre = closeMin + (closeSize * 0.5f);
        var crossColour = ImGui.GetColorU32(new Vector4(1f, 0.62f, 0.62f, crossAlpha));
        var r = 4f * scale;
        drawList.AddLine(closeCentre + new Vector2(-r, -r), closeCentre + new Vector2(r, r), crossColour, 1.6f * scale);
        drawList.AddLine(closeCentre + new Vector2(r, -r), closeCentre + new Vector2(-r, r), crossColour, 1.6f * scale);

        ImGui.SetCursorScreenPos(new Vector2(min.X, max.Y));
        return closeClicked;
    }

    public bool GlassSegmented(string id, IReadOnlyList<string> labels, ref int selected, float height = 32f)
    {
        if (labels.Count == 0)
            return false;

        var scale = ImGuiHelpers.GlobalScale;
        var deltaTime = ImGui.GetIO().DeltaTime;
        var drawList = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        var size = new Vector2(MathF.Max(1f, ImGui.GetContentRegionAvail().X), height * scale);
        var max = min + size;
        var itemId = ImGui.GetID($"##glass_seg_{id}");
        selected = Math.Clamp(selected, 0, labels.Count - 1);

        ImGui.InvisibleButton($"##glass_seg_{id}", size);
        var hovered = ImGui.IsItemHovered();
        var changed = false;
        if (hovered && ImGui.IsItemClicked(ImGuiMouseButton.Left))
        {
            var localX = Math.Clamp(ImGui.GetIO().MousePos.X - min.X, 0f, size.X - 0.001f);
            var next = Math.Clamp((int)(localX / size.X * labels.Count), 0, labels.Count - 1);
            changed = next != selected;
            selected = next;
        }

        var state = GetState(itemId, selected);
        state.Hover.Target = hovered ? 1f : 0f;
        state.Select.Target = selected;
        state.Hover.Tick(deltaTime);
        state.Select.Tick(deltaTime);
        var hoverAmount = Math.Clamp(state.Hover.X, 0f, 1f);

        var rounding = MathF.Min(ControlRounding * scale, size.Y * 0.5f);
        drawList.AddRectFilled(
            min, max, ImGui.GetColorU32(new Vector4(0.07f, 0.09f, 0.14f, 0.62f)),
            rounding, ImDrawFlags.RoundCornersAll);
        drawList.AddRect(
            min, max, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.16f + (0.08f * hoverAmount))),
            rounding, ImDrawFlags.RoundCornersAll, 1f * scale);

        var padding = 3f * scale;
        var segmentWidth = (size.X - (padding * 2f)) / labels.Count;
        var shown = Math.Clamp(state.Select.X, 0f, labels.Count - 1f);
        var pillMin = new Vector2(min.X + padding + (segmentWidth * shown), min.Y + padding);
        var pillMax = new Vector2(pillMin.X + segmentWidth, max.Y - padding);
        var pillRounding = MathF.Max(3f * scale, rounding - padding);
        drawList.AddRectFilled(
            pillMin, pillMax, ImGui.GetColorU32(new Vector4(Accent.X, Accent.Y, Accent.Z, 0.42f)),
            pillRounding, ImDrawFlags.RoundCornersAll);
        drawList.AddRect(
            pillMin, pillMax, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.22f)),
            pillRounding, ImDrawFlags.RoundCornersAll, 1f * scale);

        for (var i = 0; i < labels.Count; i++)
        {
            var textSize = ImGui.CalcTextSize(labels[i]);
            var centreX = min.X + padding + (segmentWidth * (i + 0.5f));
            drawList.AddText(
                new Vector2(centreX - (textSize.X * 0.5f), min.Y + ((size.Y - textSize.Y) * 0.5f)),
                ImGui.GetColorU32(i == selected ? Text : TextDim), labels[i]);
        }

        return changed;
    }

    public bool GlassCheckbox(string id, string label, ref bool value)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var deltaTime = ImGui.GetIO().DeltaTime;
        var boxSize = 20f * scale;
        var rowHeight = MathF.Max(boxSize, ImGui.GetTextLineHeight() + (6f * scale));
        var rowSize = new Vector2(MathF.Max(1f, ImGui.GetContentRegionAvail().X), rowHeight);
        var itemId = ImGui.GetID($"##glass_cb_{id}");
        var min = ImGui.GetCursorScreenPos();

        ImGui.InvisibleButton($"##glass_cb_{id}", rowSize);
        var hovered = ImGui.IsItemHovered();
        var active = ImGui.IsItemActive();
        var clicked = hovered && ImGui.IsItemClicked(ImGuiMouseButton.Left);
        if (clicked)
            value = !value;

        var state = GetState(itemId, value ? 1f : 0f);
        state.Hover.Target = hovered ? 1f : 0f;
        state.Press.Target = active ? 1f : 0f;
        state.Select.Target = value ? 1f : 0f;
        state.Hover.Tick(deltaTime);
        state.Press.Tick(deltaTime);
        state.Select.Tick(deltaTime);

        var selectedAmount = Math.Clamp(state.Select.X, 0f, 1f);
        var hoverAmount = Math.Clamp(state.Hover.X, 0f, 1f);
        var pressAmount = Math.Clamp(state.Press.X, 0f, 1f);
        var centre = new Vector2(min.X + (boxSize * 0.5f), min.Y + (rowHeight * 0.5f));
        var half = new Vector2(boxSize * 0.5f * (1f - (0.06f * pressAmount)));

        DrawGlassBox(centre, half, 6f * scale, selectedAmount, hoverAmount, scale);

        if (!string.IsNullOrEmpty(label))
        {
            var textSize = ImGui.CalcTextSize(label);
            var drawList = ImGui.GetWindowDrawList();
            drawList.AddText(
                new Vector2(min.X + boxSize + (10f * scale), min.Y + ((rowHeight - textSize.Y) * 0.5f)),
                ImGui.GetColorU32(hovered ? Text : TextDim), label);
        }

        return clicked;
    }

    /// <summary>表格单元格内使用的紧凑玻璃复选框，只绘制方框本身。</summary>
    public bool GlassCheckboxInline(string id, ref bool value, float size = 18f)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var deltaTime = ImGui.GetIO().DeltaTime;
        var boxSize = size * scale;
        var rectSize = new Vector2(boxSize);
        var itemId = ImGui.GetID($"##glass_inline_{id}");
        var min = ImGui.GetCursorScreenPos();

        ImGui.InvisibleButton($"##glass_inline_{id}", rectSize);
        var hovered = ImGui.IsItemHovered();
        var active = ImGui.IsItemActive();
        var clicked = hovered && ImGui.IsItemClicked(ImGuiMouseButton.Left);
        if (clicked)
            value = !value;

        var state = GetState(itemId, value ? 1f : 0f);
        state.Hover.Target = hovered ? 1f : 0f;
        state.Press.Target = active ? 1f : 0f;
        state.Select.Target = value ? 1f : 0f;
        state.Hover.Tick(deltaTime);
        state.Press.Tick(deltaTime);
        state.Select.Tick(deltaTime);

        var selectedAmount = Math.Clamp(state.Select.X, 0f, 1f);
        var hoverAmount = Math.Clamp(state.Hover.X, 0f, 1f);
        var pressAmount = Math.Clamp(state.Press.X, 0f, 1f);
        var half = new Vector2(boxSize * 0.5f * (1f - (0.06f * pressAmount)));

        DrawGlassBox(min + (rectSize * 0.5f), half, 5f * scale, selectedAmount, hoverAmount, scale);
        return clicked;
    }

    private static void DrawGlassBox(
        Vector2 centre, Vector2 half, float rounding,
        float selectedAmount, float hoverAmount, float scale)
    {
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(
            centre - half, centre + half,
            ImGui.GetColorU32(new Vector4(0.08f, 0.10f, 0.15f, 0.68f)),
            rounding, ImDrawFlags.RoundCornersAll);
        if (selectedAmount > 0.02f)
        {
            var fillHalf = half * selectedAmount;
            drawList.AddRectFilled(
                centre - fillHalf, centre + fillHalf,
                ImGui.GetColorU32(new Vector4(Accent.X, Accent.Y, Accent.Z, 0.55f * selectedAmount)),
                MathF.Min(rounding, fillHalf.X), ImDrawFlags.RoundCornersAll);
        }
        drawList.AddRect(
            centre - half, centre + half,
            ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.28f + (0.20f * hoverAmount))),
            rounding, ImDrawFlags.RoundCornersAll, 1f * scale);

        if (selectedAmount > 0.05f)
        {
            var t = selectedAmount * scale;
            var tick = ImGui.GetColorU32(new Vector4(1f, 1f, 1f, selectedAmount));
            var p0 = centre + new Vector2(-5.5f, 0.5f) * t;
            var p1 = centre + new Vector2(-1.5f, 4.5f) * t;
            var p2 = centre + new Vector2(6f, -4.5f) * t;
            drawList.AddLine(p0, p1, tick, 2.2f * scale);
            drawList.AddLine(p1, p2, tick, 2.2f * scale);
        }
    }

    private AnimState GetState(uint id, float initialSelection)
    {
        if (!states.TryGetValue(id, out var state))
        {
            state = new AnimState(initialSelection);
            states.Add(id, state);
        }
        return state;
    }

    private sealed class AnimState
    {
        public Spring Hover = new(0f, 280f, 1f);
        public Spring Press = new(0f, 450f, 1f);
        public Spring Select;

        public AnimState(float initialSelection) => Select = new Spring(initialSelection, 320f, 0.78f);
    }

    private struct Spring
    {
        private readonly float stiffness;
        private readonly float damping;

        public float X;
        public float Velocity;
        public float Target;

        public Spring(float initial, float springStiffness, float dampingRatio)
        {
            X = initial;
            Target = initial;
            Velocity = 0f;
            stiffness = springStiffness;
            damping = dampingRatio * 2f * MathF.Sqrt(stiffness);
        }

        public void Tick(float deltaTime)
        {
            var dt = Math.Clamp(deltaTime, 0f, 1f / 30f);
            var steps = dt > (1f / 120f) ? 2 : 1;
            var step = dt / steps;
            for (var i = 0; i < steps; i++)
            {
                var force = (-stiffness * (X - Target)) - (damping * Velocity);
                Velocity += force * step;
                X += Velocity * step;
            }
        }
    }
}
