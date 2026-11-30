namespace Tessera.Core.Nodes;

public static class NodeQueries
{
    extension(Node node)
    {
        public bool IsDescendantOf(Node potentialAncestor)
        {
            for (var p = node.Parent; !p.IsNone; p = p.Parent)
            {
                if (!p.IsAlive)
                    break;
                if (p == potentialAncestor)
                    return true;
            }
            return false;
        }
    }
}