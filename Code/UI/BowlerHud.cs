using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The local bowler's escape hatch while riding the ball: a button-styled prompt for G, which ends
/// the turn and drops them back at the settee if the director gets wedged mid-turn. Top-right because
/// it is a modal prompt, unlike the persistent keycaps in <see cref="HudHints"/>.
/// </summary>
/// <remarks>Drawn, never clickable: an interactive screen panel puts the engine in UI input mode while
/// aiming, which zeroes AnalogLook and freezes the ball camera [SOURCE]. The action is the G key
/// (<see cref="GameDirector"/>).</remarks>
public sealed class BowlerHud : PaintOverlay
{
	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		if ( !(Lane.ForLocalPlayer( Scene )?.Director?.LocalIsBowling ?? false) )
			return;

		var keyStyle = Look.Style( 14f, Color.Black.WithAlpha( 0.8f ), TextFlag.Center, 700 );
		var labelStyle = Look.Style( 17f, Color.White, TextFlag.LeftCenter, 600 );
		var key = panel.Measure( painter, "G", keyStyle );
		var label = panel.Measure( painter, "Exit ball", labelStyle );

		var capW = key.x + 16f;
		var capH = key.y + 2f;
		var innerH = System.MathF.Max( capH, label.y );
		var width = 16f + capW + 10f + label.x + 16f;
		var box = new Rect( bounds.Right - 24f - width, bounds.Top + 24f, width, innerH + 20f );
		Look.Box( painter, box, Look.Rgba( 120, 30, 30, 0.78f ), 8f, Look.Rgba( 255, 180, 180, 0.5f ), 1f );

		var cap = new Rect( box.Left + 16f, box.Center.y - capH * 0.5f, capW, capH );
		Look.Box( painter, cap, Look.White( 0.85f ), 5f );
		panel.DrawText( painter, cap, "G", keyStyle );
		panel.DrawText( painter, new Rect( cap.Right + 10f, box.Top, label.x, box.Height ), "Exit ball", labelStyle );
	}
}
