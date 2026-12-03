using Encurtador.Application.Services;

namespace Encurtador.Tests.Fakes;

public class SequenceCodeGenerator(params string[] codes) : ICodeGenerator
{
    private int next;

    public string Generate()
    {
        return codes[Math.Min(next++, codes.Length - 1)];
    }
}
