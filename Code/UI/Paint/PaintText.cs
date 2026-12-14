using System;
using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// A line or a paragraph of text that reports its own size, so the column around it lays out. The
/// painted stand-in for a <c>&lt;div&gt;</c> of copy.
/// </summary>
/// <remarks>
/// A single line takes its width from its text as it is built (<see cref="Look.MeasureText"/>); a
/// paragraph takes the width its parent gives it and reports the height it wraps to. The draw
/// re-measures and sets both, so a font fallback cannot leave them wrong, and a change shows one
/// frame later in the layout.
/// </remarks>
public class PaintText : PaintPanel
{
	public string Text { get => field; set { field = value; Resize(); } } = "";
	public float Size { get => field; set { field = value; Resize(); } } = 16f;
	public int Weight { get => field; set { field = value; Resize(); } } = 400;
	public float LetterSpacing { get => field; set { field = value; Resize(); } }
	public Color Tint { get; set; } = Color.White;

	/// <summary>Wraps to the parent's width. URLs set <see cref="BreakAnywhere"/> as well, so a long one
	/// breaks mid-word rather than overflowing.</summary>
	public bool Wrap { get => field; set { field = value; Resize(); } }
	public bool BreakAnywhere { get; set; }

	/// <summary>Read each frame when set, for a label that follows live state without a rebuild.</summary>
	public Func<string> Live { get; set; }

	public PaintText()
	{
		Style.FlexShrink = 0;
		Resize();
	}

	void Resize()
	{
		if ( Wrap )
		{
			Style.Width = Length.Percent( 100 );
			Style.Height = Size;
			return;
		}

		var size = Look.MeasureText( Text, Size, Weight, LetterSpacing );
		Style.Width = size.x + 1f;
		Style.Height = size.y + 1f;
	}

	TextStyle TextStyle_()
	{
		var align = Wrap ? TextFlag.LeftTop | (BreakAnywhere ? TextFlag.WrapAnywhere : TextFlag.WordWrap) : TextFlag.LeftTop;
		return Look.Style( Size, Tint, align, Weight, LetterSpacing );
	}

	protected override void Paint( Painter painter, Rect bounds )
	{
		if ( Live is not null )
		{
			var now = Live() ?? "";
			if ( now != Text )
				Text = now;
		}

		var style = TextStyle_();
		if ( Wrap )
		{
			var height = MeasureWrapped( painter, Text, style, bounds.Width );
			if ( MathF.Abs( height + 1f - bounds.Height ) > 0.5f )
				Style.Height = height + 1f;
		}
		else
		{
			var size = Measure( painter, Text, style );
			if ( MathF.Abs( size.x + 1f - bounds.Width ) > 0.5f )
				Style.Width = size.x + 1f;
			if ( MathF.Abs( size.y + 1f - bounds.Height ) > 0.5f )
				Style.Height = size.y + 1f;
		}

		DrawText( painter, bounds, Text, style );
	}
}

/// <summary>A hairline across its parent.</summary>
public class PaintDivider : PaintPanel
{
	public float Thickness { get; set; } = 2f;

	/// <summary>Null takes the theme's divider, read per draw.</summary>
	public Color? Tint { get; set; }

	public PaintDivider()
	{
		Style.Height = Thickness;
		Style.FlexShrink = 0;
	}

	protected override void Paint( Painter painter, Rect bounds )
	{
		painter.Stroke = Stroke.None;
		painter.Fill = Tint ?? WorldTheme.Divider;
		painter.Rect( new Rect( bounds.Left, bounds.Center.y - Thickness * 0.5f, bounds.Width, Thickness ) );
	}
}
