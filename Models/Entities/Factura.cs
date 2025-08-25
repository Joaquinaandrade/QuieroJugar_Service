using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using QuierojugarService;
using QuierojugarService.Models.Entities;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Transactions;

namespace QuierojugarService.Models
{

    public class Factura
    {
        public int id;
        public string numero;
        public int empresa;
        public int sucursal;
        public int puntoVenta;
        public DateTime fecha;

        // cliente
        public string cuitCliente;
        public int docTipo;
        public string tipoCliente;
        public string mailCliente;
        public string Domicilio;
        public string razonSocial;

        // articulos
        public List<ItemFactura> items = new List<ItemFactura>();


        public string tipoComprobante;
        public int estado;
        public int sucursalFacturada;
        public int patentamiento;
        public string CAE;
        public string idFacturasParaLaNotaDeCredito;
        public int idFacturasParaLaNotaDeDebito;

        //totales
        public decimal neto = 0;
        public decimal exento = 0;
        public decimal netoNoGravado = 0;
        public decimal neto10 = 0;
        public decimal neto21 = 0;
        public decimal iva10 = 0;
        public decimal iva21 = 0;
        public decimal subTotal = 0;
        public decimal total = 0;
        public decimal impTrib = 0;

        //respuesta FE
        public string respuestaFE;

        //variables para el iva de FE version 1.0
        public decimal sumaIva0 = 0;
        public decimal sumaIva105 = 0;
        public decimal sumaIva21 = 0;
        public decimal sumaIva27 = 0;
        public decimal sumaNeto0 = 0;
        public decimal sumaNeto105 = 0;
        public decimal sumaNeto21 = 0;
        public decimal sumaNeto27 = 0;

        public string detalleFormaPagoTarjeta = string.Empty;

        public bool imprimirTicketDeCambio = false;

        public int CondicionIVAReceptorId;
        public int CanMisMonExt;
        public string comentario { get; set; }

        public class EmpresaDatos
        {
            public string RazonSocial { get; set; }
            public string Cuit { get; set; }
            public string IngresosBrutos { get; set; }
            public string FechaInicio { get; set; }
            public string CondicionIVA { get; set; }
            public string Direccion { get; set; }
        }


        public int AgregarFacturaDB(Factura factura, SqlTransaction transaction, DbHelper dbHelper)
        {
            try
            {
                SqlCommand command = new SqlCommand("Facturas_Insert")
                {
                    CommandType = CommandType.StoredProcedure,
                    Connection = transaction.Connection,
                    Transaction = transaction
                };

                command.Parameters.AddWithValue("@id_emp", factura.empresa);
                command.Parameters.AddWithValue("@Id_Suc", factura.sucursal);
                command.Parameters.AddWithValue("@ptoVenta", factura.puntoVenta);
                command.Parameters.AddWithValue("@numero", factura.numero);
                command.Parameters.AddWithValue("@fecha", factura.fecha);
                command.Parameters.AddWithValue("@cliente", factura.cuitCliente);
                command.Parameters.AddWithValue("@tipoFactura", factura.tipoComprobante);
                command.Parameters.AddWithValue("@netoNoGrabado", factura.neto);
                command.Parameters.AddWithValue("@neto10", factura.neto10);
                command.Parameters.AddWithValue("@neto21", factura.neto21);
                command.Parameters.AddWithValue("@iva10", factura.iva10);
                command.Parameters.AddWithValue("@iva21", factura.iva21);
                command.Parameters.AddWithValue("@subtotal", factura.subTotal);
                command.Parameters.AddWithValue("@total", factura.total);
                command.Parameters.AddWithValue("@estado", 1);

                var paramId = new SqlParameter("@id", SqlDbType.Int) { Direction = ParameterDirection.Output };
                command.Parameters.Add(paramId);

                dbHelper.EjecutarConTransaccion(command, transaction);

                int id = (int)(paramId.Value ?? -1);

                return id;
            }
            catch (Exception ex)
            {
                Log.Instance.EscribirEnLog("Error agregando factura a la DB. " + ex.Message);
                throw;
            }
        }

