// whitelist <obj-dir> <managed-dir>: every API whitelist violation in the game, as the editor
// reports them (SB500). The editor enforces the whitelist while compiling, with Sandbox.Compiling's
// AccessWalker over each syntax tree; this runs that same walker over the sources and references
// `check` wrote to <obj-dir>, so it is the editor's answer rather than a re-reading of the rules.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

if ( args.Length < 2 )
{
	Console.Error.WriteLine( "usage: whitelist <obj-dir> <managed-dir>" );
	return 2;
}

var obj = Path.GetFullPath( args[0] );
var managed = Path.GetFullPath( args[1] );

// Roslyn and the rules come from game/bin/managed, the versions the editor compiles with.
AssemblyLoadContext.Default.Resolving += ( _, name ) =>
{
	var path = Path.Combine( managed, name.Name + ".dll" );
	return File.Exists( path ) ? AssemblyLoadContext.Default.LoadFromAssemblyPath( path ) : null;
};

return Check.Run( obj );

static class Check
{
	// Separate, and not inlined, so the resolving hook above is installed before anything here
	// makes the runtime load Roslyn or Sandbox.Compiling.
	[MethodImpl( MethodImplOptions.NoInlining )]
	public static int Run( string obj )
	{
		var sources = File.ReadAllLines( Path.Combine( obj, "whitelist.sources" ) ).Where( x => x.Length > 0 );
		var refs = File.ReadAllLines( Path.Combine( obj, "whitelist.refs" ) ).Where( x => x.Length > 0 );

		// The check project's own settings: LangVersion 14, SANDBOX;DEBUG;TRACE, nullable off.
		var parse = new Microsoft.CodeAnalysis.CSharp.CSharpParseOptions( (Microsoft.CodeAnalysis.CSharp.LanguageVersion)1400,
			preprocessorSymbols: ["SANDBOX", "DEBUG", "TRACE"] );
		var trees = sources.Select( p => Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText( File.ReadAllText( p ), parse, p ) ).ToList();
		var compilation = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create( "package.gamah.terryball", trees,
			refs.Select( r => Microsoft.CodeAnalysis.MetadataReference.CreateFromFile( r ) ),
			new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions( Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary ) );

		// AccessWalker is internal to Sandbox.Compiling.
		var walkerType = typeof( Sandbox.Compiler ).Assembly.GetType( "Sandbox.AccessWalker", throwOnError: true );
		var diagnosticsProp = walkerType.GetProperty( "Diagnostics" );

		var found = new List<Microsoft.CodeAnalysis.Diagnostic>();
		foreach ( var tree in trees )
		{
			var walker = (Microsoft.CodeAnalysis.CSharp.CSharpSyntaxWalker)Activator.CreateInstance( walkerType,
				BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null,
				[compilation.GetSemanticModel( tree ), null, null], null );
			walker.Visit( tree.GetRoot() );
			found.AddRange( (IEnumerable<Microsoft.CodeAnalysis.Diagnostic>)diagnosticsProp.GetValue( walker ) );
		}

		var root = Directory.GetCurrentDirectory() + Path.DirectorySeparatorChar;
		foreach ( var d in found.OrderBy( x => x.Location.SourceTree?.FilePath ).ThenBy( x => x.Location.SourceSpan.Start ) )
		{
			var at = d.Location.GetLineSpan();
			Console.WriteLine( $"{at.Path.Replace( root, "" )}({at.StartLinePosition.Line + 1}): {d.Id}: {d.GetMessage()}" );
		}

		if ( found.Count == 0 )
		{
			Console.WriteLine( $"whitelist: {trees.Count} files clean" );
			return 0;
		}

		Console.WriteLine( $"whitelist: {found.Count} prohibited use(s)" );
		return 1;
	}
}
