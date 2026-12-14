using System;
using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The factories every podium screen is built from: containers that carry their own spacing, and
/// labels and controls that size themselves.
/// </summary>
/// <remarks>
/// <b>A container owns the gap between its children and a caller never sets a margin</b>
/// (<c>Style.RowGap</c> / <c>Style.ColumnGap</c>), the shape rotaliate-sbox's <c>Widgets</c> and the
/// Godot client's <c>Ui.cs</c> share. Where a screen wants different spacing in different places it
/// nests columns, each with its own gap.
/// </remarks>
public static class Widgets
{
	// ── Containers ────────────────────────────────────────────────────────────

	/// <summary>A column; <paramref name="gap"/> is the space between its children.</summary>
	public static Panel Column( float gap = 0f, Align align = Align.Stretch )
	{
		var panel = new Panel();
		panel.Style.Position = PositionMode.Relative;
		panel.Style.FlexDirection = FlexDirection.Column;
		panel.Style.AlignItems = align;
		panel.Style.RowGap = gap;
		panel.Style.FlexShrink = 0;
		return panel;
	}

	/// <summary>A row; <paramref name="gap"/> is the space between its children.</summary>
	public static Panel Row( float gap = 0f, Justify justify = Justify.FlexStart, Align align = Align.Center, bool wrap = false )
	{
		var panel = new Panel();
		panel.Style.Position = PositionMode.Relative;
		panel.Style.FlexDirection = FlexDirection.Row;
		panel.Style.JustifyContent = justify;
		panel.Style.AlignItems = align;
		panel.Style.ColumnGap = gap;
		panel.Style.FlexShrink = 0;
		if ( wrap )
		{
			panel.Style.FlexWrap = Wrap.Wrap;
			panel.Style.RowGap = gap;
		}
		return panel;
	}

	/// <summary>Takes the leftover room in a row or column, pushing what follows to the far end.</summary>
	public static Panel Spring()
	{
		var panel = new Panel();
		panel.Style.FlexGrow = 1;
		return panel;
	}

	/// <summary>A full-screen layer that centres its one child.</summary>
	public static Panel Centred()
	{
		var panel = new Panel();
		panel.Style.Position = PositionMode.Absolute;
		panel.Style.Left = 0f;
		panel.Style.Top = 0f;
		panel.Style.Width = Length.Percent( 100 );
		panel.Style.Height = Length.Percent( 100 );
		panel.Style.FlexDirection = FlexDirection.Column;
		panel.Style.AlignItems = Align.Center;
		panel.Style.JustifyContent = Justify.Center;
		panel.Style.PointerEvents = PointerEvents.None;
		return panel;
	}

	/// <summary>A modal card: a filled, bordered column that takes the pointer. Its colours are read
	/// per draw, so a themed card follows the theme while it is open.</summary>
	public static CardPanel Card( float width, Func<Color> fill, Func<Color> border, float gap, float padX, float padY, float borderWidth = 2f )
	{
		var card = new CardPanel { FillFn = fill, BorderFn = border, BorderWidth = borderWidth };
		card.Style.Width = width;
		card.Style.Height = Length.Auto;
		card.Style.FlexDirection = FlexDirection.Column;
		card.Style.RowGap = gap;
		card.Style.PaddingLeft = padX;
		card.Style.PaddingRight = padX;
		card.Style.PaddingTop = padY;
		card.Style.PaddingBottom = padY;
		card.Style.FlexShrink = 0;
		card.Style.PointerEvents = PointerEvents.All;
		return card;
	}

	// ── Type ──────────────────────────────────────────────────────────────────

	/// <summary>One line, sized to its text.</summary>
	public static PaintText Label( string text, float size, Color colour, int weight = 400, float letterSpacing = 0f ) =>
		new() { Text = text, Size = size, Tint = colour, Weight = weight, LetterSpacing = letterSpacing };

	/// <summary>A paragraph, wrapped to its parent's width.</summary>
	public static PaintText Paragraph( string text, float size, Color colour, int weight = 400 ) =>
		new() { Text = text, Size = size, Tint = colour, Weight = weight, Wrap = true };

	/// <summary>A panel drawn by <paramref name="paint"/> each frame, for live content among
	/// controls.</summary>
	public static PaintPanel Drawn( PaintFn paint ) => new DrawnPanel { Fn = paint };

	// ── Controls ──────────────────────────────────────────────────────────────

