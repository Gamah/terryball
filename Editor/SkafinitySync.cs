using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Threading.Tasks;

namespace Terryball;

/// <summary>
/// Opening the project replaces the vendored skafinity (Code/Skafinity and Assets/skafinity.config.json)
/// with skafinity's master: ../skafinity's origin/master when that checkout exists, else GitHub. The copy
/// is verbatim, so a change to it belongs upstream. scripts/skafinity/sync.sh does the same outside the editor.
/// </summary>
public static class SkafinitySync
{
	const string Repo = "Gamah/skafinity";
	const string CodeDir = "sbox/Code/Skafinity/";
	const string ConfigFile = "sbox/Assets/skafinity.config.json";

	[Event( "editor.created" )]
	static void OnEditorCreated( EditorMainWindow _ ) => Task.Run( Run );

	static async Task Run()
	{
		var zip = Path.Combine( Path.GetTempPath(), $"skafinity-{Guid.NewGuid():N}.zip" );
		try
		{
			// The project is the repo root, so the pin and the sibling checkout are found from it.
			var game = Project.Current.GetRootPath();
			var root = game;
			var pinPath = Path.Combine( root, "scripts", "skafinity", "UPSTREAM" );
			var pinned = File.Exists( pinPath ) ? File.ReadAllText( pinPath ).Trim() : "";

			string sha, prefix = "";
			var sibling = Path.GetFullPath( Path.Combine( root, "..", "skafinity" ) );
			if ( Directory.Exists( Path.Combine( sibling, ".git" ) ) )
			{
				try { Git( sibling, "fetch -q origin master" ); }
				catch ( Exception e ) { Log.Warning( $"skafinity: fetch failed, using the last fetched master: {e.Message}" ); }
				sha = Git( sibling, "rev-parse origin/master" ).Trim();
				if ( sha == pinned ) return;
				Git( sibling, $"archive --format=zip -o \"{zip}\" {sha} {CodeDir} {ConfigFile}" );
			}
			else
			{
				using var http = new HttpClient();
				http.DefaultRequestHeaders.UserAgent.ParseAdd( "terryball-skafinity-sync" );
				var head = new HttpRequestMessage( HttpMethod.Get, $"https://api.github.com/repos/{Repo}/commits/master" );
				head.Headers.Accept.ParseAdd( "application/vnd.github.sha" );
				sha = (await (await http.SendAsync( head )).EnsureSuccessStatusCode().Content.ReadAsStringAsync()).Trim();
				if ( sha == pinned ) return;
				await File.WriteAllBytesAsync( zip, await http.GetByteArrayAsync( $"https://github.com/{Repo}/archive/{sha}.zip" ) );
				prefix = $"skafinity-{sha}/";
			}

			// Unpack beside the live copy and swap, so a failure part way leaves the old copy whole.
			var live = Path.Combine( game, "Code", "Skafinity" );
			var fresh = live + ".sync";
			if ( Directory.Exists( fresh ) ) Directory.Delete( fresh, true );
			string config = null;
			using ( var archive = ZipFile.OpenRead( zip ) )
			{
				foreach ( var entry in archive.Entries )
				{
					if ( entry.Name.Length == 0 || !entry.FullName.StartsWith( prefix ) ) continue;
					var path = entry.FullName[prefix.Length..];
					if ( path == ConfigFile )
						config = new StreamReader( entry.Open() ).ReadToEnd();
					else if ( path.StartsWith( CodeDir ) )
					{
						var dest = Path.Combine( fresh, path[CodeDir.Length..] );
						Directory.CreateDirectory( Path.GetDirectoryName( dest ) );
						entry.ExtractToFile( dest );
					}
				}
			}
			if ( config is null || !File.Exists( Path.Combine( fresh, "SkafinityPlayer.cs" ) ) )
				throw new InvalidDataException( $"{sha[..7]} has no {CodeDir} or {ConfigFile}" );

			Directory.Delete( live, true );
			Directory.Move( fresh, live );
			File.WriteAllText( Path.Combine( game, "Assets", "skafinity.config.json" ), config );
			File.WriteAllText( pinPath, sha + "\n" );
			Log.Info( $"skafinity: vendored {sha[..7]}; commit Code/Skafinity and scripts/skafinity/UPSTREAM" );
		}
		catch ( Exception e )
		{
			Log.Warning( $"skafinity: sync failed, keeping the vendored copy: {e.Message}" );
		}
		finally
		{
			File.Delete( zip );
		}
	}

	static string Git( string dir, string args )
	{
		var psi = new ProcessStartInfo( "git", $"-C \"{dir}\" {args}" )
		{
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
			CreateNoWindow = true,
		};
		using var p = Process.Start( psi );
		var stdout = p.StandardOutput.ReadToEndAsync();
		var stderr = p.StandardError.ReadToEnd();
		p.WaitForExit();
		if ( p.ExitCode != 0 ) throw new InvalidOperationException( $"git {args}: {stderr.Trim()}" );
		return stdout.Result;
	}
}
