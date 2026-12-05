using SharedDomain.Entity;

namespace Domain.Entity
{
    public class Despesa : Transacao, IClone<Despesa>
    {
        public string IdDespesaAgrupadora { get; set; }
        public Despesa Agrupadora { get; set; }

        public bool? DespesaAgrupadora { get; protected set; }
        public int? QuantidadeRegistros { get; protected set; } = 0;

        // Campos para recorrência e parcelamento
        public string DespesaOrigemId { get; set; }
        public bool IsParcelado { get; set; }
        public bool IsRecorrente { get; set; }
        public int? ParcelaAtual { get; set; }
        public int? TotalParcelas { get; set; }

        // Indica se a despesa foi paga. É apenas informativo na listagem e
        // não afeta nenhum total ou contagem (AcumuladoMensal soma todas as
        // despesas do mês, pagas ou não). Documentos antigos sem o campo
        // desserializam como false (não paga), que é o comportamento esperado.
        public bool Paga { get; private set; }

        public void MarcarComoPaga()
        {
            Paga = true;
        }

        public void DesmarcarComoPaga()
        {
            Paga = false;
        }

        public Despesa(int ano, int mes, string descricao, decimal valor, Categoria categoria, Usuario usuario)
            : base(ano, mes, descricao, valor, categoria, usuario)
        {
        }

        public void AdicionarDespesaAgrupadora(Despesa despesaAgrupadora)
        {
            IdDespesaAgrupadora = despesaAgrupadora.Id;
        }

        public void RemoverDespesaAgrupadora()
        {
            IdDespesaAgrupadora = null;
        }

        public void MarcarDespesaComoAgrupadora()
        {
            DespesaAgrupadora = true;
            QuantidadeRegistros++;
        }

        public void DefinirQuantidadeRegistrosAgrupados(int quantidadeRegistros)
        {
            QuantidadeRegistros = quantidadeRegistros;
            DespesaAgrupadora = quantidadeRegistros > 0;
        }

        private void DesmarcarDespesaComoAgrupadora()
        {
            DespesaAgrupadora = false;
            QuantidadeRegistros = 0;
        }

        public void DiminuirAgrupamento(Despesa despesaDesvinculada)
        {
            QuantidadeRegistros--;

            if (QuantidadeRegistros <= 0)
            {
                DesmarcarDespesaComoAgrupadora();
            }

            this.Valor = this.Valor - despesaDesvinculada.Valor;
        }

        public bool EstaAgrupada()
        {
            return !string.IsNullOrEmpty(IdDespesaAgrupadora);
        }

        public bool EhAgrupadora()
        {
            return DespesaAgrupadora.HasValue && DespesaAgrupadora.Value;
        }

        public Despesa Clone()
        {
            Despesa clone = (Despesa)this.MemberwiseClone();
            clone.Id = string.Empty;
            // Uma despesa replicada para outro mês (ou uma agrupadora clonada)
            // nasce sempre como não paga, mesmo que a origem esteja paga.
            clone.Paga = false;
            return clone;
        }

        protected override bool CategoriaEhValida(Categoria categoria)
        {
            if (categoria.Tipo == Enum.TipoCategoria.Despesa)
                return true;

            return false;
        }
    }
}
