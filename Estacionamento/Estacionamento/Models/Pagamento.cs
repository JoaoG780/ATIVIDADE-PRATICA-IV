using Estacionamento.Enums;

namespace Estacionamento.Models
{

    public class Pagamento
    {

        public int           Id            { get; set; }
        public int           TicketId      { get; set; }
        public TipoPagamento Tipo          { get; set; }
        public decimal       ValorPago     { get; set; }
        public decimal?      Troco         { get; set; }   
        public DateTime      DataPagamento { get; set; }

        public static Pagamento CriarDinheiro(int ticketId, decimal valorDevido, decimal valorEntregue)
        {
            if (valorDevido < 0)
                throw new ArgumentException("O valor devido não pode ser negativo.");

            if (valorEntregue < valorDevido)
                throw new ArgumentException(
                    $"Valor insuficiente. Devido: {valorDevido:C} | Entregue: {valorEntregue:C}");

            return new Pagamento
            {
                TicketId      = ticketId,
                Tipo          = TipoPagamento.Dinheiro,
                ValorPago     = valorEntregue,
                Troco         = valorEntregue - valorDevido,
                DataPagamento = DateTime.Now
            };
        }

        public static Pagamento CriarCartao(int ticketId, decimal valorDevido)
        {
            if (valorDevido < 0)
                throw new ArgumentException("O valor cobrado no cartão não pode ser negativo.");

            return new Pagamento
            {
                TicketId      = ticketId,
                Tipo          = TipoPagamento.Cartao,
                ValorPago     = valorDevido,
                Troco         = null,
                DataPagamento = DateTime.Now
            };
        }

        public override string ToString()
        {
            string troco = Troco.HasValue ? $" | Troco: {Troco:C}" : string.Empty;
            return $"Pagamento [{Tipo}] – {ValorPago:C}{troco} em {DataPagamento:dd/MM/yyyy HH:mm}";
        }
    }
}
