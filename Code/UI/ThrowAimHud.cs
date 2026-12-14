using System.Linq;
using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The guided-throw ("Aim" mode) step meter at the bottom-centre of the screen (<see cref="AimMeter"/>),
/// drawn from the state the client-local <see cref="ThrowAimer"/> on the same object publishes. Once
/// the throw is away it freezes on the committed values, without the interaction hints, until the
/// ball crosses the throw line and the sequence tears down.
/// </summary>
/// <remarks>Drawn only: an interactive screen panel would put the engine in UI input mode and freeze
/// the ball camera.</remarks>
public sealed class ThrowAimHud : PaintOverlay
{
	static readonly AimMeter.Sizes Sizes = new()
	{
		Width = 460f, Background = 0.36f,
		TitleFont = 16f, TitleGap = 10f,
		GhostLabelWidth = 52f, GhostLabelFont = 10f, GhostTrack = 7f, GhostCaret = 4f,
		Track = 16f, Sweet = 4f, Caret = 6f, Glow = 8f,
		PipGap = 9f, PipsTop = 12f, Pip = 9f,
	};

	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		var aimer = Components.Get<ThrowAimer>();
		if ( aimer is null || !aimer.AimHudVisible )
			return;

		var committed = aimer.AimCommitted;
		var sweet = aimer.AimSweet01;
		var hint = committed
			? "Nice throw!"
			: (sweet >= 0f ? "Click / Space to set  ·  line up the tick (past it = overcooked)" : "Click / Space to set");
		var hints = committed
			? new[] { (hint, 12f, 10f) }
			: new[] { (hint, 12f, 10f), ("Right-click / Backspace to step back", 11f, 3f) };

		var state = new AimMeter.State(
			aimer.AimStepLabel,
			aimer.AimGhosts.Select( g => (g.Label, g.Caret01, g.HasCenter) ).ToList(),
			aimer.AimCaret01, sweet, aimer.AimTwoSided, aimer.AimStep, hints );

		var height = AimMeter.Height( panel, painter, state, Sizes );
		AimMeter.Draw( panel, painter, bounds.Center.x - Sizes.Width * 0.5f, bounds.Bottom - 48f - height, state, Sizes );
	}
}
