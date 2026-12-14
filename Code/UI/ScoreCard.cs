using System;
using System.Collections.Generic;
using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The ten-frame grid and the practice throw queue, drawn. The corner scoreboard, the lane monitor and
/// the lane controls each show both at their own size, so the sizes are a value
/// (<see cref="Grid"/>, <see cref="Queue"/>) and the drawing is shared.
/// </summary>
public static class ScoreCard
{
	/// <summary>One surface's sizes for the frame grid, in its layout pixels.</summary>
	public sealed record Grid
	{
		public float NameWidth { get; init; }
		public float NamePadLeft { get; init; }
		public float NameFont { get; init; }
		public int NameWeight { get; init; } = 700;

		/// <summary>The total printed under the name as "TOTAL n" rather than in its own column.</summary>
		public bool TotalUnderName { get; init; }
		public float TotalWidth { get; init; }
		public float TotalLabelFont { get; init; } = 9f;
		public float TotalFont { get; init; }

		public float Cell { get; init; }
		public float TenthCell { get; init; }
		public float NumberFont { get; init; }
		public float Mark { get; init; }
		public float MarkFont { get; init; }
		public float MarkGap { get; init; } = 1f;
		public float ScoreHeight { get; init; }
		public float ScoreFont { get; init; }

		public float RowGap { get; init; }
		public float RowPad { get; init; }
		public float RowRadius { get; init; }

		/// <summary>Null draws no row fill.</summary>
		public Color? ActiveRow { get; init; }
		public Color? IdleRow { get; init; }

		/// <summary>Opacity of a row whose player is not up.</summary>
		public float IdleOpacity { get; init; } = 1f;
		public Color ActiveFrame { get; init; } = Look.Amber.WithAlpha( 0.2f );
		public Color CellLine { get; init; } = Look.White( 0.15f );
		public Color MarkLine { get; init; } = Look.White( 0.16f );

		/// <summary>Circle a split's count in this colour, alley-style; null does not mark splits.</summary>
		public Func<Color> Split { get; init; }
	}

	/// <summary>The width a row of the grid takes.</summary>
	public static float GridWidth( Grid g ) => g.NameWidth + g.Cell * 9f + g.TenthCell + g.TotalWidth + g.RowPad * 2f;

	/// <summary>The height <see cref="DrawGrid"/> takes for <paramref name="rows"/> players.</summary>
	public static float GridHeight( PaintPanel panel, Painter painter, int rows, Grid g )
	{
		if ( rows <= 0 )
			return 0f;

		var number = panel.Measure( painter, "0", Look.Style( g.NumberFont, Color.White ) ).y + 2f;
		var row = number + g.Mark + g.ScoreHeight + g.RowPad * 2f;
		return rows * row + (rows - 1) * g.RowGap;
	}

