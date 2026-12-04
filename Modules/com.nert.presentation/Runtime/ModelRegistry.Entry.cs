namespace Nert.Presentation;

public sealed partial class ModelRegistry
{
    private sealed class Entry(Model model)
    {
        public Model Model { get; } = model;
        public int References { get; set; }
    }
}
