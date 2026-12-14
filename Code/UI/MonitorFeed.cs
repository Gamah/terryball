using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// Paints the <see cref="LaneMonitorCamera"/>'s render target onto the settee screen that doubles the
/// active bowler's view. The texture updates its own pixels every frame, so this only draws it.
/// </summary>
/// <remarks>The spectators' guided-throw meter is on a separate panel above this one
/// (<see cref="AimFeedBanner"/>): a WorldPanel clips to its own surface, so nothing drawn from here can
/// sit above the board.</remarks>
public sealed class MonitorFeed : PaintOverlay
{
	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		Look.Box( painter, bounds, Color.Black, 0f );

		var feed = Lane.Of( this )?.Monitor?.Feed;
		if ( feed is not null )
			painter.Texture( feed, bounds );
	}
}
