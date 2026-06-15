using Estacionamento.Data;
using Estacionamento.Enums;
using Estacionamento.Models;
using Microsoft.Data.SqlClient;

namespace Estacionamento.Repositories
{

    public class VeiculoRepository
    {

        public int Inserir(Veiculo veiculo)
        {
            const string sql = @"
                INSERT INTO Veiculos (Placa, Modelo, Cor, TipoVeiculo, TaxaCarga)
                OUTPUT INSERTED.Id
                VALUES (@Placa, @Modelo, @Cor, @TipoVeiculo, @TaxaCarga)";

            try
            {
                using var conn = Conexao.Abrir();
                using var cmd  = new SqlCommand(sql, conn);

                cmd.Parameters.AddWithValue("@Placa",       veiculo.Placa.ToUpper());
                cmd.Parameters.AddWithValue("@Modelo",      veiculo.Modelo);
                cmd.Parameters.AddWithValue("@Cor",         veiculo.Cor);
                cmd.Parameters.AddWithValue("@TipoVeiculo", (int)veiculo.Tipo);
                cmd.Parameters.AddWithValue("@TaxaCarga",
                    veiculo is Caminhao c ? (object)c.TaxaCarga : DBNull.Value);

                int id = (int)cmd.ExecuteScalar()!;
                veiculo.Id = id;
                return id;
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                throw new InvalidOperationException(
                    $"Já existe um veículo cadastrado com a placa '{veiculo.Placa}'.");
            }
        }

        public Veiculo? BuscarPorPlaca(string placa)
        {
            const string sql = "SELECT * FROM Veiculos WHERE Placa = @Placa";

            using var conn = Conexao.Abrir();
            using var cmd  = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Placa", placa.ToUpper());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapearVeiculo(reader) : null;
        }

        public Veiculo? BuscarPorId(int id)
        {
            const string sql = "SELECT * FROM Veiculos WHERE Id = @Id";

            using var conn = Conexao.Abrir();
            using var cmd  = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Id", id);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapearVeiculo(reader) : null;
        }

        public IList<Veiculo> ListarTodos()
        {
            const string sql = "SELECT * FROM Veiculos ORDER BY Placa";
            var lista = new List<Veiculo>();

            using var conn = Conexao.Abrir();
            using var cmd  = new SqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
                lista.Add(MapearVeiculo(reader));

            return lista;
        }

        private static Veiculo MapearVeiculo(SqlDataReader reader)
        {
            var tipo = (TipoVeiculo)(int)reader["TipoVeiculo"];

            Veiculo v = tipo switch
            {
                TipoVeiculo.Carro    => new Carro(),
                TipoVeiculo.Moto     => new Moto(),
                TipoVeiculo.Caminhao => new Caminhao
                {
                    TaxaCarga = reader["TaxaCarga"] is DBNull
                        ? 0m
                        : Convert.ToDecimal(reader["TaxaCarga"])
                },
                _ => throw new InvalidOperationException($"Tipo de veículo desconhecido: {tipo}")
            };

            v.Id       = (int)reader["Id"];
            v.Placa    = (string)reader["Placa"];
            v.Modelo   = (string)reader["Modelo"];
            v.Cor      = (string)reader["Cor"];
            v.Tipo     = tipo;
            v.CriadoEm = (DateTime)reader["CriadoEm"];

            return v;
        }
    }
}
