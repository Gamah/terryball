using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The announcer call-out: big text on a billboarded WorldPanel over the lane just in front of the
/// pins (<c>LaneBuilder.BuildAnnouncerCallout</c>). The director stamps each settled ball's call onto
/// <see cref="GameDirector.CalloutText"/> / <see cref="GameDirector.CalloutAt"/>; this shows it for
/// <see cref="DisplaySeconds"/> and fades it out over the last <see cref="FadeSeconds"/>.
/// </summary>
public sealed class AnnouncerCallout : PaintOverlay
{
	private const float DisplaySeconds = 3.0f;
	private const float FadeSeconds = 0.6f;

	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		var director = Lane.Of( this )?.Director;
		var text = director?.CalloutText ?? "";
		var age = director is null ? 999f : Time.Now - director.CalloutAt;
		if ( string.IsNullOrEmpty( text ) || age >= DisplaySeconds )
			return;

		using var _ = painter.Scope();
		painter.Opacity = age > DisplaySeconds - FadeSeconds ? (DisplaySeconds - age) / FadeSeconds : 1f;

		var style = Look.Style( 150f, Color.White, TextFlag.Center, 800 )
			.WithOutline( Color.Black.WithAlpha( 0.85f ), 6f )
			.WithShadow( Color.Black.WithAlpha( 0.9f ), 0f, 6f, 18f );
		panel.DrawText( painter, bounds, text, style );
	}
}
