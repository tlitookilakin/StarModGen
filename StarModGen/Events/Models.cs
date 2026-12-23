using StarModGen.Helpers;
using System.Collections.Generic;

namespace StarModGen.Events;

partial class EventBusTemplate(string rootname, IEnumerable<string> events)
{
	public string Root => rootname;

	public IEnumerable<string> Events => events;
}

partial class BusStubTemplate(string rootname) : TemplateBase
{
	public string Root => rootname;
}

public record class Handler(string type, string handler);
public record class Hook(string type, string hook);