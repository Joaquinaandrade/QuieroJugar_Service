using Microsoft.Data.SqlClient;
using QuierojugarService.Models.Entities;
using System.Data;

namespace QuierojugarService
{
    public class DbHelper
    {
        private readonly string _connectionString;

        public DbHelper(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DbConnectionString");
        }

        public int EjecutarSP(SqlCommand command)
        {
            using var connection = new SqlConnection(_connectionString);
            command.Connection = connection;
            command.CommandType = CommandType.StoredProcedure;

            connection.Open();
            return command.ExecuteNonQuery();
        }

        public DataTable EjecutarSPConResultado(SqlCommand command)
        {
            using var connection = new SqlConnection(_connectionString);
            command.Connection = connection;
            command.CommandType = CommandType.StoredProcedure;

            using var adapter = new SqlDataAdapter(command);
            var dt = new DataTable();
            adapter.Fill(dt);

            return dt;
        }

        public void EjecutarNonQuery(SqlCommand command)
        {
            using var connection = new SqlConnection(_connectionString);
            command.Connection = connection;
            command.CommandType = CommandType.Text;

            connection.Open();
            command.ExecuteNonQuery();
        }

        public SqlCommand EjecutarConTransaccion(SqlCommand command, SqlTransaction transaction)
        {
            command.Connection = transaction.Connection;
            command.Transaction = transaction;
            command.CommandType = CommandType.StoredProcedure;
            command.ExecuteNonQuery();
            return command;
        }


    }
}
