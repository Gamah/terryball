using System;
using System.Linq;
using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// Top-right ten-frame scoreboard, the way an alley monitor shows it: a row per player with each
/// frame's marks over its running total (<see cref="ScoreCard"/>). In Practice the card is moot and
/// the live throw queue replaces it. Scoring is <see cref="GameDirector.BuildScoreView"/>'s.
/// </summary>
/// <remarks>Only for a player joined to a lane.</remarks>
public sealed class ScoreBoard : PaintOverlay
{
	static readonly ScoreCard.Grid Grid = new()
	{
		NameWidth = 78f, NameFont = 13f, NameWeight = 600,
		TotalWidth = 52f, TotalLabelFont = 9f, TotalFont = 20f,
		Cell = 46f, TenthCell = 72f, NumberFont = 9f,
		Mark = 20f, MarkFont = 13f, MarkGap = 1f,
		ScoreHeight = 22f, ScoreFont = 14f,
		RowGap = 4f, IdleOpacity = 0.85f,
		ActiveFrame = Look.Amber.WithAlpha( 0.18f ),
		CellLine = Look.White( 0.18f ), MarkLine = Look.White( 0.14f ),
		Split = () => Look.Amber,
	};

	static readonly ScoreCard.Queue Queue = new()
	{
		NumberWidth = 22f, NumberFont = 13f, NameFont = 14f,
		PadX = 6f, PadY = 3f, Radius = 5f, RowGap = 3f,
		Current = () => (Look.Amber.WithAlpha( 0.16f ), Look.Amber),
		IdleNumber = Look.White( 0.4f ),
	};

	const float PadX = 16f;
	const float PadY = 14f;

	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		if ( !(TerryAvatar.Local( Scene )?.Joined ?? false) )
			return;

		var director = Lane.ForLocalPlayer( Scene )?.Director;
		var practice = director?.Mode == GameDirector.LaneMode.Practice;
		var width = ScoreCard.GridWidth( Grid );

		// Measured first, drawn second: the card's height is its content's.
		var header = Look.Style( 18f, Color.White, TextFlag.LeftTop, practice ? 800 : 700, practice ? 3f : 0f );
		var headerH = panel.Measure( painter, "SCOREBOARD", header ).y;

		var x = bounds.Right - 24f - width - PadX * 2f;
		var y = bounds.Top + 24f;

		if ( practice )
		{
			var queue = director.RosterNames?.ToList() ?? new();
			var empty = Look.Style( 13f, Look.White( 0.45f ) );
			var bodyH = queue.Count == 0
				? panel.Measure( painter, "W", empty ).y
				: ScoreCard.QueueHeight( panel, painter, queue.Count, Queue );
			var card = new Rect( x, y, width + PadX * 2f, PadY * 2f + headerH + 8f + bodyH );
			Look.Box( painter, card, Color.Black.WithAlpha( 0.36f ), 10f );

			var inner = Look.Inset( card, PadX, PadY );
			panel.DrawText( painter, new Rect( inner.Left, inner.Top, inner.Width, headerH ), "PRACTICE MODE", header.WithColor( Look.PracticePurple ) );
			panel.DrawText( painter, new Rect( inner.Left, inner.Top, inner.Width, headerH ), director.Drill.ToString().ToUpper(),
				Look.Style( 11f, Look.White( 0.5f ), TextFlag.RightCenter, 600 ) );

			var top = inner.Top + headerH + 8f;
			if ( queue.Count == 0 )
				panel.DrawText( painter, new Rect( inner.Left, top, inner.Width, bodyH ), "Waiting for bowlers — get in line at the lane.", empty );
			else
				ScoreCard.DrawQueue( panel, painter, inner.Left, top, inner.Width, queue, director.CurrentPlayer, Queue );
			return;
		}

		var players = director?.BuildScoreView() ?? new();
		var over = director?.GameOver ?? false;

		var gridH = ScoreCard.GridHeight( panel, painter, players.Count, Grid );
		var frame = new Rect( x, y, width + PadX * 2f, PadY * 2f + headerH + (players.Count > 0 ? 8f + gridH : 0f) );
		Look.Box( painter, frame, Color.Black.WithAlpha( 0.36f ), 10f );

		var area = Look.Inset( frame, PadX, PadY );
		panel.DrawText( painter, new Rect( area.Left, area.Top, area.Width, headerH ), "SCOREBOARD", header );
		panel.DrawText( painter, new Rect( area.Left, area.Top, area.Width, headerH ), over ? "GAME OVER — press P" : "press P to reset",
			Look.Style( 11f, over ? Look.Amber : Look.White( 0.5f ), TextFlag.RightCenter, 600 ) );

		if ( players.Count > 0 )
			ScoreCard.DrawGrid( panel, painter, area.Left, area.Top + headerH + 8f, players, Grid );
	}
}
