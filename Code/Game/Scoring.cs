using System;
using System.Collections.Generic;
using System.Linq;

namespace Terryball;

/// <summary>
/// Ten-pin scoring, the roster's wire encoding and the frame rules, with no engine types, so
/// <c>Tests/</c> runs it outside the editor. A frame is the pins felled per ball: one or two balls,
/// three in the 10th, where a cleared deck re-racks.
/// </summary>
public static class Scoring
{
	/// <summary>After the latest ball of <paramref name="frame"/>: is the bowler's frame over, and if
	/// not, is the next ball thrown at a fresh rack rather than the standing leave?</summary>
	public static (bool done, bool fresh) AfterBall( IReadOnlyList<int> frame, bool tenth )
	{
		var ball = frame.Count;
		if ( !tenth )
			return frame[0] == 10 || ball >= 2 ? (true, false) : (false, false);

		if ( ball == 1 ) return (false, frame[0] == 10);                  // a strike clears the deck
		if ( ball == 2 )
		{
			var earnedThird = frame[0] == 10 || frame[0] + frame[1] >= 10; // strike or spare
			if ( !earnedThird ) return (true, false);
			return (false, frame[0] == 10 ? frame[1] == 10 : true);
		}
		return (true, false);                                              // third ball thrown
	}

	/// <summary>Was the ball <paramref name="ball"/> (1-based) thrown at a fresh full rack, and how many
	/// pins were standing entering it? Mirrors the 10th-frame re-rack rules of BallMarks and AfterBall.</summary>
	public static (bool fresh, int standingBefore) RackState( List<int> frame, bool tenth, int ball )
	{
		if ( !tenth )
			return ball == 1 ? (true, 10) : (false, 10 - frame[0]);

		if ( ball == 1 ) return (true, 10);
		if ( ball == 2 ) return frame[0] == 10 ? (true, 10) : (false, 10 - frame[0]);
		// ball 3
		if ( frame[0] == 10 && frame[1] == 10 ) return (true, 10);   // XX_ → fresh
		if ( frame[0] == 10 ) return (false, 10 - frame[1]);         // X,n,_ → leave from ball 2
		return (true, 10);                                          // spare then bonus → fresh
	}

	/// <summary>Consecutive fresh-rack strikes ending at the player's most recent ball (1 = just this one,
	/// 2 = double, 3 = turkey, … 12 = perfect game). Counts strike BALLS, so the 10th frame's bonus
	/// strikes extend the run.</summary>
	public static int StrikeStreak( IReadOnlyList<List<int>> frames, int curFrame )
	{
		var flags = new List<bool>();
		for ( var f = 0; f <= curFrame; f++ )
		{
			var frame = frames[f];
			var tenth = f == 9;
			for ( var b = 1; b <= frame.Count; b++ )
			{
				var (fresh, _) = RackState( frame, tenth, b );
				flags.Add( fresh && frame[b - 1] == 10 );
			}
		}
		var run = 0;
		for ( var i = flags.Count - 1; i >= 0; i-- ) { if ( flags[i] ) run++; else break; }
		return run;
	}

	/// <summary>Standard 10-pin cumulative scoring. Returns the running total per frame; the
	/// matching <paramref name="have"/> flag is false for any frame not yet fully scorable (e.g.
	/// a strike whose two bonus balls haven't been thrown).</summary>
	public static int[] ScoreThrough( IReadOnlyList<List<int>> frames, out bool[] have )
	{
		// Flatten to a roll sequence (a frames-1–9 strike is the single value 10), which the
		// classic strike/spare look-ahead walks cleanly — including the 10th frame's bonus balls.
		var rolls = new List<int>();
		foreach ( var f in frames )
			foreach ( var b in f )
				rolls.Add( b );

		var cum = new int[10];
		have = new bool[10];
		var running = 0;
		var i = 0;
		for ( var fr = 0; fr < 10 && i < rolls.Count; fr++ )
		{
			if ( fr == 9 )
			{
				// Last frame is just the sum of its balls, but only "have" it once it's complete:
				// 3 balls if the first ball is a strike or the first two make a spare, else 2.
				var need = rolls[i] == 10 || (i + 1 < rolls.Count && rolls[i] + rolls[i + 1] == 10) ? 3 : 2;
				if ( rolls.Count - i >= need )
				{
					for ( var k = i; k < rolls.Count; k++ ) running += rolls[k];
					cum[fr] = running;
					have[fr] = true;
				}
				break;
			}

			if ( rolls[i] == 10 ) // strike: 10 + next two balls
			{
				if ( i + 2 < rolls.Count ) { running += 10 + rolls[i + 1] + rolls[i + 2]; cum[fr] = running; have[fr] = true; i += 1; }
				else break;
			}
			else if ( i + 1 < rolls.Count && rolls[i] + rolls[i + 1] == 10 ) // spare: 10 + next ball
			{
				if ( i + 2 < rolls.Count ) { running += 10 + rolls[i + 2]; cum[fr] = running; have[fr] = true; i += 2; }
				else break;
			}
			else if ( i + 1 < rolls.Count ) // open frame, both balls thrown
			{
				running += rolls[i] + rolls[i + 1]; cum[fr] = running; have[fr] = true; i += 2;
			}
			else break; // only the first ball of an open frame so far
		}
		return cum;
	}

