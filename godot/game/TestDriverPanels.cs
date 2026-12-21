// The scripted player's steps for the panels group (TestDriver.cs passes on any step it does not know):
//   breakdown                 every top-bar breakdown added up against the total it shows
//   richtip:<name>            the rich tip of a control, opened and locked at once (what it says and the words it links)
//   richword[:<entry>]        the tip of a linked word in the deepest tip up (the first, or the one for that entry)
//   richhold                  keeps every tip up, for pictures
//   victory                   the Realm panel's victory bars against the realms met
//   typein:<name>=<text>      types into a text box as a person would (the search boxes); submit:<name> presses Enter in it
//   treesearch:tech|trad|spell   which cards the tree's search leaves lit, and where the tree is scrolled
//   citypanel                 the city on the city panel, its lit range, and its last-built line
//   reports                   what the Reports panel lists against what the realm holds
//   pedia                     the encyclopedia's page and list;  pedialink[:<entry>]  follows a link in the page's text
//   pediaof:<name>            a right-click on a control (its encyclopedia page opens)
using System;
using System.Linq;
using Godot;
using Meridian.Core;

namespace Meridian.Game;

public partial class TestDriver
{
    string? PanelsStep(string cmd, string arg)
    {
        switch (cmd)
        {
            case "breakdown": return screen.BreakdownCheck();
            case "richtip":
            {
                var c = screen.FindChild(arg, true, false) as Control;
                if (c == null) return "NOT FOUND";
                return RichTipLayer.Cur?.ForceOpen(c) ?? "no tip layer";
            }
            case "richword": return RichTipLayer.Cur?.ForceWord(arg) ?? "no tip layer";
            case "richhold": RichTipLayer.Cur?.Hold(); return "held";
            case "victory": return screen.VictoryState();
            case "typein":
            {
                int eq = arg.IndexOf('=');
                string name = eq < 0 ? arg : arg[..eq], text = eq < 0 ? "" : arg[(eq + 1)..];
                if (screen.FindChild(name, true, false) is not LineEdit le) return "NOT FOUND";
                le.Text = text; le.EmitSignal(LineEdit.SignalName.TextChanged, text);
                return $"typed \"{text}\"";
            }
            case "submit":
            {
                if (screen.FindChild(arg, true, false) is not LineEdit le) return "NOT FOUND";
                le.EmitSignal(LineEdit.SignalName.TextSubmitted, le.Text);
                return "submitted";
            }
            case "treesearch": return screen.TreeSearchState(arg);
            case "citypanel": return screen.CityPanelState();
            case "reports": return screen.ReportsState();
            case "pedia": return screen.PediaState();
            case "pedialink": return screen.PediaFollow(arg);
            case "pediaof":
            {
                if (screen.FindChild(arg, true, false) is not Control c) return "NOT FOUND";
                var ev = new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true, Position = c.Size / 2, GlobalPosition = c.GetGlobalRect().GetCenter() };
                c.EmitSignal(Control.SignalName.GuiInput, ev);
                return screen.PediaState();
            }
        }
        return null;
    }
}
