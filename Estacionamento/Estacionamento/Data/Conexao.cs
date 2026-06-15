using Microsoft.Data.SqlClient;

namespace Estacionamento.Data
{

    public static class Conexao
    {

        private static readonly string _connectionString =
            Environment.GetEnvironmentVariable("ESTACIONAMENTO_CONN")
            ?? @"Server=(localdb)\mssqllocaldb;Database=Estacionamento;Trusted_Connection=True;";

        public static SqlConnection Abrir()
        {
            try
            {
                var conn = new SqlConnection(_connectionString);
                conn.Open();
                return conn;
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException(
                    "Não foi possível conectar ao banco de dados. " +
                    "Verifique a string de conexão e se o SQL Server está em execução.\n" +
                    $"Detalhe: {ex.Message}", ex);
            }
        }

        public static bool TestarConexao(out string mensagem)
        {
            try
            {
                using var conn = Abrir();
                mensagem = "Conexão estabelecida com sucesso.";
                return true;
            }
            catch (Exception ex)
            {
                mensagem = ex.Message;
                return false;
            }
        }
    }
}
