using Application.DTOs;
using Application.Interfaces;
using Domain.Compartilhamento.Entity;
using Domain.Entity;
using Domain.Enum;
using Domain.Login.Interfaces;
using Domain.Repository;

namespace Application.Implementacoes
{
    public class CategoriaService : ICategoriaService
    {
        private readonly ICategoriaRepository _categoriaRepository;
        private readonly IUsuarioLogado _usuarioLogado;

        public CategoriaService(ICategoriaRepository categoriaRepository, IUsuarioLogado usuarioLogado)
        {
            _categoriaRepository = categoriaRepository;
            _usuarioLogado = usuarioLogado;
        }

        public async Task<Result<ResultCategoriaDTO>> Adicionar(CreateCategoriaDTO categoriaDTO)
        {
            var permissao = _usuarioLogado.ValidarPermissaoEscrita<ResultCategoriaDTO>();
            if (permissao.IsFailure)
                return permissao;

            if (_categoriaRepository.CategoriaJaExiste(categoriaDTO.Nome, _usuarioLogado.IdContextoDados, categoriaDTO.Tipo.Value))
                return Result.Failure<ResultCategoriaDTO>(Error.Validation("Não e possivel criar categorias duplicadas!"));

            var categoria = new Categoria(categoriaDTO.Nome, categoriaDTO.Tipo.Value, _usuarioLogado.IdContextoDados);

            categoria = await _categoriaRepository.Add(categoria);

            return Result.Success(ResultCategoriaDTO.Mapear(categoria));
        }

        public async Task<Result<ResultCategoriaDTO>> Atualizar(UpdateCategoriaDTO categoriaDTO)
        {
            var permissao = _usuarioLogado.ValidarPermissaoEscrita<ResultCategoriaDTO>();
            if (permissao.IsFailure)
                return permissao;

            var categoria = await _categoriaRepository.GetById(categoriaDTO.Id);

            var acesso = _usuarioLogado.ValidarAcessoLeitura<ResultCategoriaDTO>(categoria, "Categoria informada não existe!");
            if (acesso.IsFailure)
                return acesso;

            categoria.AtualizarNome(categoriaDTO.Nome);

            await _categoriaRepository.Update(categoria);

            return Result.Success(ResultCategoriaDTO.Mapear(categoria));
        }

        public async Task<Result> Excluir(string id)
        {
            var permissao = _usuarioLogado.ValidarPermissaoEscrita();
            if (permissao.IsFailure)
                return permissao;

            var categoria = await _categoriaRepository.GetById(id);

            var acesso = _usuarioLogado.ValidarAcessoLeitura(categoria, "Categoria informada não existe!");
            if (acesso.IsFailure)
                return acesso;

            if (await _categoriaRepository.CategoriaPossuiVinculo(categoria))
                return Result.Failure(Error.Validation("Categoria informada possui vinculos realizados, por favor removas e após realize a exclusão!"));

            await _categoriaRepository.Delete(categoria);

            return Result.Success();
        }

        public async Task<Result<List<ResultCategoriaDTO>>> ObterCategoria(TipoCategoria tipoCategoria, string nome)
        {
            var categorias = await _categoriaRepository.GetCategorias(tipoCategoria, nome, _usuarioLogado.IdContextoDados);

            return Result.Success(categorias.Select(ResultCategoriaDTO.Mapear).ToList());
        }

        public async Task<Result<ResultCategoriaDTO>> ObterPeloID(string id)
        {
            var categoria = await _categoriaRepository.GetById(id);

            var acesso = _usuarioLogado.ValidarAcessoLeitura<ResultCategoriaDTO>(categoria, "Categoria informada não existe!");
            if (acesso.IsFailure)
                return acesso;

            return Result.Success(ResultCategoriaDTO.Mapear(categoria));
        }
    }
}
