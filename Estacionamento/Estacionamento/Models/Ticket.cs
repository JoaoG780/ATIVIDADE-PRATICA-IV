using Estacionamento.Enums;

namespace Estacionamento.Models
{

    public class Ticket
    {
        public int          Id          { get; set; }
        public int          VeiculoId   { get; set; }
        public Veiculo?     Veiculo     { get; set; }  
        public string       NumeroVaga  { get; set; } = string.Empty;
        public DateTime     DataEntrada { get; set; }
        public DateTime?    DataSaida   { get; set; }
        public decimal?     ValorTotal  { get; set; }
        public StatusTicket Status      { get; set; } = StatusTicket.Aberto;
        public DateTime     CriadoEm   { get; set; } = DateTime.Now;


        public Pagamento?   Pagamento   { get; set; }

        public decimal Fechar(DateTime dataSaida)
        {
            if (Status != StatusTicket.Aberto)
                throw new InvalidOperationException(
                    $"Ticket #{Id} não pode ser fechado pois está com status '{Status}'.");

            if (Veiculo is null)
                throw new InvalidOperationException(
                    $"Ticket #{Id} não possui veículo associado para calcular o valor.");

            DataSaida  = dataSaida;
            ValorTotal = Veiculo.CalcularValor(DataEntrada, dataSaida);
            Status     = StatusTicket.Fechado;

            return ValorTotal.Value;
        }

        public TimeSpan? Permanencia =>
            DataSaida.HasValue ? DataSaida.Value - DataEntrada : (TimeSpan?)null;

        public override string ToString() =>
            $"Ticket #{Id} | Vaga {NumeroVaga} | Entrada: {DataEntrada:dd/MM/yyyy HH:mm} | Status: {Status}";
    }
}
