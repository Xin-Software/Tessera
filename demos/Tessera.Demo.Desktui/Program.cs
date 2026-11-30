using Tessera.Desktui;
using Tessera.Demo.Desktui;

if (args is ["--help"] or ["-h"] || args.Length > 1)
{
    Console.WriteLine("Usage: desktui [starting-directory]");
    return args.Length > 1 ? 2 : 0;
}
if (Console.IsInputRedirected || Console.IsOutputRedirected)
{
    Console.Error.WriteLine("Desktui needs an interactive terminal.");
    return 2;
}
string directory = args.FirstOrDefault() ?? Environment.CurrentDirectory;
if (!Directory.Exists(directory))
{
    Console.Error.WriteLine("Starting directory does not exist or is inaccessible.");
    return 2;
}
await DesktopHost.RunAsync(Path.GetFullPath(directory), BuiltInApps.All);
return 0;
