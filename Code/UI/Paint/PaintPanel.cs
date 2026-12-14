using System;
using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// A panel with no stylesheet that draws its whole content in <see cref="Paint"/>. It fills its
/// parent, and <see cref="Paint"/> works in the panel's LAYOUT pixels — the unit its
/// <see cref="Panel.Style"/> is written in — whatever the screen's resolution (docs/painting.md).
/// </summary>
/// <remarks>
/// The engine decides a panel draws by walking the type's bases for an <c>OnDraw</c> override
/// (<c>Systems/UI/Panel/Panel.Render.cs</c>), so declaring it here covers every subclass.
/// </remarks>
public abstract class PaintPanel : Panel
{
	protected PaintPanel()
	{
		Style.Width = Length.Percent( 100 );
		Style.Height = Length.Percent( 100 );

		// Positioned, so it lays out its own absolutely-positioned children: a static panel hands them
		// up to the nearest positioned ancestor (Sandbox.Layout FlexLayout, the CSS containing-block
		// rule). Without offsets this is otherwise identical to static.
		Style.Position = PositionMode.Relative;
	}

	/// <summary>Device pixels per layout pixel: a ScreenPanel's is the viewport height over 1080, a
	/// WorldPanel's is 2.</summary>
	public float Scale => ScaleToScreen > 0f ? ScaleToScreen : 1f;

	public sealed override void OnDraw( Painter painter )
	{
		var scale = Scale;
		if ( scale == 1f )
		{
			Paint( painter, painter.Bounds );
			return;
		}

		using var _ = painter.Scope();
		painter.Scale( scale );
		Paint( painter, new Rect( 0f, 0f, painter.Bounds.Width / scale, painter.Bounds.Height / scale ) );
	}

	/// <summary>Draw everything this panel shows. <paramref name="bounds"/> is the panel's own rect in
	/// layout pixels from its top-left.</summary>
	protected abstract void Paint( Painter painter, Rect bounds );

	/// <summary>The size <paramref name="text"/> takes on one line, in layout pixels.</summary>
	/// <remarks><c>painter.MeasureText</c> answers in device pixels (it includes ScaleToScreen and
	/// ignores the painter's transform), so this divides that back out.</remarks>
	public Vector2 Measure( Painter painter, string text, TextStyle style )
	{
		if ( string.IsNullOrEmpty( text ) )
			return new Vector2( 0f, style.FontSize );

		painter.TextStyle = style;
		var size = painter.MeasureText( text ) / Scale;
		return new Vector2( MathF.Ceiling( size.x ), MathF.Ceiling( MathF.Max( size.y, style.FontSize ) ) );
	}

	/// <summary>The height <paramref name="text"/> takes wrapped to <paramref name="width"/> layout
	/// pixels.</summary>
	/// <remarks><c>MeasureText</c>'s bound must be positive and finite on both axes or it throws, so
	/// the open axis gets the engine's own unconstrained extent, and a width not laid out yet measures
	/// unwrapped.</remarks>
	public float MeasureWrapped( Painter painter, string text, TextStyle style, float width )
	{
		if ( string.IsNullOrEmpty( text ) )
			return 0f;

		painter.TextStyle = style;
		var scale = Scale;
		var size = width > 0f && float.IsFinite( width )
			? painter.MeasureText( text, new Vector2( width * scale, 8096f ) )
			: painter.MeasureText( text );
		return MathF.Ceiling( MathF.Max( size.y / scale, style.FontSize ) );
	}

	/// <summary>
	/// Draw <paramref name="text"/> aligned in a layout-pixel <paramref name="rect"/> and return the
	/// rect it took.
	/// </summary>
	/// <remarks>
	/// Two engine facts shape this (docs/painting.md). Text is laid out at the style's size times
	/// ScaleToScreen and then drawn through the painter's transform, so it is drawn with the
	/// painter's scale undone and the rect converted to device pixels. And a rect shorter than a line
	/// box renders nothing while a narrow one ellipsises, so the rect grows to the measured text about
	/// its alignment before it is used.
	/// </remarks>
	public Rect DrawText( Painter painter, Rect rect, string text, TextStyle style )
	{
		if ( string.IsNullOrEmpty( text ) )
			return new Rect( rect.Position, Vector2.Zero );

		var wrap = (style.Alignment & (TextFlag.WordWrap | TextFlag.WrapAnywhere)) != 0;
		var size = wrap
			? new Vector2( rect.Width, MeasureWrapped( painter, text, style, rect.Width ) )
			: Measure( painter, text, style );

		var w = MathF.Max( rect.Width, size.x + 1f );
		var h = MathF.Max( rect.Height, size.y + 1f );
		var align = style.Alignment;
		var x = (align & TextFlag.Right) != 0 ? rect.Right - w
			: (align & TextFlag.CenterHorizontally) != 0 ? rect.Left + (rect.Width - w) * 0.5f
			: rect.Left;
		var y = (align & TextFlag.Bottom) != 0 ? rect.Bottom - h
			: (align & TextFlag.CenterVertically) != 0 ? rect.Top + (rect.Height - h) * 0.5f
			: rect.Top;
		var box = new Rect( x, y, w, h );

		var scale = Scale;
		if ( scale == 1f )
		{
			painter.TextStyle = style;
			painter.Text( text, box );
			return box;
		}

		using var _ = painter.Scope();
		painter.Scale( 1f / scale );
		painter.TextStyle = style;
		painter.Text( text, new Rect( box.Left * scale, box.Top * scale, box.Width * scale, box.Height * scale ) );
		return box;
	}

	/// <summary>Draw one line with its top-left at <paramref name="x"/>, <paramref name="y"/> and
	/// return its height, for stacking lines by hand.</summary>
	public float Line( Painter painter, float x, float y, string text, TextStyle style )
	{
		var size = Measure( painter, text, style );
		DrawText( painter, new Rect( x, y, size.x, size.y ), text, style );
		return size.y;
	}
}

/// <summary>
/// A <see cref="PaintPanel"/> that takes the mouse. Hover and click come from the engine's own
/// hit-testing, so no rect test of ours decides what the pointer is over.
/// </summary>
/// <remarks>
/// <b>A visible one of these shows the cursor and takes mouselook away</b>:
/// <c>Panel.WantsMouseInput</c> returns on the first visible panel with <c>PointerEvents.All</c>, and
/// <c>UISystem</c> reads it to decide the cursor. So one exists only while its screen is open.
/// </remarks>
public abstract class PaintButton : PaintPanel
{
	/// <summary>Run on click.</summary>
	public Action Pressed { get; set; }

	protected PaintButton()
	{
		Style.PointerEvents = PointerEvents.All;
	}

	protected override void OnClick( MousePanelEvent e )
	{
		Pressed?.Invoke();
	}
}
