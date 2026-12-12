using Godot;

namespace Meridian.Game;

/// Entry point. The screens are added in stage 2 of the port (see docs/superpowers/specs/2026-12-12-godot-port-design.md).
public partial class Main : Node
{
    public override void _Ready() => GD.Print("Meridian");
}
