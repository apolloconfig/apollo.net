namespace Com.Ctrip.Framework.Apollo.Exceptions;

public class ApolloConfigStatusCodeException(HttpStatusCode statusCode, string message) : Exception($"[status code: {statusCode:D}] {message}")
{
    public virtual HttpStatusCode StatusCode { get; } = statusCode;

    public FormattableString FormattableMessage { get; } = $"[status code: {statusCode:D}] {message}";
}
