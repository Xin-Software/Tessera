using System.Globalization;

namespace Tessera.Css.Models.Nodes.Common;

public sealed class NumberNode : ICssParsingNode<double>
{
    public bool TryMatch(CssTokenStream stream, out double result)
    {
        var mark = stream.Mark();
        var token = stream.Peek();

        if (token.Type == CssTokenType.Number &&
            double.TryParse(token.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out result))
        {
            if (!double.IsFinite(result))
            {
                stream.Reset(mark);
                result = default;
                return false;
            }

            stream.Consume();
            return true;
        }

        stream.Reset(mark);
        result = default;
        return false;
    }
}