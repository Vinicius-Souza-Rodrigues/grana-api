namespace Tests.Shared;

public sealed class RelogioAjustavel(DateTimeOffset agora) : TimeProvider
{
    private DateTimeOffset _agora = agora;

    public override DateTimeOffset GetUtcNow() => _agora;

    public void Avancar(TimeSpan tempo) => _agora = _agora.Add(tempo);
}