        public async Task<int> AgregarComentario(SqlTransaction transaction, DbHelper dbHelper)
        {
            try
            {
                var command = new SqlCommand("Gest_Facturas_Comentarios_Insert") //creado
                {
                    CommandType = CommandType.StoredProcedure,
                    Connection = transaction?.Connection,
                    Transaction = transaction
                };

                command.Parameters.AddWithValue("@IdFactura", this.id);

                // Observaciones
                var paramObs = new SqlParameter("@Observaciones", SqlDbType.VarChar)
                {
                    Value = string.IsNullOrEmpty(this.comentario) ? DBNull.Value : this.comentario
                };
                command.Parameters.Add(paramObs);
                return 1;
            }
            catch (Exception ex)
            {
                Log.Instance.EscribirEnLog("Error agregando comentario en Factura a la DB. " + ex.Message);
                transaction?.Rollback(); // Solo si está activa la transacción
                return -1;
            }
        }

        public int agregarCae(SqlTransaction transaction, DbHelper dbHelper)
        {
            try
            {
                SqlCommand command = new SqlCommand("Gest_Facturas_Cae_Insert")
                {
                    CommandType = CommandType.StoredProcedure,
                    Connection = transaction.Connection,
                    Transaction = transaction
                };

                command.Parameters.AddWithValue("@Factura", this.id);
                command.Parameters.AddWithValue("@Cae", this.CAE);

                dbHelper.EjecutarConTransaccion(command, transaction);

                return 1;
            }
            catch (Exception ex)
            {
                Log.Instance.EscribirEnLog("Error agregando CAE " + this.CAE + " de factura a la DB. " + ex.Message);
                return -1;
            }
        }
        public int agregarItemsFacturaDB(SqlTransaction transaction, DbHelper dbHelper)
        {
            try
            {
                if (this.items == null || this.items.Count == 0)
                    return 0;

                foreach (var item in this.items)
                {
                    SqlCommand command = new SqlCommand("ArticulosFactura_Insert")
                    {
                        CommandType = CommandType.StoredProcedure,
                        Connection = transaction.Connection,
                        Transaction = transaction
                    };

                    command.Parameters.Add("@FacturaId", SqlDbType.Int).Value = this.id;
                    command.Parameters.Add("@Codigo", SqlDbType.VarChar, 50).Value = item.Codigo;
                    command.Parameters.Add("@Descripcion", SqlDbType.VarChar, 200).Value = item.Descripcion;
                    command.Parameters.Add("@Cantidad", SqlDbType.Decimal).Value = item.Cantidad;
                    command.Parameters.Add("@PrecioUnitario", SqlDbType.Decimal).Value = item.PrecioUnitario;
                    command.Parameters.Add("@PorcentajeIVA", SqlDbType.Decimal).Value = item.PorcentajeIVA;

                    decimal total = (item.Cantidad * item.PrecioUnitario) * (1 + (item.PorcentajeIVA / 100));
                    command.Parameters.Add("@Total", SqlDbType.Decimal).Value = total;

                    dbHelper.EjecutarConTransaccion(command, transaction);
                }

                return 1;
            }
            catch (Exception ex)
            {
                Log.Instance.EscribirEnLog("Error agregando items de la factura ID " + this.id + ": " + ex.Message);
                return -1;
            }
        }

        public static List<ItemFactura> ObtenerItemsFactura(int facturaId, IConfiguration configuration)
        {
            var dbHelper = new DbHelper(configuration);
            var command = new SqlCommand("ArticulosFactura_GetByFacturaId");
            command.Parameters.Add("@FacturaId", SqlDbType.Int).Value = facturaId;

            var dt = dbHelper.EjecutarSPConResultado(command);

            var items = new List<ItemFactura>();

            foreach (DataRow row in dt.Rows)
            {
                items.Add(new ItemFactura
                {
                    Codigo = row["Codigo"]?.ToString(),
                    Descripcion = row["Descripcion"]?.ToString(),
                    Cantidad = row.Field<decimal>("Cantidad"),
                    PrecioUnitario = row.Field<decimal>("PrecioUnitario"),
                    PorcentajeIVA = row.Field<decimal>("PorcentajeIVA"),
                    Total = row.Field<decimal>("Total")
                });
            }

            return items;
        }

