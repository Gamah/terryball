using System;
using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The rack, drawn: <see cref="GameDirector.RackRows"/> top to bottom (back row first, head pin
/// last), green for standing and red for down from <see cref="GameDirector.IsPinDown"/>. The corner
/// overlay and the backstop board draw it at their own sizes, from the one source, so they cannot
/// disagree.
/// </summary>
public static class PinRack
{
	static readonly Color Standing = Look.Green;
	static readonly Color Down = Look.Red;

	/// <summary>The size the rack takes with pins <paramref name="pin"/> across and
	/// <paramref name="margin"/> around each.</summary>
	public static Vector2 Size( float pin, float margin )
	{
		var widest = 0;
		foreach ( var row in GameDirector.RackRows )
			widest = Math.Max( widest, row.Length );

		var step = pin + margin * 2f;
		return new Vector2( widest * step, GameDirector.RackRows.Length * step );
	}

	/// <summary>Draw the rack centred on <paramref name="centreX"/> from <paramref name="top"/>.</summary>
	public static void Draw( PaintPanel panel, Painter painter, float centreX, float top, GameDirector director, float pin, float margin, float font )
	{
		var step = pin + margin * 2f;
		var y = top;

		foreach ( var row in GameDirector.RackRows )
		{
			var x = centreX - row.Length * step * 0.5f;
			foreach ( var n in row )
			{
				var down = director?.IsPinDown( n ) ?? false;
				var rect = new Rect( x + margin, y + margin, pin, pin );
				Look.Dot( painter, rect.Center, pin * 0.5f, down ? Down : Standing );
				panel.DrawText( painter, rect, n.ToString(),
					Look.Style( font, down ? Look.White( 0.55f ) : Color.Black, TextFlag.Center, 600 ) );
				x += step;
			}

			y += step;
		}
	}
}
