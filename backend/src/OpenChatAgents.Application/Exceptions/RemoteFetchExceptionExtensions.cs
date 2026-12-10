using OpenChatAgents.Domain.Abstractions;

namespace OpenChatAgents.Application.Exceptions;

public static class RemoteFetchExceptionExtensions
{
    public static ApiException ToApiException(this RemoteFetchException ex) => ex.Error switch
    {
        RemoteFetchError.Disallowed or RemoteFetchError.TooLarge => ApiException.BadRequest(ex.Message),
        RemoteFetchError.NotFound => ApiException.NotFound(ex.Message),
        _ => ApiException.BadGateway(ex.Message),
    };
}