        public int agregarClienteFacturaDB(SqlTransaction transaction, DbHelper dbHelper)
        {
            try
            {
                SqlCommand command = new SqlCommand("ClientesFactura_Insert")
                {
                    CommandType = CommandType.StoredProcedure,
                    Connection = transaction.Connection,
                    Transaction = transaction
                };
                command.Parameters.Add("@FacturaId", SqlDbType.Int).Value = this.id;
                command.Parameters.Add("@Cuit", SqlDbType.VarChar, 20).Value = this.cuitCliente;
                command.Parameters.Add("@RazonSocial", SqlDbType.VarChar, 200).Value = this.razonSocial;
                command.Parameters.Add("@CondicionIVA", SqlDbType.VarChar, 50).Value = this.tipoCliente ?? "";
                command.Parameters.Add("@Domicilio", SqlDbType.VarChar, 250).Value = this.Domicilio ?? "";


                dbHelper.EjecutarConTransaccion(command, transaction);
                return 1;
            }
            catch (Exception ex)
            {
                Log.Instance.EscribirEnLog("Error agregando cliente " + this.cuitCliente + " de la factura a la DB. " + ex.Message);
                return -1;
            }
        }
        public static ClienteFactura ObtenerClienteFactura(int facturaId, IConfiguration configuration)
        {
            var dbHelper = new DbHelper(configuration);
            var command = new SqlCommand("ClientesFactura_GetByFacturaId");
            command.Parameters.Add("@FacturaId", SqlDbType.Int).Value = facturaId;

            var dt = dbHelper.EjecutarSPConResultado(command);

            if (dt.Rows.Count == 0)
                return null;

            var row = dt.Rows[0];

            return new ClienteFactura
            {
                FacturaId = facturaId,
                DocNro = row["Cuit"]?.ToString(),
                RazonSocial = row["RazonSocial"]?.ToString(),
                TipoCliente = row["CondicionIVA"]?.ToString(),
                Domicilio = row["Domicilio"]?.ToString()
            };
        }


