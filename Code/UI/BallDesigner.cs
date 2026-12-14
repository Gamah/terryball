using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The BALL podium's screen: the controls on the left — pattern, two hue sliders, Save and Close — and
/// a live spinning preview on the right (<see cref="BallPreviewPanel"/>, its own SceneWorld so it
/// cannot take over the main view). Every change is applied live to the local avatar's networked
/// design; Save and leaving both persist it (<see cref="TerryAvatar.RequestCloseDesigner"/>).
/// </summary>
public sealed class BallDesigner : PaintScreen
{
	static readonly BallPattern[] Patterns = { BallPattern.HalfHalf, BallPattern.Polkadot, BallPattern.Cubes, BallPattern.Galaxy };
	static readonly Color Caption = Look.White( 0.55f );

	BallPreviewPanel preview;

	BallDesign Current => TerryAvatar.Local( Scene )?.Design ?? BallDesign.Default;

	static string Label( BallPattern p ) => p switch
	{
		BallPattern.HalfHalf => "Half & Half",
		BallPattern.Polkadot => "Polkadot",
		BallPattern.Cubes => "Cubes",
		BallPattern.Galaxy => "Galaxy",
		_ => p.ToString(),
	};

	// Live edits, applied to the synced fields at once; Save and Close persist.
	void Apply( BallDesign d ) => TerryAvatar.Local( Scene )?.ApplyDesign( d, save: false );

	protected override void OnUpdate()
	{
		base.OnUpdate();

		// Re-skins the preview, a no-op while the design is unchanged.
		if ( preview.IsValid() )
			preview.SetDesign( Current );
	}

	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		var me = TerryAvatar.Local( Scene );
		if ( me is not null && me.NearDesigner && !me.DesignerOpen )
			Look.Prompt( panel, painter, bounds, "Ball Designer", Look.Amber, Look.Ink( 0.54f ), Look.Rgba( 180, 140, 220, 0.4f ), Color.White );
	}

	protected override string StateKey()
	{
		var me = TerryAvatar.Local( Scene );
		return me is not null && me.DesignerOpen ? $"open:{Current.Pattern}" : "";
	}

	protected override void Build( Panel root )
	{
		preview = null;
		if ( !(TerryAvatar.Local( Scene )?.DesignerOpen ?? false) )
			return;

		var design = Current;

		// The whole screen takes the pointer while it is open, as the overlay it is.
		var screen = Widgets.Drawn( ( _, painter, bounds ) => Look.Box( painter, bounds, Look.Rgba( 6, 7, 12, 0.3f ), 0f ) );
		screen.Style.Position = PositionMode.Absolute;
		screen.Style.Left = 0f;
		screen.Style.Top = 0f;
		screen.Style.FlexDirection = FlexDirection.Row;
		screen.Style.PointerEvents = PointerEvents.All;
		root.AddChild( screen );

		var controls = Widgets.Drawn( ( _, painter, bounds ) => Look.Box( painter, bounds, Look.Ink( 0.77f ), 0f ) );
		controls.Style.Width = Length.Percent( 50 );
		controls.Style.FlexDirection = FlexDirection.Column;
		controls.Style.JustifyContent = Justify.Center;
		controls.Style.PaddingLeft = 56f;
		controls.Style.PaddingRight = 56f;
		controls.Style.PaddingTop = 48f;
		controls.Style.PaddingBottom = 48f;
		controls.Style.RowGap = 28f;
		screen.AddChild( controls );

		var head = Widgets.Column( 6f );
		var title = Widgets.Row();
		title.AddChild( Widgets.Label( "BALL ", 34f, Color.White, 800, 1f ) );
		title.AddChild( Widgets.Label( "DESIGNER", 34f, Look.Purple, 800, 1f ) );
		head.AddChild( title );
		head.AddChild( Widgets.Label( "Your ball skins to this when it's your turn to bowl.", 15f, Look.White( 0.5f ) ) );
		controls.AddChild( head );

		var pattern = Widgets.Column( 10f );
		pattern.AddChild( Widgets.Label( "PATTERN", 14f, Caption, 700, 1f ) );
		var patterns = Widgets.Row( 10f, wrap: true );
		foreach ( var p in Patterns )
		{
			var on = design.Pattern == p;
			var button = Widgets.Button( Label( p ), () => Apply( Current with { Pattern = p } ),
				on ? Look.Purple.WithAlpha( 0.22f ) : Look.White( 0.05f ), 17f, 22f, 12f, 10f );
			button.Border = on ? Look.Purple.WithAlpha( 0.95f ) : Look.White( 0.12f );
			button.BorderWidth = 2f;
			patterns.AddChild( button );
		}
		pattern.AddChild( patterns );
		controls.AddChild( pattern );

		controls.AddChild( Hue( "PRIMARY COLOR", () => Current.Primary, () => Current.PrimaryHue, h => Apply( Current with { PrimaryHue = h } ) ) );
		controls.AddChild( Hue( "ACCENT COLOR", () => Current.Accent, () => Current.AccentHue, h => Apply( Current with { AccentHue = h } ) ) );

		var buttons = Widgets.Row( 12f );
		buttons.AddChild( Widgets.Button( "SAVE", () => Current.Save(), Look.Green.WithAlpha( 0.9f ), 18f, 34f, 13f ) );
		buttons.AddChild( Widgets.Spring() );
		buttons.AddChild( Widgets.Button( "CLOSE (E)", () => TerryAvatar.Local( Scene )?.RequestCloseDesigner(), Look.White( 0.12f ), 18f, 30f, 13f ) );
		controls.AddChild( buttons );

		// A ScenePanel among painted panels: it renders its own world into its box.
		preview = new BallPreviewPanel();
		preview.Style.Width = Length.Percent( 50 );
		preview.Style.Height = Length.Percent( 100 );
		preview.SetDesign( design );
		screen.AddChild( preview );
	}

	/// <summary>A hue: its caption and a swatch of the colour now, over a 0–360 slider.</summary>
	static Panel Hue( string caption, System.Func<Color> colour, System.Func<float> value, System.Action<float> set )
	{
		var column = Widgets.Column( 6f );
		var row = Widgets.Row();
		row.AddChild( Widgets.Label( caption, 14f, Caption, 700, 1f ) );
		row.AddChild( Widgets.Spring() );
		var swatch = Widgets.Drawn( ( _, painter, bounds ) => Look.Box( painter, bounds, colour(), 6f, Look.White( 0.25f ), 1f ) );
		swatch.Style.Width = 30f;
		swatch.Style.Height = 30f;
		swatch.Style.FlexShrink = 0;
		row.AddChild( swatch );
		row.Style.Width = Length.Percent( 100 );
		column.AddChild( row );

		var slider = new PaintSlider { Min = 0f, Max = 360f, Step = 1f, Value = value, Changed = set, Accent = colour };
		column.AddChild( slider );
		return column;
	}
}
