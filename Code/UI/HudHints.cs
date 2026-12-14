using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// THE keycap hint stack — every "which key does this" affordance in the game, in one bottom-left
/// column, in one style:
/// <code>[Enter] Chat   [M] Mute music   [N] Music   [G] Voice   [B] Mute players   [R] Respawn</code>
/// </summary>
/// <remarks>
/// <para>One stack is the point: a list a player reads top to bottom. gambit and rotaliate-client use
/// the same stack, so the three lobbies read alike.</para>
/// <para>Ordered by how often a newcomer needs it. The chat keycap is read from its binding
/// (<c>Input.GetButtonOrigin</c>) so a rebind cannot make it lie; M/N/G/B/R are raw key checks in
/// <see cref="MusicScreen"/>, <see cref="VoiceScreen"/> and <see cref="TerryAvatar"/>, so they are
/// spelled out here and must match those.</para>
/// <para>Drawn only, never clickable, with no state of its own. Hidden while the music board is up or
/// the lane controls have the cursor: each is a UI that takes over.</para>
/// </remarks>
public sealed class HudHints : PaintOverlay
{
	/// <summary>The one dimmed state, dimmed enough to read as off without losing contrast.</summary>
	static readonly Color Off = Look.White( 0.75f );
	static readonly Color On = Look.Rgb( 150, 220, 255 );
	static readonly Color Alert = Look.Rgb( 255, 150, 150 );

	const float Left = 16f;
	const float Bottom = 16f;
	const float Gap = 8f;

	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		if ( MusicScreen.IsOpen )
			return;

		var me = TerryAvatar.Local( Scene );
		if ( !me.IsValid() || me.ControlsOpen )
			return;

		// R is the walking escape hatch; riding the ball, G exits it (BowlerHud) and there is nothing to
		// respawn from.
		var bowling = Lane.ForLocalPlayer( Scene )?.Director?.LocalIsBowling ?? false;

		// Bottom row first, growing upwards. VoicePanel's roster opens above the stack
		// (VoicePanel.Bottom); the two move together.
		var y = bounds.Bottom - Bottom;
		if ( !bowling )
			y = Row( panel, painter, bounds, y, "R", "Respawn", Color.White );
		y = Row( panel, painter, bounds, y, "B", VoicePrefs.MutedCount > 0 ? $"Muted: {VoicePrefs.MutedCount}" : "Mute players",
			VoicePrefs.MutedCount > 0 ? Alert : Color.White );
		y = Row( panel, painter, bounds, y, "G", VoiceLabel(), VoicePrefs.VoiceEnabled ? On : Off );
		y = Row( panel, painter, bounds, y, "N", "Music", Color.White );
		y = Row( panel, painter, bounds, y, "M", MusicScreen.Muted ? "Music muted" : "Mute music", MusicScreen.Muted ? Alert : Color.White );
		Row( panel, painter, bounds, y, Input.GetButtonOrigin( "Chat" ) ?? "Enter", "Chat", Color.White );
	}

	/// <summary>The mic hint: the OFF prompt, or — when enabled — the player's real s&amp;box voice
	/// mode, which game code cannot change (it lives in their sound settings).</summary>
	static string VoiceLabel()
	{
		if ( !VoicePrefs.VoiceEnabled )
			return "Voice off";

		return Preferences.VoiceMode switch
		{
			VoiceMode.OpenMicrophone => "Voice live",
			VoiceMode.PushToTalk => $"Voice on — hold {Input.GetButtonOrigin( "Voice" )} to talk",
			_ => "Voice disabled in s&box settings",
		};
	}

	/// <summary>One pill ending at <paramref name="bottom"/>: a keycap and its label on a dark pill,
	/// which is what lets it read over any background — a text shadow alone works only over a dark
	/// world. Returns the bottom of the next row up.</summary>
	static float Row( PaintPanel panel, Painter painter, Rect bounds, float bottom, string key, string label, Color colour )
	{
		var style = Look.Style( 14f, colour, TextFlag.LeftCenter, 600 ).WithShadow( Color.Black.WithAlpha( 0.9f ), 0f, 1f, 3f );
		var text = panel.Measure( painter, label, style );
		var cap = panel.Measure( painter, key, Look.Style( 13f, Color.White, weight: 700 ) );

		var height = System.MathF.Max( text.y, cap.y + 2f ) + 6f;
		var width = 4f + cap.x + 16f + 8f + text.x + 10f;
		var pill = new Rect( bounds.Left + Left, bottom - height, width, height );
		Look.Box( painter, pill, Color.Black.WithAlpha( 0.42f ), 12f );

		var capW = Look.KeyCap( panel, painter, pill.Left + 4f, pill.Center.y, key );
		panel.DrawText( painter, new Rect( pill.Left + 4f + capW + 8f, pill.Top, text.x, pill.Height ), label, style );

		return pill.Top - Gap;
	}
}
