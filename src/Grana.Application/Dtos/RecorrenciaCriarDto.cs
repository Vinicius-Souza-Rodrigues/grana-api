namespace Application.Dtos;

public sealed record RecorrenciaCriarDto(Guid contaId, Guid categoriaId, decimal valor, int diaDoMes, DateOnly dataInicio, string descricao);
