namespace Tessera.Core.Nodes;

public sealed class NodePropertyContext : IPropertyContext
{
    private readonly Node _node;
    private readonly IAmbientPropertyContext _ambientContext;

    public NodePropertyContext(Node node, IAmbientPropertyContext? ambientContext = null)
    {
        _node = node;
        _ambientContext = ambientContext ?? AmbientPropertyContext.Empty;
    }

    public bool TryGet<T>(out T value)
    {
        if (typeof(IContextComponent).IsAssignableFrom(typeof(T)) &&
            _node.TryGet(out value))
        {
            return true;
        }

        if (_ambientContext.TryGet(out value))
        {
            return true;
        }
        
        value = default!;
        return false;
    }
}