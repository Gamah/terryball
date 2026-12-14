using System;
using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The colours one painted surface shares. Every themed panel draws with <see cref="Look.Theme"/>, read
/// per draw from <see cref="WorldTheme"/>, so a theme change shows on the next frame.
/// </summary>
public readonly record struct Skin(
	Color Bg,
	Color BgSolid,
	Color Border,
	Color Divider,
	Color Accent,
	Color AccentBg,
	Color Text,
	Color TextDim,
	Color TextFaint,
	Color Cell );

/// <summary>
/// Everything a painted panel draws with: the font, the skin, the fixed colours the game uses for
/// meaning (pin state, podium identity), and the shapes more than one panel draws.
/// </summary>
public static class Look
{
	/// <summary>The house face. A request: the engine falls back to another family if it is not
	/// installed, which is why text is measured rather than assumed.</summary>
	public const string Font = "Poppins";

	/// <summary>The world-theme skin, read now.</summary>
	public static Skin Theme => new(
		Bg: WorldTheme.Bg,
		BgSolid: WorldTheme.BgSolid,
		Border: WorldTheme.Border,
		Divider: WorldTheme.Divider,
		Accent: WorldTheme.Accent,
		AccentBg: WorldTheme.AccentBg,
		Text: WorldTheme.Text,
		TextDim: WorldTheme.TextDim,
		TextFaint: WorldTheme.TextFaint,
		Cell: WorldTheme.Cell );

	// ── Fixed colours ─────────────────────────────────────────────────────────
	// Not themed: each one means something (a pin's state, a podium, a mode) and has to keep meaning
	// it whatever the theme is.

	public static readonly Color Amber = Rgb( 241, 196, 15 );
	public static readonly Color LaneBlue = Rgb( 90, 160, 230 );
	public static readonly Color Purple = Rgb( 176, 125, 230 );
	public static readonly Color PracticePurple = Rgb( 176, 124, 214 );
	public static readonly Color Green = Rgb( 46, 204, 113 );
	public static readonly Color Red = Rgb( 192, 57, 43 );
	public static readonly Color Cyan = Rgb( 111, 211, 255 );
	public static readonly Color Teal = Rgb( 90, 200, 220 );
	public static readonly Color MeterBlue = Rgb( 90, 200, 255 );

	/// <summary>The near-black every unthemed modal and prompt is filled with.</summary>
	public static Color Ink( float alpha ) => Rgba( 8, 10, 16, alpha );

	/// <summary>White at <paramref name="alpha"/>.</summary>
	public static Color White( float alpha ) => new( 1f, 1f, 1f, alpha );

	public static Color Rgb( int r, int g, int b ) => new( r / 255f, g / 255f, b / 255f );

	public static Color Rgba( int r, int g, int b, float a ) => new( r / 255f, g / 255f, b / 255f, a );

	// ── Type ──────────────────────────────────────────────────────────────────

	/// <summary>A text style in the house face. <paramref name="weight"/> is the CSS weight.</summary>
	public static TextStyle Style( float size, Color color, TextFlag align = TextFlag.LeftTop, int weight = 400, float letterSpacing = 0f ) =>
		TextStyle.Default
			.WithFont( Font, size, weight )
			.WithColor( color )
			.WithAlignment( align )
			.WithLetterSpacing( letterSpacing );

	/// <summary>
	/// The size one line of text takes, <b>without a Painter</b>, in layout pixels — so a control
	/// can size itself as it is built rather than on its first draw.
	/// </summary>
	/// <remarks>A painted panel has no intrinsic size, so one that waits for its draw spends a frame at
	/// whatever its style says and a row of them jumps. The engine's measure hook is internal;
	/// <c>TextRendering.Scope.Measure</c> lays the text out through the cache a later draw reuses
	/// [SOURCE]. The draw re-measures and stays the authority.</remarks>
	public static Vector2 MeasureText( string text, float size, int weight = 400, float letterSpacing = 0f )
	{
		if ( string.IsNullOrEmpty( text ) || !(size > 0f) )
			return new Vector2( 0f, size );

		var scope = new TextRendering.Scope( text, Color.White, size, Font, weight ) { LetterSpacing = letterSpacing };
		var measured = scope.Measure();
		return new Vector2( MathF.Ceiling( measured.x ), MathF.Ceiling( MathF.Max( measured.y, size ) ) );
	}

