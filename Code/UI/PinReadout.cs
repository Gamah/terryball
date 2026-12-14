using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The big pin readout: a lane-width board above the backstop facing the bowler, so the leave reads
/// from the approach. The corner <see cref="PinStatusOverlay"/>'s title and rack (<see cref="PinRack"/>),
/// scaled up to fill a WorldPanel.
/// </summary>
public sealed class PinReadout : PaintOverlay
{
	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		Look.Box( painter, bounds, WorldTheme.Bg, 24f, Look.Rgba( 90, 150, 220, 0.45f ), 6f );

		var director = Lane.Of( this )?.Director;
		var title = director?.State == GameDirector.RoundState.Watching ? "WATCHING" : "PINS";
		var style = Look.Style( 90f, Color.White, TextFlag.CenterTop, 700 );
		var titleH = panel.Measure( painter, title, style ).y;

		const float pin = 116f;
		const float margin = 13f;
		var rack = PinRack.Size( pin, margin );
		var top = bounds.Center.y - (titleH + 30f + rack.y) * 0.5f;

		panel.DrawText( painter, new Rect( bounds.Left, top, bounds.Width, titleH ), title, style );
		PinRack.Draw( panel, painter, bounds.Center.x, top + titleH + 30f, director, pin, margin, 54f );
	}
}
