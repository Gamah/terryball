using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The label floating over a podium, on a billboarded WorldPanel the lane and spawn builders place
/// (LookAtCamera, so it always reads).
/// </summary>
/// <remarks>
/// <para>ONE font size for every podium, set by the longest label (SETTINGS): signs sized to their own
/// labels would print the words at different sizes across the concourse. A WorldPanel lays out in
/// <see cref="PanelPixels"/> / 2 [SOURCE], 280 × 90 here, and SETTINGS at 32px is about 205 of that.
/// A longer label is drawn wider than its card rather than clipped, so it still has to fit.</para>
/// <para>The fill and the text follow the world theme. The border is the podium's identity colour
/// (blue LANE, purple BALL, …), which is wayfinding and so stays put whatever the theme. A podium
/// with nothing to tell apart passes an empty <see cref="Accent"/> and takes the theme: MORE, visited
/// once, would only crowd a palette that already has five hues.</para>
/// </remarks>
public sealed class StationSign : PaintOverlay
{
	/// <summary>The WorldPanel size every station sign is built at, and the world width it is scaled
	/// to. Here rather than at the two builders because the drawing is sized to them.</summary>
	public static readonly Vector2 PanelPixels = new( 560f, 180f );

	/// <summary>How wide (world units, before the caller's <c>cu</c> scale) a sign renders.</summary>
	public const float WorldWidth = 72f;

	/// <summary>The word on the sign — set by the builder after Create.</summary>
	public string Label { get; set; } = "";

	/// <summary>Border colour as CSS (<c>Color.Parse</c>), the podium's identity colour. Empty takes
	/// the world theme, resolved per draw so it follows a later theme change.</summary>
	public string Accent { get; set; } = "rgba(120,160,220,0.9)";

	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		var skin = Look.Theme;
		var border = string.IsNullOrEmpty( Accent ) ? skin.Accent : (Color.Parse( Accent ) ?? skin.Accent);
		var style = Look.Style( 32f, skin.Text, TextFlag.Center, 800, 1f );
		var text = panel.Measure( painter, Label, style );

		var w = text.x + 40f;
		var h = text.y + 16f;
		var card = new Rect( bounds.Center.x - w * 0.5f, bounds.Center.y - h * 0.5f, w, h );
		Look.Box( painter, card, skin.Bg, 14f, border, 3f );
		panel.DrawText( painter, card, Label, style );
	}
}
