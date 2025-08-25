using log4net.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using QuierojugarService.Filters;
using QuierojugarService.Models;
using QuierojugarService.Models.Entities;
using QuierojugarService.Models.Services;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using static System.Net.Mime.MediaTypeNames;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace QuierojugarService.Controllers
{


    [Route("api/[controller]")]
    [ApiController]
    public class OrderController : ControllerBase
    {
        private readonly FacturaService _FacturaService;
        private readonly IConfiguration _configuration;

        public OrderController(IConfiguration configuration, FacturaService facturaService)
        {
            _configuration = configuration;
            _FacturaService = facturaService;
        }

        public void EscribirEnMsjLog(string message)
        {
            try
            {
                string ruta = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Log");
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
                    string logs = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Log", "error_log.txt");
                    using (StreamWriter streamWriter = new StreamWriter(logs, true))
                    {
                        streamWriter.WriteLine("[" + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss") + "] ERROR: Ocurrió un error en Log.EscribirEnLog(). Excepción: " + ex.Message);
                    }
                }
                catch (Exception innerEx)
                {
                    Console.WriteLine("Error crítico: No se pudo escribir en el archivo de log de errores. Excepción: " + innerEx.Message);
                }
            }
        }


        #region Recibido de Respuesta

        [HttpPost]
        //[Route("TestEnviar")]
        [Route("RecepcionFactura")]
        [BasicAuth]
        //[Authorize]

        public ActionResult ObtenerRespuestaOrdenRigheTest([FromBody] dynamic JsonRecibido)
        {
            try
            {
                Log.Instance.EscribirEnLog("Llegue a ObtenerRespuestaOrdenRighe.");

                string jsonContenido = JsonRecibido.ToString();

                Log.Instance.EscribirEnLog("El contenido del json recibido es:  " + jsonContenido);

                return Ok("EXITO! JSON recibido correctamente en RecepcionFactura.");
            }
            catch (Exception ex)
            {
                try
                {
                    Log.Instance.EscribirEnLog("Exception ObtenerRespuestaOrdenRighe(): " + ex.Message);
                    Log.Instance.EscribirEnLog("InnerException ObtenerRespuestaOrdenRighe(): " + ex.InnerException.Message.ToString());
                }
                catch (Exception exception)
                {
                    Log.Instance.EscribirEnLog("InnerException ObtenerRespuestaOrdenRighe(): " + exception.Message.ToString());
                }
                return BadRequest(ex.Message);

            }

        }
        #endregion

        [HttpPost]
        [Route("ProcesarFactura")]
        [BasicAuth]
        public IActionResult RecibirFactura([FromBody] FacturaElectronica factura)
        {
            try
            {
                var camposFaltantes = new List<string>();

                if (factura.EmpresaId == 0) camposFaltantes.Add(nameof(factura.EmpresaId));
                if (string.IsNullOrWhiteSpace(factura.TipoComprobante)) camposFaltantes.Add(nameof(factura.TipoComprobante));
                if (string.IsNullOrWhiteSpace(factura.TipoCliente)) camposFaltantes.Add(nameof(factura.TipoCliente));

                if (factura.Cliente == null)
                    camposFaltantes.Add("Cliente");
                else
                {
                    if (string.IsNullOrWhiteSpace(factura.Cliente.DocNro)) camposFaltantes.Add("Cliente.DocNro");
                    if (string.IsNullOrWhiteSpace(factura.Cliente.RazonSocial)) camposFaltantes.Add("Cliente.RazonSocial");

                    if (factura.Items == null || !factura.Items.Any())
                    {
                        camposFaltantes.Add("Items");
                    }
                    else
                    {
                        for (int i = 0; i < factura.Items.Count; i++)
                        {
                            var item = factura.Items[i];

                            if (string.IsNullOrWhiteSpace(item.Codigo))
                                camposFaltantes.Add($"Items[{i}].Codigo");

                            if (string.IsNullOrWhiteSpace(item.Descripcion))
                                camposFaltantes.Add($"Items[{i}].Descripcion");

                            if (item.Cantidad <= 0)
                                camposFaltantes.Add($"Items[{i}].Cantidad");

                            if (item.PrecioUnitario <= 0)
                                camposFaltantes.Add($"Items[{i}].PrecioUnitario");

                            if (item.PorcentajeIVA < 0)
                                camposFaltantes.Add($"Items[{i}].PorcentajeIVA");
                        }
                    }

                    if (camposFaltantes.Any())
                    {
                        return BadRequest(new { error = "Faltan campos obligatorios", camposFaltantes });
                    }

                    var f = new Factura
                    {
                        empresa = factura.EmpresaId,

                        tipoComprobante = factura.TipoComprobante,
                          // Cliente
                        razonSocial = factura.Cliente.RazonSocial,
                        Domicilio = factura.Cliente.Domicilio ?? "",
                        tipoCliente = factura.TipoCliente,
                        mailCliente = factura.Cliente.MailCliente,
                        cuitCliente = factura.Cliente.DocNro,
                        // Articulo
                        items = factura.Items
                    };


                    var connectionString = _configuration.GetConnectionString("DbConnectionString");

                    using var connection = new SqlConnection(connectionString);
                    connection.Open();

                    using var transaction = connection.BeginTransaction();

                    var dbHelper = new DbHelper(_configuration);

                    int resultadoCalculo = f.CalcularImportes(transaction, dbHelper);
                    if (resultadoCalculo != 1)
                    {
                        transaction.Rollback();
                        return StatusCode(500, new { exito = false, mensaje = "Error al calcular importes." });
                    }

                    int resultado = f.AgregarFacturaDB(f, transaction, dbHelper); // agrego la fc a la bd y trae el id
                    f.id = Convert.ToInt32(resultado);
                    Log.Instance.EscribirEnLog("Factura registrada con ID: " + f.id);

                    int cliente = f.agregarClienteFacturaDB(transaction, dbHelper); // agrego datos de cliente a la bd

                    int articulos = f.agregarItemsFacturaDB(transaction, dbHelper); // agrego arts 


                    var datos = _FacturaService.GenerarFacturaElectronica(f); // proceso la fc

                    if (string.IsNullOrEmpty(datos.CAE))
                    {
                        transaction.Rollback();
                        return BadRequest(new { exito = false, mensaje = datos.Respuesta }); // si salió mal devuelve al json por qué
                    }

                    int h = f.agregarCae(transaction, dbHelper); // si todo sale bien agrego el cae a la tabla

                    if (h < 0)
                    {
                        Log.Instance.EscribirEnLog("Error guardando cae: " + f.CAE + " para la factura id " + f.id + " numero: " + f.numero + ". ");
                        transaction.Rollback();
                        return StatusCode(500, new { exito = false, mensaje = "Error al guardar CAE en base de datos." });

                    }

                    //int resultadoMail = _FacturaService.EnviarFacturaMail(f);
                    //if (resultadoMail < 0)
                    //{
                    //    transaction.Rollback();
                    //}

                    //transaction.Commit();

                    // necesito un proceso de anular la fc si sale mal

                    // necesito generar un rdlc para enviar x mail


                    return Ok(new { mensaje = "Factura guardada correctamente." });
                }

                return Ok(new { mensaje = "Factura guardada correctamente." });
            }
            catch (Exception ex)
            {
                Log.Instance.EscribirEnLog("Error en ProcesarFactura: " + ex.Message);
                return StatusCode(500, new { exito = false, mensaje = "Error interno: " + ex.Message });
            }
        }
    }
}