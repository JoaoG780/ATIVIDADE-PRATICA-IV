using Estacionamento.Data;
using Estacionamento.Enums;
using Estacionamento.Models;
using Microsoft.Data.SqlClient;

namespace Estacionamento.Repositories
{

    public class TicketRepository
    {
        private readonly VeiculoRepository _veiculoRepo;

        public TicketRepository(VeiculoRepository veiculoRepo)
        {
            _veiculoRepo = veiculoRepo;
        }

        public int AbrirTicket(Ticket ticket)
        {
            if (BuscarTicketAbertoDoVeiculo(ticket.VeiculoId) is not null)
                throw new InvalidOperationException(
                    "Este veículo já possui um ticket em aberto. Registre a saída antes de uma nova entrada.");

            const string sql = @"
                INSERT INTO Tickets (VeiculoId, NumeroVaga, DataEntrada, Status)
                OUTPUT INSERTED.Id
                VALUES (@VeiculoId, @NumeroVaga, @DataEntrada, @Status)";

            using var conn = Conexao.Abrir();
            using var cmd  = new SqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@VeiculoId",   ticket.VeiculoId);
            cmd.Parameters.AddWithValue("@NumeroVaga",  ticket.NumeroVaga);
            cmd.Parameters.AddWithValue("@DataEntrada", ticket.DataEntrada);
            cmd.Parameters.AddWithValue("@Status",      (int)ticket.Status);

            int id = (int)cmd.ExecuteScalar()!;
            ticket.Id = id;
            return id;
        }

        public void FecharTicket(Ticket ticket)
        {
            const string sql = @"
                UPDATE Tickets
                SET DataSaida  = @DataSaida,
                    ValorTotal = @ValorTotal,
                    Status     = @Status
                WHERE Id = @Id";

            using var conn = Conexao.Abrir();
            using var cmd  = new SqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@DataSaida",  ticket.DataSaida!.Value);
            cmd.Parameters.AddWithValue("@ValorTotal", ticket.ValorTotal!.Value);
            cmd.Parameters.AddWithValue("@Status",     (int)ticket.Status);
            cmd.Parameters.AddWithValue("@Id",         ticket.Id);

            cmd.ExecuteNonQuery();
        }

        public Ticket? BuscarTicketAbertoDoVeiculo(int veiculoId)
        {
            const string sql = @"
                SELECT TOP 1 * FROM Tickets
                WHERE VeiculoId = @VeiculoId AND Status = 0
                ORDER BY DataEntrada DESC";

            using var conn = Conexao.Abrir();
            using var cmd  = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@VeiculoId", veiculoId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapearTicket(reader) : null;
        }

        public Ticket? BuscarPorId(int id)
        {
            const string sql = "SELECT * FROM Tickets WHERE Id = @Id";

            using var conn = Conexao.Abrir();
            using var cmd  = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Id", id);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;

            var ticket = MapearTicket(reader);
            reader.Close();

            ticket.Veiculo = _veiculoRepo.BuscarPorId(ticket.VeiculoId);
            return ticket;
        }

        public IList<Ticket> ListarAbertos()
        {
            const string sql = @"
                SELECT t.*, v.Placa, v.Modelo FROM Tickets t
                INNER JOIN Veiculos v ON v.Id = t.VeiculoId
                WHERE t.Status = 0
                ORDER BY t.DataEntrada";

            var lista = new List<Ticket>();

            using var conn = Conexao.Abrir();
            using var cmd  = new SqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                var ticket = MapearTicket(reader);
                ticket.Veiculo = _veiculoRepo.BuscarPorId(ticket.VeiculoId);
                lista.Add(ticket);
            }

            return lista;
        }

        public int RegistrarPagamento(Pagamento pagamento)
        {
            const string sql = @"
                INSERT INTO Pagamentos (TicketId, TipoPagamento, ValorPago, Troco, DataPagamento)
                OUTPUT INSERTED.Id
                VALUES (@TicketId, @TipoPagamento, @ValorPago, @Troco, @DataPagamento)";

            using var conn = Conexao.Abrir();
            using var cmd  = new SqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@TicketId",      pagamento.TicketId);
            cmd.Parameters.AddWithValue("@TipoPagamento", (int)pagamento.Tipo);
            cmd.Parameters.AddWithValue("@ValorPago",     pagamento.ValorPago);
            cmd.Parameters.AddWithValue("@Troco",
                pagamento.Troco.HasValue ? (object)pagamento.Troco.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@DataPagamento", pagamento.DataPagamento);

            int id = (int)cmd.ExecuteScalar()!;
            pagamento.Id = id;
            return id;
        }

        private static Ticket MapearTicket(SqlDataReader reader)
        {
            return new Ticket
            {
                Id          = (int)reader["Id"],
                VeiculoId   = (int)reader["VeiculoId"],
                NumeroVaga  = (string)reader["NumeroVaga"],
                DataEntrada = (DateTime)reader["DataEntrada"],
                DataSaida   = reader["DataSaida"] is DBNull ? null : (DateTime?)reader["DataSaida"],
                ValorTotal  = reader["ValorTotal"] is DBNull ? null : Convert.ToDecimal(reader["ValorTotal"]),
                Status      = (StatusTicket)(int)reader["Status"],
                CriadoEm   = (DateTime)reader["CriadoEm"]
            };
        }
    }
}
