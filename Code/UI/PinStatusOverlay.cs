using System;
using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// Top-left corner status stack: the pin-status rack (<see cref="PinRack"/>) and, under it, the ball
/// speed — the bowling-scale mph LATCHED as the ball crossed the throw line and held until the next
/// throw (<see cref="BallController.ThrowLineMph"/>), not the live velocity.
/// </summary>
/// <remarks>Only for a player joined to a lane: a lobby spectator gets no other lane's pins on their
/// screen.</remarks>
public sealed class PinStatusOverlay : PaintOverlay
{
	static readonly Color CardFill = Color.Black.WithAlpha( 0.36f );

	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		if ( !(TerryAvatar.Local( Scene )?.Joined ?? false) )
			return;

		var lane = Lane.ForLocalPlayer( Scene );
		var director = lane?.Director;
		var watching = director?.State == GameDirector.RoundState.Watching;
		var mph = lane?.Ball?.ThrowLineMph ?? 0f;

		const float pin = 26f;
		const float margin = 3f;
		var title = Look.Style( 20f, Color.White, TextFlag.CenterTop, 700 );
		var titleText = watching ? "WATCHING" : "PINS";
		var titleSize = panel.Measure( painter, titleText, title );
		var rack = PinRack.Size( pin, margin );

		// The speed line: SPEED, then the figure and its unit, or a dash before the first throw.
		var label = Look.Style( 12f, Look.White( 0.55f ), TextFlag.LeftBottom, 700, 1f );
		var figure = mph > 0.05f
			? Look.Style( 30f, Look.Cyan, TextFlag.LeftBottom, 800 )
			: Look.Style( 30f, Look.White( 0.35f ), TextFlag.LeftBottom, 800 );
		var unit = Look.Style( 13f, Look.White( 0.6f ), TextFlag.LeftBottom, 600 );
		var figureText = mph > 0.05f ? mph.ToString( "0.0" ) : "—";
		var labelSize = panel.Measure( painter, "SPEED", label );
		var figureSize = panel.Measure( painter, figureText, figure );
		var unitSize = mph > 0.05f ? panel.Measure( painter, "mph", unit ) : Vector2.Zero;
		var speedWidth = labelSize.x + 10f + figureSize.x + (unitSize.x > 0f ? 4f + unitSize.x : 0f);

		// Both cards share the wider one's width, as the column they sat in stretched them.
		var width = MathF.Max( MathF.Max( titleSize.x, rack.x ), speedWidth ) + 40f;
		var x = bounds.Left + 24f;
		var y = bounds.Top + 24f;

		var pinsCard = new Rect( x, y, width, 16f + titleSize.y + 12f + rack.y + 16f );
		Look.Box( painter, pinsCard, CardFill, 10f );
		panel.DrawText( painter, new Rect( x, y + 16f, width, titleSize.y ), titleText, title );
		PinRack.Draw( panel, painter, pinsCard.Center.x, y + 16f + titleSize.y + 12f, director, pin, margin, 12f );

		var speedCard = new Rect( x, pinsCard.Bottom + 10f, width, 12f + figureSize.y + 12f );
		Look.Box( painter, speedCard, CardFill, 10f );
		var baseline = speedCard.Top + 12f + figureSize.y;
		var sx = speedCard.Center.x - speedWidth * 0.5f;
		panel.DrawText( painter, new Rect( sx, baseline - labelSize.y - 4f, labelSize.x, labelSize.y ), "SPEED", label );
		sx += labelSize.x + 10f;
		panel.DrawText( painter, new Rect( sx, baseline - figureSize.y, figureSize.x, figureSize.y ), figureText, figure );
		sx += figureSize.x + 4f;
		if ( unitSize.x > 0f )
			panel.DrawText( painter, new Rect( sx, baseline - unitSize.y - 4f, unitSize.x, unitSize.y ), "mph", unit );
	}
}
