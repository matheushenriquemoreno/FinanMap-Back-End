using System.Text.Json.Serialization;

namespace System;

public class Error
{
    public const string MensagemErroInternoPadrao = "Ocorreu um erro interno inesperado. Tente novamente mais tarde.";

    public string Message { get; set; }

    protected TypeError Type { get; set; }

    [JsonIgnore]
    public Exception? ExceptionOriginal { get; }

    private Error(string message, TypeError typeError, Exception? exceptionOriginal = null)
    {
        Message = message;
        Type = typeError;
        ExceptionOriginal = exceptionOriginal;
    }

    public TypeError GetType()
    {
        return Type;
    }

    public static Error Validation(string message) =>
        new Error(message, TypeError.Validation);

    public static Error NotFound(string message) =>
        new Error(message, TypeError.NotFound);

    public static Error Forbidden(string message) =>
        new Error(message, TypeError.Forbidden);

    public static Error Exception(Exception ex) =>
        new Error(MensagemErroInternoPadrao, TypeError.Exception, ex);

    public static Error Exception(string message, Exception ex) =>
        new Error(MensagemErroInternoPadrao, TypeError.Exception, ex);
}

public enum TypeError
{
    // Erros Voltados a validação 
    Validation = 1,

    // Erros voltados a não existencia de um registro
    NotFound = 2,

    // Erro para quando uma Exception for lancada
    Exception = 3,

    // Erro para quando o usuário não tem permissão
    Forbidden = 4,
}