	/// <summary>The row every podium screen ends with: CLOSE (E) on the right.</summary>
	public static Panel CloseRow( Action close, Color fill, Color text, float size = 17f, float padX = 26f )
	{
		var row = Row();
		row.AddChild( Spring() );
		var button = Button( "CLOSE (E)", close, fill, size, padX );
		button.TextColor = text;
		row.AddChild( button );
		return row;
	}

	/// <summary>A button sized to its label plus padding.</summary>
	public static UiButton Button( string label, Action pressed, Color fill, float size = 18f, float padX = 28f, float padY = 12f, float radius = 9f ) =>
		new UiButton { Label = label, Pressed = pressed, Fill = fill, FontSize = size, PadX = padX, PadY = padY, Radius = radius }.Sized();
}

/// <summary>Draws into <paramref name="panel"/> this frame.</summary>
public delegate void PaintFn( PaintPanel panel, Painter painter, Rect bounds );

/// <summary>A panel whose drawing is a callback.</summary>
public sealed class DrawnPanel : PaintPanel
{
	public PaintFn Fn { get; init; }

	protected override void Paint( Painter painter, Rect bounds ) => Fn?.Invoke( this, painter, bounds );
}

/// <summary>A modal card's fill and border. The children lay themselves out inside its padding.</summary>
public sealed class CardPanel : PaintPanel
{
	public Func<Color> FillFn { get; init; }
	public Func<Color> BorderFn { get; init; }
	public float BorderWidth { get; init; } = 2f;
	public float Radius { get; set; } = 18f;

	protected override void Paint( Painter painter, Rect bounds ) =>
		Look.Box( painter, bounds, FillFn?.Invoke() ?? Look.Ink( 0.8f ), Radius, BorderFn?.Invoke() ?? default, BorderWidth );
}

/// <summary>
/// A painted button: a filled rounded rect with its label centred. It sizes itself to the label as it
/// is built (<see cref="Sized"/>) and again as it draws, unless <see cref="Hug"/> is off.
/// </summary>
public class UiButton : PaintButton
{
	public string Label { get; set; } = "";

	/// <summary>A second run after the label in its own colour, for "Throw: AIM" — a panel has no
	/// inline text flow, so a coloured word is its own run.</summary>
	public string Value { get; set; }
	public Color ValueColor { get; set; } = Color.White;

	/// <summary>Read each frame when set, for a label that follows live state without a rebuild.</summary>
	public Func<string> Live { get; set; }

	public float FontSize { get; set; } = 18f;
	public int Weight { get; set; } = 700;
	public Color Fill { get; set; } = Look.White( 0.12f );
	public Color TextColor { get; set; } = Color.White;
	public Color Border { get; set; }
	public float BorderWidth { get; set; }
	public float PadX { get; set; } = 28f;
	public float PadY { get; set; } = 12f;
	public float Radius { get; set; } = 9f;

	/// <summary>A colour chip drawn before the label, as a swatch picker shows its colour.</summary>
	public Color? Chip { get; set; }
	const float ChipSize = 18f;
	const float ChipGap = 10f;

	/// <summary>Label against the left padding rather than centred.</summary>
	public bool AlignLeft { get; set; }

	/// <summary>Size to the label. Off, the button keeps the width it was given and centres the
	/// label in it.</summary>
	public bool Hug { get; set; } = true;

	/// <summary>Read per draw when set, so a themed button follows the theme.</summary>
	public Func<Skin, (Color Fill, Color Text, Color Border)> Skinned { get; set; }

	public UiButton()
	{
		Style.FlexShrink = 0;
		Style.Width = Length.Auto;
		Style.Height = Length.Auto;
	}

	string Text => Live?.Invoke() ?? Label ?? "";

	/// <summary>Take the label's size now rather than on the first draw.</summary>
	public UiButton Sized()
	{
		var text = Look.MeasureText( Text, FontSize, Weight );
		var value = string.IsNullOrEmpty( Value ) ? Vector2.Zero : Look.MeasureText( Value, FontSize, Weight );
		var chip = Chip.HasValue ? ChipSize + ChipGap : 0f;
		if ( Hug )
			Style.Width = chip + text.x + value.x + PadX * 2f + 1f;
		Style.Height = MathF.Max( text.y, Chip.HasValue ? ChipSize : 0f ) + PadY * 2f + 1f;
		return this;
	}