        public static Factura ObtenerDetalleFactura(int idFactura, IConfiguration configuration)
        {
            var dbHelper = new DbHelper(configuration);
            Factura facturaDetalle = null;

            try
            {
                SqlCommand cmd = new SqlCommand("Facturas_ObtenerDetalleFactura");
                cmd.Parameters.AddWithValue("@idFactura", idFactura);

                DataTable dt = dbHelper.EjecutarSPConResultado(cmd);

                if (dt != null && dt.Rows.Count > 0)
                {
                    DataRow row = dt.Rows[0];
                    facturaDetalle = new Factura
                    {
                        id = Convert.ToInt32(row["IdFactura"]),
                        empresa = Convert.ToInt32(row["EmpresaId"]),
                        sucursal = Convert.ToInt32(row["SucursalId"]),
                        puntoVenta = Convert.ToInt32(row["PuntoVenta"]),
                        numero = row["NumeroFactura"].ToString(),
                        fecha = Convert.ToDateTime(row["Fecha"]),
                        cuitCliente = row["CuitCliente"].ToString(),
                        tipoComprobante = row["tipoComprobante"].ToString(),
                        netoNoGravado = Convert.ToDecimal(row["NetoNoGravado"]),
                        neto10 = Convert.ToDecimal(row["Neto10"]),
                        neto21 = Convert.ToDecimal(row["Neto21"]),
                        iva10 = Convert.ToDecimal(row["Iva10"]),
                        iva21 = Convert.ToDecimal(row["Iva21"]),
                        subTotal = Convert.ToDecimal(row["Subtotal"]),
                        total = Convert.ToDecimal(row["ImpTotal"]),
                        estado = Convert.ToInt32(row["Estado"]),
                        CAE = row["CAE"]?.ToString()
                    };
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Error al obtener detalle de la factura", ex);
            }

            return facturaDetalle;
        }
        public string ObtenerNumeroFactura(int empresaId, string tipoComprobante, int puntoVenta, DbHelper dbHelper)
        {
            int tipoComprobanteInt;

            if (tipoComprobante == "Factura A")
            {
                tipoComprobanteInt = 1;
            }
            else if (tipoComprobante == "Factura B") {
                tipoComprobanteInt = 6;
            }

                using var cmd = new SqlCommand("Gest_Numeracion_ObtenerNumeroFactura");
            cmd.Parameters.AddWithValue("@EmpresaId", empresaId);
            cmd.Parameters.AddWithValue("@TipoComprobante", tipoComprobante);
            cmd.Parameters.AddWithValue("@PuntoVenta", puntoVenta);

            var dt = dbHelper.EjecutarSPConResultado(cmd);

            if (dt.Rows.Count == 0 || dt.Rows[0]["ProximoNumero"] == DBNull.Value)
                throw new Exception("No se pudo obtener el número de factura.");

            int numero = Convert.ToInt32(dt.Rows[0]["ProximoNumero"]);
            return numero.ToString().PadLeft(8, '0');
        }

        public static DataTable ObtenerTotalesFactura(int facturaId, IConfiguration configuration)
        {
            var dbHelper = new DbHelper(configuration);
            DataTable dtTotales = null;

            try
            {
                SqlCommand cmd = new SqlCommand("Facturas_ObtenerTotalesFactura");
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@idFactura", facturaId);

                dtTotales = dbHelper.EjecutarSPConResultado(cmd);
            }
            catch (Exception ex)
            {
                Log.Instance.EscribirEnLog("Error al obtener totales de la factura: " + ex.Message);
            }
            return dtTotales;
        }


        public static EmpresaDatos ObtenerDatosEmpresa(int empresaId, IConfiguration configuration)
        {
            var dbHelper = new DbHelper(configuration);
            EmpresaDatos datos = null;

            try
            {
                SqlCommand cmd = new SqlCommand("Empresa_GetDatos");
                cmd.Parameters.AddWithValue("@Id", empresaId);

                DataTable dtEmpresa = dbHelper.EjecutarSPConResultado(cmd);

                if (dtEmpresa != null && dtEmpresa.Rows.Count > 0)
                {
                    DataRow row = dtEmpresa.Rows[0];
                    datos = new EmpresaDatos
                    {
                        RazonSocial = row["Razon Social"].ToString(),
                        Cuit = row["CUIT"].ToString(),
                        IngresosBrutos = row["Ingresos Brutos"].ToString(),
                        FechaInicio = row["Fecha inicio"].ToString(),
                        CondicionIVA = row["Condicion IVA"].ToString(),
                        Direccion = row["Direccion"].ToString()
                    };
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Error al obtener datos de la empresa", ex);
            }

            return datos;
        }

        //public static string GenerarCodigoBarra(string cuit, string puntoVenta, string cae, string vencimiento)
        //{
        //    try
        //    {
        //        string codBarra = cuit + 19 + puntoVenta.PadLeft(4, '0') + cae + vencimiento;

        //        int etapa1 = 0;
        //        for (int i = 0; i < codBarra.Length; i += 2)
        //        {
        //            etapa1 += Convert.ToInt32(codBarra.Substring(i, 1));
        //        }

        //        int etapa2 = etapa1 * 3;

        //        int etapa3 = 0;
        //        for (int i = 1; i < codBarra.Length; i += 2)
        //        {
        //            etapa3 += Convert.ToInt32(codBarra.Substring(i, 1));
        //        }

        //        int etapa4 = etapa2 + etapa3;

        //        int contador = 0;
        //        double verifD = (double)etapa4 / 10;
        //        int verif = etapa4 / 10;

        //        while ((verifD - verif) != 0)
        //        {
        //            etapa4++;
        //            contador++;
        //            verifD = (double)etapa4 / 10;
        //            verif = etapa4 / 10;
        //        }

        //        int digitoVerificador = contador;

        //        return codBarra + digitoVerificador;
        //    }
        //    catch
        //    {
        //        return null;
        //    }
        //}

        public static string GenerarCadenaCodigoQr(Factura factura, string cuitEmisor)
        {
            try
            {
                int tipoCmp = 0;
                if (factura.tipoComprobante == "Factura A") {
                    tipoCmp = 1;  }
                else if (factura.tipoComprobante == "Factura B")  {
                    tipoCmp = 6;  }
                else if (factura.tipoComprobante == "Factura C")
                {
                    tipoCmp = 11;
                }
                int tipoDoc = ObtenerCodigoDocARCA(factura.cuitCliente);

                string cuitE = cuitEmisor.Replace("-", "");
                string[] vec = factura.numero.Split('-');
                string NroComprobante = vec[1].TrimStart('0');

                string nroDocRec = factura.cuitCliente.TrimStart('0');
                if (string.IsNullOrEmpty(nroDocRec))
                    nroDocRec = "0";
                string Url = "https://www.afip.gob.ar/fe/qr/?p=";
                string datos = "{\"ver\":1," +
                    "\"fecha\":\"" + factura.fecha.ToString("yyyy-MM-dd") + "\"," +
                    "\"cuit\":" + cuitE + "," +
                    "\"ptoVta\":" + factura.puntoVenta + "," +
                    "\"tipoCmp\":" + tipoCmp + "," +
                    "\"nroCmp\":" + NroComprobante + "," +
                    "\"importe\":" + factura.total.ToString() + "," +
                    "\"moneda\":\"ARS\"," +
                    "\"ctz\":1," +
                    "\"tipoDocRec\":" + tipoDoc + "," +
                    "\"nroDocRec\":" + nroDocRec + "," +
                    "\"tipoCodAut\":\"E\"," +
                    "\"codAut\":" + factura.CAE + "}";

                //datos = "{\"cuit\": 33643358749, \"tipoDocRec\": 80, \"moneda\": \"DOL\", \"ptoVta\": 3, \"importe\": 17909.55, \"ver\": 1, \"codAut\": \"71099420924009\", \"tipoCodAut\": \"E\", \"fecha\": \"2021 - 03 - 01\", \"ctz\": 96.0, \"tipoCmp\": 1, \"nroCmp\": 208069, \"nroDocRec\": 20203848014}";
                //datos = "{\"ver\":1,\"fecha\":\"2020 - 10 - 13\",\"cuit\":30000000007,\"ptoVta\":10,\"tipoCmp\":1,\"nroCmp\":94,\"importe\":12100,\"moneda\":\"DOL\",\"ctz\":65,\"tipoDocRec\":80,\"nroDocRec\":20000000001,\"tipoCodAut\":\"E\",\"codAut\":70417054367476}";


                var plainTextBytes = System.Text.Encoding.UTF8.GetBytes(datos);
                var d = System.Convert.ToBase64String(plainTextBytes);

                string cadena = Url + d;

                return cadena;

            }
            catch (Exception ex)
            {
                return null;
            }
        }

        public static int ObtenerCodigoDocARCA(string documento)
        {
            if (string.IsNullOrWhiteSpace(documento))
                return 99; // Consumidor final sin identificar

            string doc = documento.Trim().Replace("-", "").Replace(".", "");

            if (doc.Length == 11)
            {
                string prefijo = doc.Substring(0, 2);

                // Prefijos válidos para CUIT/CUIL
                if (prefijo == "20" || prefijo == "23" || prefijo == "24" ||
                    prefijo == "27" || prefijo == "30" || prefijo == "33" || prefijo == "34")
                {
                    return 80; // CUIT / CUIL
                }
               return 80;
            }
            if (doc.Length >= 7 && doc.Length <= 8)
            {
                return 96; // DNI
            }
            return 99; // Documento no válido
        }

        public int CalcularImportes(SqlTransaction transaction, DbHelper dbHelper)
        {
            try
            {
                
                this.fecha = DateTime.Now;
                this.numero = this.ObtenerNumeroFactura(this.empresa, this.tipoComprobante, this.puntoVenta, dbHelper);



                decimal neto21 = 0, neto10 = 0, iva21 = 0, iva10 = 0, exento = 0;

                foreach (var item in this.items)
                {
                    decimal neto = item.PrecioUnitario * item.Cantidad;

                    if (item.PorcentajeIVA == 21)
                    {
                        neto21 += neto;
                        iva21 += neto * 0.21m;
                    }
                    else if (item.PorcentajeIVA == 10 || item.PorcentajeIVA == 10.5M)
                    {
                        neto10 += neto;
                        iva10 += neto * 0.105m;
                    }
                    else if (item.PorcentajeIVA == 0)
                    {
                        exento += neto;
                    }
                    else
                    {
                        throw new Exception($"Porcentaje de IVA no reconocido: {item.PorcentajeIVA}");
                    }
                }

                this.neto21 = neto21;
                this.neto10 = neto10;
                this.exento = exento;

                this.iva21 = iva21;
                this.iva10 = iva10;

                this.neto = 0; // No gravado
                this.impTrib = 0;

                this.subTotal = neto21 + neto10 + exento;
                this.total = this.subTotal + iva21 + iva10 + this.impTrib;

                return 1;
            }
            catch (Exception ex)
            {
                Log.Instance.EscribirEnLog("Error en CalcularImportes: " + ex.Message);

                return 0;
            }
        }
    }
}