	/// <summary>Draw one row per player from <paramref name="top"/> and return the height used.</summary>
	public static float DrawGrid( PaintPanel panel, Painter painter, float left, float top, IReadOnlyList<GameDirector.PlayerView> players, Grid g )
	{
		var y = top;
		var width = GridWidth( g );
		var numberHeight = panel.Measure( painter, "0", Look.Style( g.NumberFont, Color.White ) ).y + 2f;
		var cellHeight = numberHeight + g.Mark + g.ScoreHeight;
		var rowHeight = cellHeight + g.RowPad * 2f;

		foreach ( var player in players )
		{
			using var _ = painter.Scope();
			if ( !player.Active )
				painter.Opacity = g.IdleOpacity;

			var row = new Rect( left, y, width, rowHeight );
			var fill = player.Active ? g.ActiveRow : g.IdleRow;
			if ( fill is { } rowFill )
				Look.Box( painter, row, rowFill, g.RowRadius );

			var x = left + g.RowPad;
			var cellTop = y + g.RowPad;

			// The name, and under it the total when there is no total column.
			var nameRect = new Rect( x + g.NamePadLeft, cellTop, g.NameWidth - g.NamePadLeft - 8f, cellHeight );
			if ( g.TotalUnderName )
			{
				var nameStyle = Look.Style( g.NameFont, Color.White, TextFlag.LeftTop, g.NameWeight );
				var labelStyle = Look.Style( g.TotalLabelFont, Look.White( 0.5f ), TextFlag.LeftBottom );
				var totalStyle = Look.Style( g.TotalFont, Color.White, TextFlag.LeftBottom, 800 );
				var nameH = panel.Measure( painter, player.Name, nameStyle ).y;
				var totalH = panel.Measure( painter, player.Total.ToString(), totalStyle ).y;
				var stackTop = cellTop + (cellHeight - nameH - totalH) * 0.5f;
				panel.DrawText( painter, new Rect( nameRect.Left, stackTop, nameRect.Width, nameH ), player.Name, nameStyle );
				var label = panel.Measure( painter, "TOTAL ", labelStyle ).x + 4f;
				var line = new Rect( nameRect.Left, stackTop + nameH, nameRect.Width, totalH );
				panel.DrawText( painter, line, "TOTAL", labelStyle );
				panel.DrawText( painter, new Rect( line.Left + label, line.Top, line.Width - label, line.Height ), player.Total.ToString(), totalStyle );
			}
			else
			{
				panel.DrawText( painter, nameRect, player.Name, Look.Style( g.NameFont, Color.White, TextFlag.LeftCenter, g.NameWeight ) );
			}

			x += g.NameWidth;

			for ( var fr = 0; fr < player.Frames.Count; fr++ )
			{
				var frame = player.Frames[fr];
				var cw = fr == 9 ? g.TenthCell : g.Cell;
				var cell = new Rect( x, cellTop, cw, cellHeight );

				if ( frame.Active )
					Look.Box( painter, cell, g.ActiveFrame, 0f );
				Look.Box( painter, new Rect( x, cellTop, 1f, cellHeight ), g.CellLine, 0f );

				panel.DrawText( painter, new Rect( x, cellTop + 2f, cw, numberHeight - 2f ), (fr + 1).ToString(),
					Look.Style( g.NumberFont, Look.White( 0.4f ), TextFlag.CenterTop ) );

				// Ball marks, right-aligned in the cell, as an alley monitor boxes them.
				var markX = x + cw - 3f;
				for ( var bi = frame.Balls.Count - 1; bi >= 0; bi-- )
				{
					markX -= g.Mark;
					var box = new Rect( markX, cellTop + numberHeight, g.Mark, g.Mark );
					var split = g.Split is not null && frame.SplitBalls.Contains( bi );
					if ( split )
					{
						painter.Fill = Fill.None;
						painter.Stroke = Stroke.Solid( g.Split(), 2f );
						painter.Rect( box, g.Mark * 0.5f );
						painter.Stroke = Stroke.None;
					}
					else
					{
						painter.Fill = Fill.None;
						painter.Stroke = Stroke.Solid( g.MarkLine, 1f );
						painter.Rect( box );
						painter.Stroke = Stroke.None;
					}

					panel.DrawText( painter, box, frame.Balls[bi], Look.Style( g.MarkFont, Color.White, TextFlag.Center, 700 ) );
					markX -= g.MarkGap;
				}

				if ( frame.Score.HasValue )
					panel.DrawText( painter, new Rect( x, cellTop + numberHeight + g.Mark, cw, g.ScoreHeight ), frame.Score.Value.ToString(),
						Look.Style( g.ScoreFont, Color.White, TextFlag.Center, 700 ) );

				x += cw;
			}

			if ( g.TotalWidth > 0f )
			{
				var col = new Rect( x + 8f, cellTop, g.TotalWidth - 8f, cellHeight );
				var labelStyle = Look.Style( g.TotalLabelFont, Look.White( 0.4f ), TextFlag.CenterTop );
				var totalStyle = Look.Style( g.TotalFont, Color.White, TextFlag.CenterTop, 800 );
				var labelH = panel.Measure( painter, "TOTAL", labelStyle ).y;
				var totalH = panel.Measure( painter, player.Total.ToString(), totalStyle ).y;
				var stackTop = col.Top + (col.Height - labelH - totalH) * 0.5f;
				panel.DrawText( painter, new Rect( col.Left, stackTop, col.Width, labelH ), "TOTAL", labelStyle );
				panel.DrawText( painter, new Rect( col.Left, stackTop + labelH, col.Width, totalH ), player.Total.ToString(), totalStyle );
			}

			y += rowHeight + g.RowGap;
		}

		return players.Count == 0 ? 0f : y - top - g.RowGap;
	}

	/// <summary>One surface's sizes for the practice throw queue.</summary>
	public sealed record Queue
	{
		public float NumberWidth { get; init; }
		public float NumberFont { get; init; }
		public float NameFont { get; init; }
		public float PadX { get; init; }
		public float PadY { get; init; }
		public float Radius { get; init; }
		public float RowGap { get; init; }

