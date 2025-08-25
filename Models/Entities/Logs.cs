using System.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using System.Data;

namespace QuierojugarService.Models.Entities
{
    public sealed class Log
    {
        static readonly object padlock = new object();
        static Log _instance = null;

        public static Log Instance
        {
            get
            {
                lock (padlock)
                {
                    if (_instance == null)
                    {
                        _instance = new Log();
                    }
                    return _instance;
                }
            }
        }

        //Log constante




       // private readonly ModulaDBContext _context;
        public SqlConnection ConnectionBD = new SqlConnection();
        String strcondatos = @"Data Source=51.222.84.216;Initial Catalog=TS_QuieroJugar;Persist Security Info=false;User ID=sa;Password=TimeSol21!;Encrypt=True;TrustServerCertificate=True;";

        public void EscribirEnLog(string message)
        {
            try
            {
                EscribirSQL(1, "INFO", message);

                //string ruta = Path.GetFullPath("Log");
                //if (!Directory.Exists(ruta))
                //{
                //    Directory.CreateDirectory(ruta);
                //}
                //ruta = ruta + "\\log.txt";
                //StreamWriter streamWriter = new StreamWriter(ruta, true);
                //streamWriter.WriteLine("[" + DateTime.Now.ToString() + "]" + message);

                //streamWriter.Close();
            }
            catch (Exception ex)
            {
                String Logs = "C:\\Inetpub\\vhosts\\quierojugar.com\\Servicio\\Log";
                StreamWriter streamWriter = new StreamWriter(Logs, true);

                streamWriter.WriteLine("[" + DateTime.Now.ToString("dd/MM/yyyy") + "]" + "ERROR: Ocurrio un error en Log.EscribirEnLog().Excepcion: " + ex.Message);

                streamWriter.Close();
            }
        }

        public void EscribirEnMsjLog(string message)
        {
            try
            {
                //EscribirSQL(1,"INFO",message);

                string ruta = Path.GetFullPath("Log");
                if (!Directory.Exists(ruta))
                {
                    Directory.CreateDirectory(ruta);
                }
                string nombreArchivo = "log.txt";
                string rutaCompleta = Path.Combine(ruta, nombreArchivo);

                using (StreamWriter streamWriter = new StreamWriter(rutaCompleta, true))
                {
                    streamWriter.WriteLine("[" + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss") + "] " + message);
                }

            }
            catch (Exception ex)
            {
                try
                {
                    string logs = "C:\\inetpub\\hosts\\Servicio\\Log";//C:\inetpub\hosts\Servicio\Log
                    if (!Directory.Exists(logs))
                    {
                        Directory.CreateDirectory(logs);
                    }
                    string logFilePath = Path.Combine(logs, "error_log.txt");
                    using (StreamWriter streamWriter = new StreamWriter(logFilePath, true))
                    {
                        streamWriter.WriteLine("[" + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss") + "] ERROR: Ocurrio un error en Log.EscribirEnLog(). Excepcion: " + ex.Message);
                    }
                }
                catch (Exception innerEx)
                {
                    // Manejo de excepciones adicional si no se puede escribir en el archivo de log de errores.
                    Console.WriteLine("Error crítico: No se pudo escribir en el archivo de log de errores. Excepción: " + innerEx.Message);
                }
            }
        }

        public void EscribirSQL(int usuario, string tipo, string descripcion)
        {
            try
            {

                SqlCommand command = new SqlCommand();
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "coop_AppLog_Insert";

                SqlParameter param1 = new SqlParameter();
                param1.ParameterName = "@usuario";
                param1.Direction = ParameterDirection.Input;
                param1.SqlDbType = SqlDbType.Int;
                param1.Value = usuario;
                command.Parameters.Add(param1);

                SqlParameter param2 = new SqlParameter();
                param2.ParameterName = "@tipo";
                param2.Direction = ParameterDirection.Input;
                param2.SqlDbType = SqlDbType.VarChar;
                param2.Value = tipo;
                command.Parameters.Add(param2);

                SqlParameter param3 = new SqlParameter();
                param3.ParameterName = "@descripcion";
                param3.Direction = ParameterDirection.Input;
                param3.SqlDbType = SqlDbType.VarChar;
                param3.Value = descripcion;
                command.Parameters.Add(param3);

                ejecQuery(command);
            }
            catch (Exception ex)
            {
                EscribirEnMsjLog(ex.Message);
            }
        }

        public SqlCommand ejecQuery(SqlCommand cmd)
        {
            int resp = 0;
            try
            {

                cmd.Connection = this.ConnectionBD;
                cmd.CommandTimeout = 60;

                // Conectar 

                if (this.ConnectionBD.State == 0)
                {
                    ConnectionBD.ConnectionString = strcondatos;
                    ConnectionBD.Open();
                }

                resp = cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                throw;
            }
            finally
            {
                ConnectionBD.Close();
            }
            return cmd;
        }
    }
}
