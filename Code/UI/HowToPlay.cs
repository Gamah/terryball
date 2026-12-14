using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The HELP podium's screen: read-only copy on joining and starting at the lane controls (with the
/// Throw and Ball Crane toggles), the ball designer, the two bowling styles, the SETTINGS podium and
/// inviting friends. <see cref="TerryAvatar"/> runs the engagement and the cursor.
/// </summary>
public sealed class HowToPlay : PaintScreen
{
	static readonly Color Body = Look.White( 0.85f );

	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		var me = TerryAvatar.Local( Scene );
		if ( me is not null && me.NearHelp && !me.HelpOpen )
			Look.Prompt( panel, painter, bounds, "How To Play", Look.Amber, Look.Ink( 0.54f ), Look.Amber.WithAlpha( 0.4f ), Color.White );
	}

	protected override string StateKey() => TerryAvatar.Local( Scene )?.HelpOpen ?? false ? "open" : "";

	protected override void Build( Panel root )
	{
		if ( !(TerryAvatar.Local( Scene )?.HelpOpen ?? false) )
			return;

		var centre = Widgets.Centred();
		root.AddChild( centre );

		var card = Widgets.Card( 1000f, () => Look.Ink( 0.8f ), () => Look.Amber.WithAlpha( 0.5f ), 16f, 38f, 30f );
		centre.AddChild( card );

		var title = Widgets.Row();
		title.AddChild( Widgets.Label( "HOW TO ", 32f, Color.White, 800, 1f ) );
		title.AddChild( Widgets.Label( "PLAY", 32f, Look.Amber, 800, 1f ) );
		card.AddChild( title );

		card.AddChild( Section( "1 — JOIN & START (the LANE podium)", Look.LaneBlue,
			"Walk up to the LANE podium and press E to open the lane controls. Hit JOIN to get on the roster (LEAVE to drop back out); press START when everyone's in. Two lane-wide settings sit up top — the Throw style (FREE or AIM, see step 3) and the Ball Crane (ON, the crane flies out to scoop each bowler into the ball; OFF, you're placed straight in). Pick both in the lobby before you press START." ) );

		card.AddChild( Section( "2 — DESIGN YOUR BALL (the BALL podium)", Look.Purple,
			"Press E at the BALL podium to open the ball designer. Pick a pattern (Half & Half, Polkadot, Cubes, Galaxy) and tune the two colour sliders — the spinning preview shows exactly what you'll get. Your look saves automatically when you leave and everyone sees it on the ball when you're up." ) );

		var bowl = Widgets.Column( 8f );
		bowl.AddChild( Widgets.Label( "3 — BOWL!", 17f, Look.Green, 800 ) );
		bowl.AddChild( Widgets.Paragraph( "Your turn plays one of two ways, set by the Throw toggle at the LANE podium. Knock down all ten!", 15f, Body ) );
		bowl.AddChild( ThrowStyle( "FREE — ride the ball", Look.Cyan,
			"You ride INSIDE the ball. Steer with WASD (mouse to look) — full control all the way down the approach, right up to the blue THROW line. Crossing it commits the throw and hands the ball to physics, so line it up and give it some pace." ) );
		bowl.AddChild( ThrowStyle( "AIM — guided throw", Look.Purple,
			"The ball parks behind the foul line and you line the shot up in four steps — LINE, AIM, POWER, SPIN. Slide each left/right with the mouse (or A/D) and lock it with click or Space; right-click (or Backspace) steps back to redo one. POWER and SPIN have a sweet spot around 80% — maxing them out overcooks the shot. The curved aim arrow previews the hook: the ball skids straight through the oiled front of the lane, then breaks toward the pocket over the dry back end, so spin curves it LATE instead of flinging it off the line." ) );
		bowl.AddChild( Widgets.Paragraph( "G bails you out of the ball; R respawns you on the settee if you get stuck walking around.", 15f, Body ) );
		card.AddChild( bowl );

		// The SETTINGS podium is on the spawn concourse, not the settee: a player who teleports straight
		// to a lane never walks past it.
		card.AddChild( Section( "4 — MAKE IT YOURS (the SETTINGS pedestal)", Look.Amber,
			"Back at the spawn concourse, press E at the SETTINGS pedestal for the theme colour every panel in the alley is tinted from, how bright the sky over it is, and how far away you can hear other players talk. All three are yours alone — saved on this machine, and nobody else's alley changes." ) );

		card.AddChild( Section( "5 — INVITE YOUR FRIENDS!", Look.Amber,
			"Terryball is multiplayer — up to 16 players share the alley, take turns on the roster and watch each other bowl. Invite friends through the Steam overlay, and come hang out on the Discord — the invite is on the MORE podium out on the concourse, next to the teleporter." ) );

		card.AddChild( Widgets.CloseRow( () => TerryAvatar.Local( Scene )?.RequestCloseHelp(), Look.White( 0.12f ), Color.White, 18f, 28f ) );
	}

	/// <summary>A numbered step: its heading in the step's colour over a paragraph.</summary>
	static Panel Section( string heading, Color colour, string body )
	{
		var column = Widgets.Column( 6f );
		column.AddChild( Widgets.Label( heading, 17f, colour, 800 ) );
		column.AddChild( Widgets.Paragraph( body, 15f, Body ) );
		return column;
	}

	/// <summary>One of the two throw styles: a bold coloured name over its description.</summary>
	static Panel ThrowStyle( string name, Color colour, string body )
	{
		var column = Widgets.Column( 2f );
		column.AddChild( Widgets.Label( name, 15f, colour, 700 ) );
		column.AddChild( Widgets.Paragraph( body, 15f, Body ) );
		return column;
	}
}
