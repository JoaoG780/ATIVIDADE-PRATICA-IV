using Estacionamento.Enums;

namespace Estacionamento.Models
{

    public class Moto : Veiculo
    {
        private const decimal VALOR_HORA_MOTO = 5m;

        public Moto()
        {
            Tipo = TipoVeiculo.Moto;
        }

        public override decimal ValorHora => VALOR_HORA_MOTO;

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
