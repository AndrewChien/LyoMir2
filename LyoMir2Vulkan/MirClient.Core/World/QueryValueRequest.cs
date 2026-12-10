namespace MirClient.Core.World;

public readonly record struct QueryValueRequest(string Prompt, byte Mode, byte MaxLength);
