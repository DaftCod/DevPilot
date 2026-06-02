namespace DevPilot.Domain.Exceptions;

public class ReviewParseException : Exception
{
    public ReviewParseException(string message) : base(message) { }
    public ReviewParseException(string message, Exception inner) : base(message, inner) { }
}
