using Encurtador.Application.Services;

namespace Encurtador.Tests.Services;

public class CodeGeneratorTests
{
    private const string AmbiguousCharacters = "0O1lI";

    [Fact]
    public void Generate_ReturnsExactlySevenCharacters()
    {
        var code = new CodeGenerator().Generate();

        Assert.Equal(7, code.Length);
    }

    [Fact]
    public void Generate_UsesOnlyCharactersFromTheAlphabet()
    {
        var generator = new CodeGenerator();

        for (var i = 0; i < 1000; i++)
        {
            Assert.All(generator.Generate(), c => Assert.Contains(c, CodeGenerator.Alphabet));
        }
    }

    [Fact]
    public void Alphabet_IsAlphanumericWithoutAmbiguousCharacters()
    {
        Assert.All(CodeGenerator.Alphabet, c => Assert.True(char.IsAsciiLetterOrDigit(c)));
        Assert.All(AmbiguousCharacters, c => Assert.DoesNotContain(c, CodeGenerator.Alphabet));
        Assert.Equal(CodeGenerator.Alphabet.Length, CodeGenerator.Alphabet.Distinct().Count());
    }

    [Fact]
    public void Generate_ProducesDifferentCodesAcrossCalls()
    {
        var generator = new CodeGenerator();

        var codes = Enumerable.Range(0, 100).Select(_ => generator.Generate()).ToHashSet();

        Assert.True(codes.Count > 1);
    }
}
