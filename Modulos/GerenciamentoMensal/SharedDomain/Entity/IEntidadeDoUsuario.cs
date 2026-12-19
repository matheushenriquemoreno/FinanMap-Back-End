namespace SharedDomain.Entity;

/// <summary>
/// Marca entidades que pertencem a um usuário/contexto de dados específico (multi-tenant).
/// Usada pelas validações de autorização centralizadas e pelo filtro de defesa em profundidade do repositório base.
/// </summary>
public interface IEntidadeDoUsuario : IEntityBase
{
    string UsuarioId { get; }
}
