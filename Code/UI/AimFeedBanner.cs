using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// A transparent WorldPanel just ABOVE the settee feed board (<c>LaneBuilder.BuildAimBanner</c>). While
/// the lane's bowler lines up a guided ("Aim") throw it shows their step meter (<see cref="AimMeter"/>)
/// so the seats can read the throw being set up, over the board rather than covering the shot.
/// </summary>
/// <remarks>
/// It reads the state the bowler mirrors onto their networked avatar (<see cref="TerryAvatar.AimHudActive"/>
/// and the rest, published by their <see cref="ThrowAimer"/>), so it shows exactly as long as their own
/// meter does. Its own panel because a WorldPanel clips to its surface. Sized against the layout area,
/// which is PanelSize / 2 on a WorldPanel [SOURCE]: 640 × 230 for the builder's 1280 × 460.
/// </remarks>
public sealed class AimFeedBanner : PaintOverlay
{
	static readonly AimMeter.Sizes Sizes = new()
	{
		Width = 470f, Background = 0.44f,
		TitleFont = 20f, TitleGap = 9f,
		GhostLabelWidth = 60f, GhostLabelFont = 12f, GhostTrack = 8f, GhostCaret = 5f,
		Track = 18f, Sweet = 5f, Caret = 7f, Glow = 9f,
		PipGap = 10f, PipsTop = 11f, Pip = 11f,
	};

	/// <summary>The lane's active bowler, or null when nobody is up.</summary>
	TerryAvatar Bowler
	{
		get
		{
			var id = Lane.Of( this )?.Director?.ActiveBowlerId ?? Guid.Empty;
			if ( id == Guid.Empty ) return null;
			return Scene.GetAllComponents<TerryAvatar>()
				.FirstOrDefault( a => a.IsValid() && a.GameObject.Network.Owner?.Id == id );
		}
	}

	static string StepLabel( int step ) => step switch
	{
		1 => "LINE",
		2 => "AIM",
		3 => "POWER",
		4 => "SPIN",
		_ => "",
	};

	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		var av = Bowler;
		if ( av is null || !av.AimHudActive )
			return;

		var step = av.AimStepNet;

		// The committed steps, oldest first: the set the bowler's own HUD derives from the step count
		// and the locked carets.
		var ghosts = new List<(string, float, bool)>();
		if ( step >= 2 ) ghosts.Add( ("LINE", av.AimLineCaretNet, true) );
		if ( step >= 3 ) ghosts.Add( ("AIM", av.AimAimCaretNet, true) );
		if ( step >= 4 ) ghosts.Add( ("POWER", av.AimPowerCaretNet, false) );

		var state = new AimMeter.State( StepLabel( step ), ghosts, av.AimCaretNet, av.AimSweetNet, av.AimTwoSidedNet, step,
			Array.Empty<(string, float, float)>() );

		var meterH = AimMeter.Height( panel, painter, state, Sizes );
		var meterTop = bounds.Bottom - 8f - meterH;
		AimMeter.Draw( panel, painter, bounds.Center.x - Sizes.Width * 0.5f, meterTop, state, Sizes );

		var tag = av.AimCommittedNet ? "THROWN" : "LINING UP";
		var tagStyle = Look.Style( 14f, Look.White( 0.85f ), TextFlag.Center, 700, 2f );
		var tagSize = panel.Measure( painter, tag, tagStyle );
		var tagBox = new Rect( bounds.Center.x - (tagSize.x + 22f) * 0.5f, meterTop - 5f - (tagSize.y + 6f), tagSize.x + 22f, tagSize.y + 6f );
		Look.Box( painter, tagBox, Color.Black.WithAlpha( 0.3f ), 5f );
		panel.DrawText( painter, tagBox, tag, tagStyle );
	}
}