	// ── Shapes ────────────────────────────────────────────────────────────────

	/// <summary>A filled rounded rect with an optional border.</summary>
	public static void Box( Painter painter, Rect rect, Color fill, float radius, Color border = default, float borderWidth = 0f )
	{
		painter.Fill = fill;
		painter.Stroke = borderWidth > 0f ? Stroke.Solid( border, borderWidth ) : Stroke.None;
		painter.Rect( rect, radius );
		painter.Stroke = Stroke.None;
	}

	/// <summary>A filled circle.</summary>
	public static void Dot( Painter painter, Vector2 centre, float radius, Color fill )
	{
		painter.Stroke = Stroke.None;
		painter.Fill = fill;
		painter.Circle( centre, radius );
	}

	/// <summary>A keycap: a light glyph on a translucent cap with a light border, which reads over any
	/// background. Returns its width.</summary>
	public static float KeyCap( PaintPanel panel, Painter painter, float x, float centreY, string key, float size = 13f )
	{
		var style = Style( size, Color.White, TextFlag.Center, 700 );
		var text = panel.Measure( painter, key, style );
		var rect = new Rect( x, centreY - (text.y + 2f) * 0.5f, text.x + 16f, text.y + 2f );
		Box( painter, rect, White( 0.16f ), 5f, White( 0.45f ), 1f );
		panel.DrawText( painter, rect, key, style );
		return rect.Width;
	}

	/// <summary>
	/// The walk-up prompt a podium shows while the player is in range and has not opened it:
	/// "Press E — <paramref name="label"/>", centred <c>64</c> px off the bottom of the screen.
	/// </summary>
	/// <remarks>Three runs measured and drawn side by side: a panel has no inline text flow, so the
	/// coloured key is its own run.</remarks>
	public static void Prompt( PaintPanel panel, Painter painter, Rect bounds, string label, Color key, Color fill, Color border, Color text )
	{
		var body = Style( 22f, text, TextFlag.LeftTop, 700 );
		var keyStyle = Style( 22f, key, TextFlag.LeftTop, 800 );
		var lead = "Press";
		var tail = $"— {label}";

		var space = panel.Measure( painter, "a a", body ).x - panel.Measure( painter, "aa", body ).x;
		var leadSize = panel.Measure( painter, lead, body );
		var keySize = panel.Measure( painter, "E", keyStyle );
		var tailSize = panel.Measure( painter, tail, body );

		var width = leadSize.x + space + keySize.x + space + tailSize.x;
		var height = MathF.Max( leadSize.y, keySize.y );
		var box = new Rect( bounds.Center.x - (width + 48f) * 0.5f, bounds.Bottom - 64f - (height + 20f), width + 48f, height + 20f );
		Box( painter, box, fill, 10f, border, 1f );

		var x = box.Left + 24f;
		var y = box.Top + 10f;
		panel.Line( painter, x, y, lead, body );
		x += leadSize.x + space;
		panel.Line( painter, x, y, "E", keyStyle );
		x += keySize.x + space;
		panel.Line( painter, x, y, tail, body );
	}

	/// <summary>Bounds inset by <paramref name="pad"/> on every side.</summary>
	public static Rect Inset( Rect rect, float pad ) => Inset( rect, pad, pad );

	/// <summary>Bounds inset by <paramref name="x"/> left and right and <paramref name="y"/> top and
	/// bottom.</summary>
	public static Rect Inset( Rect rect, float x, float y ) =>
		new( rect.Left + x, rect.Top + y, MathF.Max( 0f, rect.Width - x * 2f ), MathF.Max( 0f, rect.Height - y * 2f ) );
}
