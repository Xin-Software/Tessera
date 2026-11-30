using Tessera.Core.Geometry;

namespace Tessera.Core.Rendering;

internal static class RenderCommandExecutor
{
	public static void Execute(
		IReadOnlyList<RenderCommand> commands,
		CellBufferRenderCommandSink sink,
		int originX,
		int originY)
	{
		if (commands.Count == 0)
			return;

		for (var i = 0; i < commands.Count; i++)
		{
			var cmd = commands[i];
			switch (cmd.Kind)
			{
				case RenderCommandKind.FillBackground:
					sink.FillBackground(Translate(cmd.Rect, originX, originY), cmd.Fill);
					break;

				case RenderCommandKind.DrawBorder:
					sink.DrawBorder(Translate(cmd.Rect, originX, originY), cmd.Border);
					break;

				case RenderCommandKind.WriteText:
				{
					var x = originX + cmd.X;
					var y = originY + cmd.Y;

					if (cmd.Unbound)
						sink.WriteUnbound(x, y, cmd.Text ?? string.Empty, cmd.Foreground, cmd.Background, cmd.Style);
					else
						sink.Write(x, y, cmd.Text ?? string.Empty, cmd.Foreground, cmd.Background, cmd.Style);
					break;
				}

				default:
					throw new ArgumentOutOfRangeException(nameof(cmd.Kind), cmd.Kind, message: null);
			}
		}
	}

	private static Rectangle Translate(Rectangle rect, int dx, int dy)
		=> new(rect.X + dx, rect.Y + dy, rect.Width, rect.Height);
}
