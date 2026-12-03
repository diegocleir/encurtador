namespace Encurtador.Application.Exceptions;

public class CodeAlreadyInUseException(string code)
    : Exception($"O código \"{code}\" já está em uso. Códigos nunca são reutilizados, mesmo quando o link expira. Escolha outro código.");
