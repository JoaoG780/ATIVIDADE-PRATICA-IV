using Estacionamento.Enums;

namespace Estacionamento.Models
{

    public class Carro : Veiculo
    {
        private const decimal VALOR_HORA_CARRO = 10m;

        public Carro()
        {
            Tipo = TipoVeiculo.Carro;
        }

        public override decimal ValorHora => VALOR_HORA_CARRO;

        public override decimal CalcularValor(DateTime entrada, DateTime saida)
        {
            if (saida < entrada)
                throw new ArgumentException("A data de saída não pode ser anterior à entrada.");

            TimeSpan permanencia = saida - entrada;
            int horas = CalcularHorasCobraveis(permanencia);

            return horas * ValorHora;
        }
    }
}
