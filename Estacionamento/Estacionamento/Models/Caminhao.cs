using Estacionamento.Enums;

namespace Estacionamento.Models
{

    public class Caminhao : Veiculo
    {
        private const decimal VALOR_HORA_CAMINHAO = 18m;

        public decimal TaxaCarga { get; set; }

        public Caminhao()
        {
            Tipo = TipoVeiculo.Caminhao;
        }


        public override decimal ValorHora => VALOR_HORA_CAMINHAO;

        public override decimal CalcularValor(DateTime entrada, DateTime saida)
        {
            if (saida < entrada)
                throw new ArgumentException("A data de saída não pode ser anterior à entrada.");

            TimeSpan permanencia = saida - entrada;
            int horas = CalcularHorasCobraveis(permanencia);

            decimal valorBase = horas * ValorHora;

            decimal taxa = horas > 0 ? TaxaCarga : 0m;

            return valorBase + taxa;
        }
    }
}
