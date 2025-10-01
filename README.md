# KnightMovementService
Simple http server returning shortest knight path.

In this solution, the `IServer` implementation, other ASP.NET features, and any HTTP methods beyond
`POST` were intentionally excluded to comply with the task requirements.
Additionally, no dependency injection container was used, and the server implementation does
not support `Transfer-Encoding: chunked`, in order to keep it simple.