	private static string Sym( int n ) => n == 0 ? "-" : n.ToString();

	// The 1–3 mark strings shown in a frame's little boxes: X for a strike, / for a spare, - for
	// a miss, digits otherwise. The 10th frame has three boxes and its own strike/spare rules
	// per ball (a cleared deck re-racks, so a later ball can be a strike or spare in its own right).
	public static List<string> BallMarks( List<int> f, bool tenth )
	{
		if ( !tenth )
		{
			var b = new List<string> { "", "" };
			if ( f.Count >= 1 )
			{
				if ( f[0] == 10 ) { b[1] = "X"; }          // strike sits in the right box
				else
				{
					b[0] = Sym( f[0] );
					if ( f.Count >= 2 ) b[1] = f[0] + f[1] == 10 ? "/" : Sym( f[1] );
				}
			}
			return b;
		}

		var t = new List<string> { "", "", "" };
		if ( f.Count >= 1 ) t[0] = f[0] == 10 ? "X" : Sym( f[0] );
		if ( f.Count >= 2 )
			t[1] = f[0] == 10 ? (f[1] == 10 ? "X" : Sym( f[1] ))   // fresh rack after the strike
				: (f[0] + f[1] == 10 ? "/" : Sym( f[1] ));         // spare/open on the first rack
		if ( f.Count >= 3 )
		{
			// The third ball is on a fresh rack after a double-strike or a spare; otherwise it
			// continues the second ball's rack and can itself be a spare.
			var fresh = f[0] == 10 ? f[1] == 10 : true;
			t[2] = fresh ? (f[2] == 10 ? "X" : Sym( f[2] ))
				: (f[1] + f[2] == 10 ? "/" : Sym( f[2] ));
		}
		return t;
	}

	// Frames encode as "b,b;b;…" — balls comma-separated within a frame, frames semicolon-separated.
	public static string EncodeFrames( List<List<int>> frames )
		=> string.Join( ";", frames.Select( f => string.Join( ",", f ) ) );

	public static List<List<int>> DecodeFrames( string s )
	{
		var result = new List<List<int>>();
		if ( !string.IsNullOrEmpty( s ) )
		{
			foreach ( var fr in s.Split( ';' ) )
			{
				var balls = new List<int>();
				if ( fr.Length > 0 )
					foreach ( var b in fr.Split( ',' ) )
						if ( int.TryParse( b, out var v ) ) balls.Add( v );
				result.Add( balls );
			}
		}
		while ( result.Count < 10 ) result.Add( new List<int>() );
		return result;
	}

	// Splits encode as "frame.ball,frame.ball,…" — decode to per-frame sets of ball-box indices to circle.
	public static string EncodeSplits( IEnumerable<(int frame, int ball)> splits )
		=> string.Join( ",", splits.Select( s => $"{s.frame}.{s.ball}" ) );

	public static Dictionary<int, HashSet<int>> DecodeSplits( string s )
	{
		var result = new Dictionary<int, HashSet<int>>();
		if ( string.IsNullOrEmpty( s ) ) return result;
		foreach ( var tok in s.Split( ',', StringSplitOptions.RemoveEmptyEntries ) )
		{
			var fb = tok.Split( '.' );
			if ( fb.Length == 2 && int.TryParse( fb[0], out var f ) && int.TryParse( fb[1], out var b ) )
			{
				if ( !result.TryGetValue( f, out var set ) ) result[f] = set = new();
				set.Add( b );
			}
		}
		return result;
	}
}
