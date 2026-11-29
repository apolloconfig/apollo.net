namespace Com.Ctrip.Framework.Apollo.Util.Http;

public class HttpResponse<T>(HttpStatusCode statusCode, T? body = default)
{
    public HttpStatusCode StatusCode { get; } = statusCode;

    public T? Body { get; } = body;
}
