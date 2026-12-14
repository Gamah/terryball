using System;
using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The SETTINGS podium's screen: the world theme colour every panel is skinned from
/// (<see cref="WorldTheme"/>), the sky brightness and the roaming voice range. Client-local and
/// cookie-backed (<see cref="WorldPrefs"/>): it changes YOUR alley, never anybody else's.
/// </summary>
/// <remarks>Themed itself, so picking a swatch recolours the picker under the cursor — you see the
/// theme before you walk away from the podium.</remarks>
public sealed class WorldSettings : PaintScreen
{
	static readonly Color CellLine = Look.White( 0.1f );

	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		var me = TerryAvatar.Local( Scene );
		if ( me is null || !me.NearWorldSettings || me.WorldSettingsOpen )
			return;

		var skin = Look.Theme;
		Look.Prompt( panel, painter, bounds, "World Settings", skin.Accent, skin.Bg, skin.Border, Color.White );
	}

	// The sliders and their headings follow the value live; only a theme pick changes what is built.
	protected override string StateKey() =>
		TerryAvatar.Local( Scene )?.WorldSettingsOpen ?? false ? $"open:{WorldPrefs.ThemeColor}" : "";

	protected override void Build( Panel root )
	{
		if ( !(TerryAvatar.Local( Scene )?.WorldSettingsOpen ?? false) )
			return;

		var skin = Look.Theme;
		var centre = Widgets.Centred();
		root.AddChild( centre );

		var card = Widgets.Card( 620f, () => Look.Theme.BgSolid, () => Look.Theme.Border, 12f, 32f, 28f );
		centre.AddChild( card );

		var head = Widgets.Column( 6f );
		head.AddChild( Widgets.Label( "WORLD SETTINGS", 28f, skin.Text, 800, 1f ) );
		head.AddChild( Widgets.Paragraph( "Yours only — these are saved on this machine and never sent to the other players.", 15f, skin.TextFaint ) );
		card.AddChild( head );

		var theme = Widgets.Column( 10f );
		theme.AddChild( Widgets.Label( "THEME COLOUR", 17f, skin.Accent, 800, 1f ) );
		theme.AddChild( Widgets.Paragraph( "Tints the alley's panels, signs and read-outs. AUTO is the house amber.", 14f, skin.TextDim ) );

		// AUTO, then one cell per named swatch; the one in force wears the accent.
		var swatches = Widgets.Row( 10f, wrap: true );
		swatches.AddChild( Swatch( skin, "AUTO", null, WorldPrefs.ThemeIsAuto, "" ) );
		foreach ( var (label, hex) in WorldPrefs.Swatches )
		{
			var selected = !WorldPrefs.ThemeIsAuto && string.Equals( hex, WorldPrefs.ThemeColor, StringComparison.OrdinalIgnoreCase );
			swatches.AddChild( Swatch( skin, label, Color.Parse( hex ), selected, hex ) );
		}
		theme.AddChild( swatches );
		card.AddChild( theme );

		card.AddChild( new PaintDivider() );
		card.AddChild( Setting( skin, () => $"SKY BRIGHTNESS — {(int)MathF.Round( WorldPrefs.SkyBrightness * 100f )}%",
			"Dims or lifts the daylight over the alley. 100% is the lighting as built.",
			WorldPrefs.SkyBrightnessMin, WorldPrefs.SkyBrightnessMax, 0.01f,
			() => WorldPrefs.SkyBrightness, v => WorldPrefs.SkyBrightness = v ) );

		card.AddChild( new PaintDivider() );
		card.AddChild( Setting( skin, () => $"VOICE RANGE — ROAMING — {WorldPrefs.VoiceRangeRoaming:0}u",
			"How far you hear other players talk. Your ears only — it doesn't change how far anybody hears you.",
			WorldPrefs.VoiceRangeMin, WorldPrefs.VoiceRangeMax, 10f,
			() => WorldPrefs.VoiceRangeRoaming, v => WorldPrefs.VoiceRangeRoaming = v ) );

		card.AddChild( new PaintDivider() );
		card.AddChild( Widgets.CloseRow( () => TerryAvatar.Local( Scene )?.RequestCloseWorldSettings(), Look.White( 0.12f ), skin.Text ) );
	}

	/// <summary>A swatch cell. Picking one writes the cookie; every painted panel reads the theme as it
	/// draws, so there is nothing else to notify.</summary>
	static UiButton Swatch( Skin skin, string label, Color? chip, bool selected, string hex )
	{
		var button = new UiButton
		{
			Label = label,
			Pressed = () => WorldPrefs.ThemeColor = hex,
			Chip = chip,
			FontSize = 16f,
			PadX = 18f,
			PadY = 10f,
			Radius = 10f,
			Fill = selected ? skin.AccentBg : skin.Cell,
			TextColor = skin.Text,
			Border = selected ? skin.Accent : CellLine,
			BorderWidth = 2f,
		};
		return button.Sized();
	}

	/// <summary>A heading that follows the value, a line of what it does, and the slider, which writes
	/// straight through to the cookie as it is dragged.</summary>
	static Panel Setting( Skin skin, Func<string> heading, string blurb, float min, float max, float step, Func<float> value, Action<float> set )
	{
		var column = Widgets.Column( 6f );
		var title = Widgets.Label( heading(), 17f, skin.Accent, 800, 1f );
		title.Live = heading;
		column.AddChild( title );
		column.AddChild( Widgets.Paragraph( blurb, 14f, skin.TextDim ) );

		var slider = new PaintSlider { Min = min, Max = max, Step = step, Value = value, Changed = set };
		slider.Style.Width = Length.Percent( 100 );
		column.AddChild( slider );
		return column;
	}
}
