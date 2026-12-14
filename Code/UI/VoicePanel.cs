using System.Linq;
using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The proximity-voice MUTE ROSTER, shown only while <see cref="VoiceScreen.IsOpen"/>: one row per
/// other player with a speaking dot, MUTED state and the selected-row highlight. Drawn only — it is
/// navigated with ↑/↓, never the cursor, so mouselook is never interrupted.
/// </summary>
/// <remarks>The G/B keycaps are in <see cref="HudHints"/>; the keys are <see cref="VoiceScreen"/>'s.</remarks>
public sealed class VoicePanel : PaintOverlay
{
	/// <summary>How far above the screen's bottom edge the roster opens: clear of
	/// <see cref="HudHints"/>' stack. The two move together.</summary>
	public const float Bottom = 100f;

	VoiceScreen driver;
	VoiceScreen Driver => driver ??= Scene?.GetAllComponents<VoiceScreen>().FirstOrDefault();

	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		var screen = Driver;
		if ( screen is null || !screen.IsOpen )
			return;

		var rows = screen.Roster;
		const float width = 320f;
		const float padX = 14f;
		const float padY = 12f;

		var title = Look.Style( 13f, Look.Cyan, TextFlag.LeftTop, 800, 1f );
		var name = Look.Style( 15f, Look.White( 0.9f ), TextFlag.LeftCenter, 600 );
		var state = Look.Style( 12f, Look.Rgba( 255, 110, 110, 0.95f ), TextFlag.RightCenter, 700 );
		var foot = Look.Style( 12f, Look.White( 0.5f ) );
		const string footText = "↑↓ select · Enter mute · Esc close";

		var titleH = panel.Measure( painter, "MUTE PLAYERS", title ).y;
		var rowH = panel.Measure( painter, "Ag", name ).y + 10f;
		var footH = panel.Measure( painter, footText, foot ).y;
		var height = padY * 2f + titleH + 8f + rows.Count * (rowH + 2f) + 8f + footH;

		var box = new Rect( bounds.Left + 16f, bounds.Bottom - Bottom - height, width, height );
		Look.Box( painter, box, Look.Ink( 0.68f ), 12f, Look.Cyan.WithAlpha( 0.4f ), 1f );

		var x = box.Left + padX;
		var inner = width - padX * 2f;
		var y = box.Top + padY;
		panel.DrawText( painter, new Rect( x, y, inner, titleH ), "MUTE PLAYERS", title );
		y += titleH + 8f;

		for ( var i = 0; i < rows.Count; i++ )
		{
			var conn = rows[i];
			var voice = screen.VoiceFor( conn );
			var speaking = voice.IsValid() && voice.LastPlayed < 0.3f;
			var row = new Rect( x, y, inner, rowH );

			if ( i == screen.SelectedIndex )
				Look.Box( painter, row, Look.Cyan.WithAlpha( 0.18f ), 7f, Look.Cyan.WithAlpha( 0.5f ), 1f );

			Look.Dot( painter, new Vector2( row.Left + 8f + 4.5f, row.Center.y ), 4.5f, speaking ? Look.Green : Look.White( 0.18f ) );
			panel.DrawText( painter, new Rect( row.Left + 27f, row.Top, inner - 90f, row.Height ), conn.DisplayName, name );
			if ( VoicePrefs.IsMuted( conn.SteamId ) )
				panel.DrawText( painter, new Rect( row.Left, row.Top, inner - 8f, row.Height ), "MUTED", state );

			y += rowH + 2f;
		}

		panel.DrawText( painter, new Rect( x, y + 8f, inner, footH ), footText, foot );
	}
}
