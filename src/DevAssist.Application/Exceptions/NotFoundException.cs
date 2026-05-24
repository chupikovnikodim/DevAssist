namespace DevAssist.Application.Exceptions;

public sealed class NotFoundException : Exception
{
    public NotFoundException(string entity, Guid id)
        : base($"{entity} with id '{id}' was not found.") { }
}
