using System.Linq;
using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The TELE podium's screen: a button per lane that drops the local player on that lane's settee
/// (<see cref="TerryAvatar.TeleportToLane"/>). <see cref="TerryAvatar"/> runs the engagement and the
/// cursor, as for every podium.
/// </summary>
public sealed class TeleportPanel : PaintScreen
{
	static readonly Color Identity = Look.Rgba( 90, 200, 220, 0.5f );

	/// <summary>Every lane in world-Y order, the "Lane n" numbering used everywhere else.</summary>
	Lane[] Lanes => Scene?.GetAllComponents<Lane>().Where( l => l.IsValid() ).OrderBy( l => l.WorldPosition.y ).ToArray() ?? new Lane[0];

	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		var me = TerryAvatar.Local( Scene );
		if ( me is not null && me.NearTeleport && !me.TeleportOpen )
			Look.Prompt( panel, painter, bounds, "Teleport to a Lane", Look.Teal, Look.Ink( 0.54f ), Look.Rgba( 90, 200, 220, 0.45f ), Color.White );
	}

	protected override string StateKey()
	{
		var me = TerryAvatar.Local( Scene );
		return me is not null && me.TeleportOpen ? $"open:{Lanes.Length}" : "";
	}

	protected override void Build( Panel root )
	{
		var me = TerryAvatar.Local( Scene );
		if ( me is null || !me.TeleportOpen )
			return;

		var centre = Widgets.Centred();
		root.AddChild( centre );

		var card = Widgets.Card( 560f, () => Look.Ink( 0.8f ), () => Identity, 18f, 32f, 28f );
		centre.AddChild( card );
		card.AddChild( Widgets.Label( "TELEPORT TO A LANE", 28f, Color.White, 800, 1f ) );

		var list = Widgets.Column( 10f );
		card.AddChild( list );
		var lanes = Lanes;
		for ( var i = 0; i < lanes.Length; i++ )
		{
			var lane = lanes[i];
			var button = Widgets.Button( $"Lane {i + 1}", () => TerryAvatar.Local( Scene )?.TeleportToLane( lane ),
				Look.Rgba( 52, 152, 219, 0.85f ), 20f, 22f, 14f, 10f );
			button.Hug = false;
			button.AlignLeft = true;
			button.Style.Width = Length.Percent( 100 );
			list.AddChild( button );
		}

		if ( lanes.Length == 0 )
			list.AddChild( Widgets.Label( "No lanes found.", 16f, Look.White( 0.5f ) ) );

		card.AddChild( Widgets.CloseRow( () => TerryAvatar.Local( Scene )?.RequestCloseTeleport(), Look.White( 0.12f ), Color.White ) );
	}
}
