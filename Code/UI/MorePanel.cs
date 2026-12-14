using System;
using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The MORE podium's screen, where every outbound link lives: the Discord invite, the page of our
/// other s&amp;box games, and Skafinity (the library that writes the music).
/// </summary>
/// <remarks>
/// EVERY LINK PRINTS ITS URL IN FULL and copies on click. Game code has no API to open a URL or the
/// Steam overlay — <c>Clipboard.SetText</c> is the whole toolbox — so a player who cannot copy a link
/// has to type it, and can only type what they can read. What is on screen and what lands on the
/// clipboard are the same constant. Each link's button label is its own "copied" confirmation, off
/// its own clock, so pressing one cannot flash another's.
/// </remarks>
public sealed class MorePanel : PaintScreen
{
	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		var me = TerryAvatar.Local( Scene );
		if ( me is null || !me.NearMore || me.MoreOpen )
			return;

		var skin = Look.Theme;
		Look.Prompt( panel, painter, bounds, "More", skin.Accent, skin.Bg, skin.Border, Color.White );
	}

	protected override string StateKey() =>
		TerryAvatar.Local( Scene )?.MoreOpen ?? false ? $"open:{WorldPrefs.ThemeColor}" : "";

	protected override void Build( Panel root )
	{
		if ( !(TerryAvatar.Local( Scene )?.MoreOpen ?? false) )
			return;

		var skin = Look.Theme;
		var centre = Widgets.Centred();
		root.AddChild( centre );

		var card = Widgets.Card( 620f, () => Look.Theme.BgSolid, () => Look.Theme.Border, 20f, 32f, 28f );
		centre.AddChild( card );

		var head = Widgets.Column( 6f );
		head.AddChild( Widgets.Label( "MORE", 28f, skin.Text, 800, 1f ) );
		head.AddChild( Widgets.Paragraph( "Copying is all a game can do — s&box gives no way to open a browser from in here, so paste these somewhere yourself.", 15f, skin.TextFaint ) );
		card.AddChild( head );

		card.AddChild( Link( skin, "DISCORD",
			"The community for terryball and the rest of our games — bug reports, ideas, and whoever is playing tonight.",
			DiscordButton.InviteUrl, DiscordButton.Copy,
			() => DiscordButton.SinceCopied < 2f ? "✓  Discord invite copied to clipboard" : "Copy the Discord invite" ) );

		card.AddChild( Link( skin, "OUR OTHER GAMES",
			"Everything we have published on s&box, on one page.",
			GamesButton.GamesUrl, GamesButton.Copy,
			() => GamesButton.SinceCopied < 2f ? "✓  link copied to clipboard" : "Copy the link to our games" ) );

		// Credit for the soundtrack: Skafinity is its own open-source project, compiled into this game,
		// and writes the alley's music live.
		card.AddChild( Link( skin, "MUSIC BY SKAFINITY",
			"The soundtrack is written as you play by Skafinity, an open-source s&box library. Press N for its board, M to mute.",
			SkafinityButton.SkafinityUrl, SkafinityButton.Copy,
			() => SkafinityButton.SinceCopied < 2f ? "✓  link copied to clipboard" : "Copy the link to Skafinity" ) );

		var close = Widgets.Button( "CLOSE", () => TerryAvatar.Local( Scene )?.RequestCloseMore(), skin.Bg, 18f, 20f, 10f, 10f );
		close.Hug = false;
		close.Style.Width = Length.Percent( 100 );
		close.TextColor = skin.TextDim;
		close.Border = skin.Border;
		close.BorderWidth = 1f;
		card.AddChild( close );
	}

	/// <summary>One outbound link: heading, what it is, the URL in full, and the copy button.</summary>
	static Panel Link( Skin skin, string heading, string blurb, string url, Action copy, Func<string> label )
	{
		var column = Widgets.Column( 8f );
		column.AddChild( Widgets.Label( heading, 17f, skin.Accent, 800, 1f ) );
		column.AddChild( Widgets.Paragraph( blurb, 14f, skin.TextDim ) );

		var address = Widgets.Paragraph( url, 15f, skin.TextFaint );
		address.BreakAnywhere = true;
		column.AddChild( address );

		var button = Widgets.Button( label(), copy, skin.AccentBg, 18f, 20f, 12f, 10f );
		button.Live = label;
		button.Hug = false;
		button.Style.Width = Length.Percent( 100 );
		button.TextColor = skin.Text;
		button.Border = skin.Border;
		button.BorderWidth = 2f;
		column.AddChild( button );
		return column;
	}
}
