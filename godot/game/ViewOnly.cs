// The map of a finished match. The result page offers "View the map": the match opens again with the whole map shown and
// nothing to order, and one button at the top goes back to the result (which is not recorded a second time).
using System;
using Godot;
using Meridian.Core;

namespace Meridian.Game;

public partial class MatchScreen
{
    /// True for the map of a finished match, opened from its result page.
    public bool ViewOnly { get; init; }
    Button? viewBack;

    void BuildViewBack()
    {
        viewBack = Ui.Btn(T.result.backToResult, "primary", () => { Sfx.tap(); host.BackToResult(s); }, "view-back");
        AddChild(viewBack);
        // nothing to order: no unit sheet, turn button or hints
        bottom.Visible = false; sheetTab.Visible = false; elHint.Visible = false;
    }

    void PlaceViewBack(float W, float topH)
    {
        if (viewBack == null) return;
        var sz = viewBack.GetCombinedMinimumSize();
        viewBack.Size = sz; viewBack.Position = new Vector2((float)Math.Round((W - sz.X) / 2), topH + Ui.Px(12));
    }
}
