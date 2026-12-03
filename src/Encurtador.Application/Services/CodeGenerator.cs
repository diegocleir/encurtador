using System.Security.Cryptography;

namespace Encurtador.Application.Services;

/// <summary>
/// Gera códigos automáticos de links (RF-2) com alfabeto sem caracteres ambíguos (D-3).
/// </summary>
public class CodeGenerator : ICodeGenerator
{
    public const int CodeLength = 7;

    public const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz";

    public string Generate()
    {
        return new string(RandomNumberGenerator.GetItems<char>(Alphabet, CodeLength));
    }
}
