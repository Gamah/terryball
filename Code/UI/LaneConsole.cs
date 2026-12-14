using System.Linq;
using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The in-world lane monitor over the settee: this lane's scorecard for every player, the way an
/// alley monitor shows it, flagging whose turn it is. In Practice the card is moot and the live throw
/// queue replaces it.
/// </summary>
/// <remarks>Drawn in a <see cref="Design"/> space scaled to the board, so every size below is in the
/// board's own panel pixels whatever the WorldPanel's layout scale is.</remarks>
public sealed class LaneConsole : PaintOverlay
{
	/// <summary>The board's panel size, which <c>LaneBuilder.BuildMonitor</c> builds it at.</summary>
	static readonly Vector2 Design = new( 1200f, 675f );

	static readonly ScoreCard.Grid Grid = new()
	{
		NameWidth = 150f, NamePadLeft = 10f, NameFont = 18f, NameWeight = 700,
		TotalUnderName = true, TotalLabelFont = 12f, TotalFont = 20f,
		Cell = 54f, TenthCell = 78f, NumberFont = 11f,
		Mark = 22f, MarkFont = 15f, MarkGap = 2f,
		ScoreHeight = 26f, ScoreFont = 17f,
		RowGap = 6f, RowPad = 3f, RowRadius = 8f,
		ActiveRow = Look.Amber.WithAlpha( 0.12f ), IdleRow = Look.White( 0.03f ),
		ActiveFrame = Look.Amber.WithAlpha( 0.2f ),
		CellLine = Look.White( 0.15f ), MarkLine = Look.White( 0.16f ),
		Split = () => WorldTheme.Accent,
	};

	static readonly ScoreCard.Queue Queue = new()
	{
		NumberWidth = 46f, NumberFont = 22f, NameFont = 24f,
		PadX = 16f, PadY = 8f, Radius = 8f, RowGap = 6f,
		UpFont = 16f, UpSpacing = 3f,
		Current = () => (WorldTheme.AccentBg, WorldTheme.Accent),
		IdleFill = Look.White( 0.03f ),
	};

	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		using var _ = painter.Scope();
		var k = bounds.Width / Design.x;
		painter.Translate( bounds.Left, bounds.Top );
		painter.Scale( k );
		var board = new Rect( 0f, 0f, Design.x, bounds.Height / k );

		Look.Box( painter, board, WorldTheme.BgSolid, 18f, Look.Rgba( 90, 150, 220, 0.55f ), 4f );
		var area = Look.Inset( board, 28f, 22f );

		var lane = Lane.Of( this );
		var director = lane?.Director;
		var practice = director?.Mode == GameDirector.LaneMode.Practice;
		var over = director?.GameOver ?? false;

		// Header: LANE n, and the game state on the right.
		var laneStyle = Look.Style( 28f, Color.White, TextFlag.LeftTop, 800, 2f );
		var laneSize = panel.Measure( painter, "LANE", laneStyle );
		var space = panel.Measure( painter, "a a", laneStyle ).x - panel.Measure( painter, "aa", laneStyle ).x;
		panel.Line( painter, area.Left, area.Top, "LANE", laneStyle );
		panel.Line( painter, area.Left + laneSize.x + space, area.Top, ((lane?.Index ?? 0) + 1).ToString(), laneStyle.WithColor( Look.LaneBlue ) );
		var stateColour = practice ? Look.PracticePurple : over ? WorldTheme.Accent : Look.White( 0.45f );
		panel.DrawText( painter, new Rect( area.Left, area.Top, area.Width, laneSize.y ), practice ? "PRACTICE" : over ? "GAME OVER" : "IN PLAY",
			Look.Style( 16f, stateColour, TextFlag.RightCenter, 700 ) );

		var top = area.Top + laneSize.y + 10f;

		if ( practice )
		{
			var banner = ScoreCard.PracticeBanner( panel, painter, area.Left, top, 34f, 5f, 20f, 10f, 10f, 2f );
			ScoreCard.RightPair( panel, painter, area.Right, top + banner.y * 0.5f, "DRILL:", director.Drill.ToString().ToUpper(), 20f,
				Look.White( 0.55f ), Look.PracticePurple );
			top += banner.y + 14f;

			top += panel.Line( painter, area.Left, top, "THROW QUEUE", Look.Style( 16f, Look.White( 0.4f ), letterSpacing: 3f ) ) + 10f;

			var queue = director.RosterNames?.ToList() ?? new();
			if ( queue.Count == 0 )
				panel.Line( painter, area.Left + 4f, top + 8f, "Waiting for bowlers — get in line at the lane controls.", Look.Style( 20f, Look.White( 0.45f ) ) );
			else
				ScoreCard.DrawQueue( panel, painter, area.Left, top, area.Width, queue, director.CurrentPlayer, Queue );
			return;
		}

		var players = director?.BuildScoreView() ?? new();
		ScoreCard.DrawGrid( panel, painter, area.Left, top, players, Grid );
	}
}
