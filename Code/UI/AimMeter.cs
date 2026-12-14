using System;
using System.Collections.Generic;
using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The guided-throw step meter, drawn: the step name, a caret on a track, the sweet-spot tick(s) on
/// POWER/SPIN, a centre reference on the directional steps, the committed steps as dimmed ghost
/// tracks above, and four step pips. The bowler's own HUD (<see cref="ThrowAimHud"/>) and the
/// spectators' banner over the feed board (<see cref="AimFeedBanner"/>) draw it at their own sizes.
/// </summary>
public static class AimMeter
{
	/// <summary>What the meter shows.</summary>
	public readonly record struct State(
		string Title,
		IReadOnlyList<(string Label, float Caret, bool Center)> Ghosts,
		float Caret,
		float Sweet,
		bool TwoSided,
		int Step,
		IReadOnlyList<(string Text, float Font, float Gap)> Hints );

	/// <summary>One surface's sizes, in its layout pixels.</summary>
	public sealed record Sizes
	{
		public float Width { get; init; }
		public float Background { get; init; }
		public float TitleFont { get; init; }
		public float TitleGap { get; init; }
		public float GhostLabelWidth { get; init; }
		public float GhostLabelFont { get; init; }
		public float GhostTrack { get; init; }
		public float GhostCaret { get; init; }
		public float Track { get; init; }
		public float Sweet { get; init; }
		public float Caret { get; init; }
		public float Glow { get; init; }
		public float PipGap { get; init; }
		public float PipsTop { get; init; }
		public float Pip { get; init; }
	}

	static readonly Color TrackFill = Look.Rgba( 46, 51, 64, 0.95f );
	static readonly Color GhostFill = Look.Rgba( 46, 51, 64, 0.9f );
	static readonly Color PipOff = Look.Rgb( 70, 76, 92 );

	const float PadX = 20f;
	const float PadY = 12f;
	const float GhostGap = 5f;

	/// <summary>The meter's height for <paramref name="state"/>, so a caller can anchor it by its
	/// bottom edge.</summary>
	public static float Height( PaintPanel panel, Painter painter, State state, Sizes s )
	{
		var h = PadY * 2f;
		h += panel.Measure( painter, state.Title, TitleStyle( s ) ).y + s.TitleGap;
		if ( state.Ghosts.Count > 0 )
			h += state.Ghosts.Count * GhostRow( panel, painter, s ) + (state.Ghosts.Count - 1) * GhostGap + s.TitleGap;
		h += s.Track + s.PipsTop + s.Pip;
		foreach ( var hint in state.Hints )
			h += hint.Gap + panel.Measure( painter, hint.Text, Look.Style( hint.Font, Color.White ) ).y;
		return h;
	}

	static TextStyle TitleStyle( Sizes s ) => Look.Style( s.TitleFont, Color.White, TextFlag.CenterTop, 700, 1f );

	static float GhostRow( PaintPanel panel, Painter painter, Sizes s ) =>
		MathF.Max( s.GhostTrack + 4f, panel.Measure( painter, "LINE", Look.Style( s.GhostLabelFont, Color.White, weight: 600 ) ).y );

