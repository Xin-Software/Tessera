using System;
using System.Collections.Generic;
using System.Linq;
using Tessera.Core.Scheduling.Pipeline;

namespace Tessera.Core.Scheduling.Pipeline.Stages;

public sealed class UpdateStage
{
	private readonly IUpdateSource[] _sources;

	public UpdateStage(IEnumerable<IUpdateSource> sources)
	{
		if (sources is null)
			throw new ArgumentNullException(nameof(sources));

		_sources = sources as IUpdateSource[] ?? sources.ToArray();
	}

	public async ValueTask ExecuteAsync(PipelineState state, UpdateContext context, CancellationToken cancellationToken = default)
	{
		if (state is null)
			throw new ArgumentNullException(nameof(state));

		var wantsContinuous = false;

		foreach (var source in _sources)
		{
			if (await source.UpdateAsync(context, cancellationToken).ConfigureAwait(false))
				wantsContinuous = true;
		}

		state.WantsContinuous |= wantsContinuous;
	}
}