		/// <summary>"UP" beside the bowler at the front; 0 prints nothing.</summary>
		public float UpFont { get; init; }
		public float UpSpacing { get; init; }

		/// <summary>The front of the queue: its fill and its text colour, read per draw.</summary>
		public Func<(Color Fill, Color Text)> Current { get; init; }
		public Color? IdleFill { get; init; }
		public Color IdleNumber { get; init; } = Look.White( 0.45f );
	}

	/// <summary>The height <see cref="DrawQueue"/> takes for <paramref name="rows"/> names.</summary>
	public static float QueueHeight( PaintPanel panel, Painter painter, int rows, Queue q )
	{
		if ( rows <= 0 )
			return 0f;

		var line = panel.Measure( painter, "Ag", Look.Style( q.NameFont, Color.White, weight: 700 ) ).y;
		return rows * (line + q.PadY * 2f) + (rows - 1) * q.RowGap;
	}

	/// <summary>Draw the queue from <paramref name="top"/>, front first, and return the height used.</summary>
	public static float DrawQueue( PaintPanel panel, Painter painter, float left, float top, float width, IReadOnlyList<string> names, int current, Queue q )
	{
		var y = top;
		var nameStyle = Look.Style( q.NameFont, Color.White, TextFlag.LeftCenter, 700 );
		var lineHeight = panel.Measure( painter, "Ag", nameStyle ).y;

		for ( var i = 0; i < names.Count; i++ )
		{
			var isCurrent = i == current;
			var (currentFill, currentText) = q.Current();
			var row = new Rect( left, y, width, lineHeight + q.PadY * 2f );

			var fill = isCurrent ? currentFill : q.IdleFill;
			if ( fill is { } f )
				Look.Box( painter, row, f, q.Radius );

			var inner = Look.Inset( row, q.PadX, q.PadY );
			panel.DrawText( painter, new Rect( inner.Left, inner.Top, q.NumberWidth, inner.Height ), (i + 1).ToString(),
				Look.Style( q.NumberFont, isCurrent ? currentText : q.IdleNumber, TextFlag.LeftCenter, 800 ) );
			panel.DrawText( painter, new Rect( inner.Left + q.NumberWidth, inner.Top, inner.Width - q.NumberWidth, inner.Height ), names[i],
				nameStyle.WithColor( isCurrent ? currentText : Color.White ) );

			if ( isCurrent && q.UpFont > 0f )
				panel.DrawText( painter, inner, "UP", Look.Style( q.UpFont, currentText, TextFlag.RightCenter, 800, q.UpSpacing ) );

			y += row.Height + q.RowGap;
		}

		return names.Count == 0 ? 0f : y - top - q.RowGap;
	}

	/// <summary>The PRACTICE MODE banner: a tinted pill with a purple border. Returns its size.</summary>
	public static Vector2 PracticeBanner( PaintPanel panel, Painter painter, float x, float y, float font, float spacing, float padX, float padY, float radius, float border )
	{
		var style = Look.Style( font, Look.PracticePurple, TextFlag.LeftTop, 800, spacing );
		var size = panel.Measure( painter, "PRACTICE MODE", style );
		var box = new Rect( x, y, size.x + padX * 2f, size.y + padY * 2f );
		Look.Box( painter, box, Look.Rgba( 155, 89, 182, 0.16f ), radius, Look.Rgba( 155, 89, 182, 0.4f ), border );
		panel.DrawText( painter, new Rect( x + padX, y + padY, size.x, size.y ), "PRACTICE MODE", style );
		return box.Size;
	}

	/// <summary>"label VALUE", the value in its own colour, right-aligned so it ends at
	/// <paramref name="right"/>, vertically centred on <paramref name="centreY"/>.</summary>
	public static void RightPair( PaintPanel panel, Painter painter, float right, float centreY, string label, string value, float font, Color labelColor, Color valueColor, int weight = 700 )
	{
		var labelStyle = Look.Style( font, labelColor, TextFlag.LeftTop, weight );
		var valueStyle = Look.Style( font, valueColor, TextFlag.LeftTop, weight );
		var space = panel.Measure( painter, "a a", labelStyle ).x - panel.Measure( painter, "aa", labelStyle ).x;
		var l = panel.Measure( painter, label, labelStyle );
		var v = panel.Measure( painter, value, valueStyle );
		var x = right - v.x - space - l.x;
		panel.Line( painter, x, centreY - l.y * 0.5f, label, labelStyle );
		panel.Line( painter, x + l.x + space, centreY - v.y * 0.5f, value, valueStyle );
	}
}
