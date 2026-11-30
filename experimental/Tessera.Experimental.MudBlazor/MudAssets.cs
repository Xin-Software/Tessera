namespace Tessera.Experimental.MudBlazor;

public sealed class MudAssets(string css)
{
    public string Css { get; } = css;
    public string ScriptStatus { get; set; } = "loading";
}