	protected override void Paint( Painter painter, Rect bounds )
	{
		var fill = Fill;
		var text = TextColor;
		var border = Border;
		if ( Skinned is not null )
			(fill, text, border) = Skinned( Look.Theme );

		if ( HasHovered )
			fill = fill.WithAlpha( MathF.Min( 1f, fill.a + 0.08f ) );

		Look.Box( painter, bounds, fill, Radius, border, BorderWidth );

		var style = Look.Style( FontSize, text, TextFlag.LeftCenter, Weight );
		var label = Text;
		var labelSize = Measure( painter, label, style );
		var valueStyle = Look.Style( FontSize, ValueColor, TextFlag.LeftCenter, Weight );
		var valueSize = string.IsNullOrEmpty( Value ) ? Vector2.Zero : Measure( painter, Value, valueStyle );

		var chip = Chip.HasValue ? ChipSize + ChipGap : 0f;
		var width = chip + labelSize.x + valueSize.x;
		var height = MathF.Max( labelSize.y, Chip.HasValue ? ChipSize : 0f );
		if ( Hug && MathF.Abs( width + PadX * 2f + 1f - bounds.Width ) > 0.5f )
			Style.Width = width + PadX * 2f + 1f;
		if ( MathF.Abs( height + PadY * 2f + 1f - bounds.Height ) > 0.5f )
			Style.Height = height + PadY * 2f + 1f;

		var x = AlignLeft ? bounds.Left + PadX : bounds.Left + (bounds.Width - width) * 0.5f;
		if ( Chip is { } chipColour )
		{
			Look.Box( painter, new Rect( x, bounds.Center.y - ChipSize * 0.5f, ChipSize, ChipSize ), chipColour, 5f );
			x += chip;
		}

		DrawText( painter, new Rect( x, bounds.Top, labelSize.x, bounds.Height ), label, style );
		if ( valueSize.x > 0f )
			DrawText( painter, new Rect( x + labelSize.x, bounds.Top, valueSize.x, bounds.Height ), Value, valueStyle );
	}
}

/// <summary>
/// A draggable slider: a track, its filled part and a thumb, following the pointer while held.
/// </summary>
/// <remarks>
/// Drawn rather than the engine's <c>SliderControl</c>, which brings a stylesheet of its own. Drag is
/// <c>HasActive</c> plus <see cref="Panel.MousePosition"/>, which is panel-local.
/// </remarks>
public class PaintSlider : PaintPanel
{
	public float Min { get; set; }
	public float Max { get; set; } = 1f;

	/// <summary>The value snaps to multiples of this from <see cref="Min"/>; 0 does not snap.</summary>
	public float Step { get; set; }

	/// <summary>Read each frame, so the thumb follows the value wherever it is changed.</summary>
	public Func<float> Value { get; set; }

	/// <summary>Run with the new value whenever the drag moves it.</summary>
	public Action<float> Changed { get; set; }

	/// <summary>The filled part and the held thumb, read per draw; null takes the world theme.</summary>
	public Func<Color> Accent { get; set; }

	public PaintSlider()
	{
		Style.PointerEvents = PointerEvents.All;
		Style.Height = 24f;
		Style.FlexShrink = 0;
	}

	protected override void OnMouseDown( MousePanelEvent e ) => TakeFromPointer();

	protected override void OnMouseMove( MousePanelEvent e )
	{
		if ( HasActive )
			TakeFromPointer();
	}

	void TakeFromPointer()
	{
		var width = Box.Rect.Width;
		if ( width <= 0f )
			return;

		var fraction = MathX.Clamp( MousePosition.x / width, 0f, 1f );
		var value = Min + (Max - Min) * fraction;
		if ( Step > 0f )
			value = MathX.Clamp( Min + MathF.Round( (value - Min) / Step ) * Step, Min, Max );

		if ( value.AlmostEqual( Value?.Invoke() ?? float.NaN ) )
			return;

		Changed?.Invoke( value );
	}

	protected override void Paint( Painter painter, Rect bounds )
	{
		var span = Max - Min;
		var value = Value?.Invoke() ?? Min;
		var fraction = span <= 0f ? 0f : MathX.Clamp( (value - Min) / span, 0f, 1f );

		var trackHeight = 6f;
		var track = new Rect( bounds.Left, bounds.Center.y - trackHeight * 0.5f, bounds.Width, trackHeight );
		var accent = Accent?.Invoke() ?? WorldTheme.Accent;
		Look.Box( painter, track, Look.White( 0.12f ), trackHeight * 0.5f );
		if ( fraction > 0f )
			Look.Box( painter, new Rect( track.Left, track.Top, track.Width * fraction, track.Height ), accent.WithAlpha( 0.75f ), trackHeight * 0.5f );

		var thumb = new Vector2( bounds.Left + bounds.Width * fraction, bounds.Center.y );
		Look.Dot( painter, thumb, bounds.Height * 0.4f, HasActive || HasHovered ? accent : Color.White );
	}
}