	/// <summary>Draw the meter with its top-left at <paramref name="x"/>, <paramref name="y"/>.</summary>
	public static void Draw( PaintPanel panel, Painter painter, float x, float y, State state, Sizes s )
	{
		var height = Height( panel, painter, state, s );
		Look.Box( painter, new Rect( x, y, s.Width, height ), Color.Black.WithAlpha( s.Background ), 12f );

		var left = x + PadX;
		var width = s.Width - PadX * 2f;
		var top = y + PadY;

		var title = TitleStyle( s );
		var titleH = panel.Measure( painter, state.Title, title ).y;
		panel.DrawText( painter, new Rect( left, top, width, titleH ), state.Title, title );
		top += titleH + s.TitleGap;

		// The committed steps, oldest at the top, dimmed.
		if ( state.Ghosts.Count > 0 )
		{
			var rowH = GhostRow( panel, painter, s );
			using ( var _ = painter.Scope() )
			{
				painter.Opacity = 0.55f;
				foreach ( var g in state.Ghosts )
				{
					panel.DrawText( painter, new Rect( left, top, s.GhostLabelWidth, rowH ), g.Label,
						Look.Style( s.GhostLabelFont, Look.White( 0.75f ), TextFlag.LeftCenter, 600, 1f ) );

					var track = new Rect( left + s.GhostLabelWidth + 8f, top + (rowH - s.GhostTrack) * 0.5f,
						width - s.GhostLabelWidth - 8f, s.GhostTrack );
					Look.Box( painter, track, GhostFill, s.GhostTrack * 0.5f );
					if ( g.Center )
						Look.Box( painter, new Rect( track.Center.x - 1f, track.Top + 1f, 2f, track.Height - 2f ), Look.White( 0.22f ), 0f );
					Look.Box( painter, new Rect( track.Left + track.Width * g.Caret - s.GhostCaret * 0.5f, track.Top - 2f, s.GhostCaret, track.Height + 4f ),
						Look.MeterBlue, s.GhostCaret * 0.5f );

					top += rowH + GhostGap;
				}
			}

			top += s.TitleGap - GhostGap;
		}

		var bar = new Rect( left, top, width, s.Track );
		Look.Box( painter, bar, TrackFill, s.Track * 0.5f );

		// Centre reference on the directional steps (lane centre / straight aim / no hook).
		if ( state.TwoSided || state.Sweet < 0f )
			Look.Box( painter, new Rect( bar.Center.x - 1f, bar.Top + 2f, 2f, bar.Height - 4f ), Look.White( 0.28f ), 0f );

		// Sweet-spot tick(s): one on POWER, mirrored either side of centre on SPIN.
		if ( state.TwoSided )
		{
			Tick( painter, bar, (1f - state.Sweet) * 0.5f, s.Sweet );
			Tick( painter, bar, (1f + state.Sweet) * 0.5f, s.Sweet );
		}
		else if ( state.Sweet >= 0f )
		{
			Tick( painter, bar, state.Sweet, s.Sweet );
		}

		var caret = new Rect( bar.Left + bar.Width * Math.Clamp( state.Caret, 0f, 1f ) - s.Caret * 0.5f, bar.Top - 4f, s.Caret, bar.Height + 8f );
		painter.RectShadow( caret, s.Caret * 0.5f, Look.MeterBlue.WithAlpha( 0.8f ), s.Glow, 1f );
		Look.Box( painter, caret, Look.MeterBlue, s.Caret * 0.5f );
		top += s.Track + s.PipsTop;

		var pipsWidth = 4f * s.Pip + 3f * s.PipGap;
		var px = x + (s.Width - pipsWidth) * 0.5f;
		for ( var i = 0; i < 4; i++ )
		{
			Look.Dot( painter, new Vector2( px + s.Pip * 0.5f, top + s.Pip * 0.5f ), s.Pip * 0.5f, i < state.Step ? Look.MeterBlue : PipOff );
			px += s.Pip + s.PipGap;
		}
		top += s.Pip;

		foreach ( var hint in state.Hints )
		{
			top += hint.Gap;
			var style = Look.Style( hint.Font, Look.White( 0.7f ), TextFlag.CenterTop );
			var h = panel.Measure( painter, hint.Text, style ).y;
			panel.DrawText( painter, new Rect( left, top, width, h ), hint.Text, style );
			top += h;
		}
	}

	static void Tick( Painter painter, Rect bar, float at, float width ) =>
		Look.Box( painter, new Rect( bar.Left + bar.Width * at - width * 0.5f, bar.Top - 3f, width, bar.Height + 6f ), Look.White( 0.9f ), width * 0.5f );
}
