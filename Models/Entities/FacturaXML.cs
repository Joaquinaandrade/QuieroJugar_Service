using Microsoft.Data.SqlClient;
using System.Data;

namespace QuierojugarService.Models.Entities
{
    public class FacturaXML
    {
        public string Cuit { get; set; }
        public string Certificado { get; set; }
        public string Licencia { get; set; }
        public string Identificador { get; set; }
        public string PathXML { get; set; }

        //datos de la factura
        public int CantRegistros { get; set; }

        public double Neto { get; set; }
        public double Iva { get; set; }
        public double Total { get; set; }
        public int idFactura { get; set; }//id en tabla Facturas (gestion)

        //datos ivas fe version 1
        public int CantAlicuotas { get; set; }
        public double ImporteIva0 { get; set; }
        public double ImporteIva10 { get; set; }
        public double ImporteIva21 { get; set; }
        public double ImporteIva27 { get; set; }
        public double ImporteNeto0 { get; set; }
        public double ImporteNeto10 { get; set; }
        public double ImporteNeto21 { get; set; }
        public double ImporteNeto27 { get; set; }

        public double ConceptosNoGravados { get; set; }
        public double PorcentajePerc { get; set; }

        //fin datos iva fe version 1
        public double OtrosImpuestos { get; set; }

        public string CuitCliente { get; set; }
        public int tipoDocCliente { get; set; }

        public string NroFactura { get; set; }

        public string TipoFactura { get; set; }

        public DateTime Fecha { get; set; }

        public int PuntoVenta { get; set; }

        //datos de respuesta
        public string CAE { get; set; }
        public string Respuesta { get; set; }

        public string TicketAcceso { get; set; }
        public int CondicionIVAReceptorId { get; set; }
        public string CanMisMonExt { get; set; }
        public int Empresa { get; set; }

        private readonly DbHelper _dbHelper;

        public FacturaXML(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public string generar_FC(Factura factura)
        {
            try
            {

                WSAFIPFE.Factura f = new WSAFIPFE.Factura();


                if (f.iniciar(WSAFIPFE.Factura.modoFiscal.Fiscal, this.Cuit, this.Certificado, this.Licencia))
                {
                    Log.Instance.EscribirEnLog("Comienza generar_FC()");

                    //obtengo el ticket de acceso

                    //obtengo los campos de la fc

                    using var command = new SqlCommand("Select TicketAcceso from Empresa_Datos where Id_Emp = @Id_Emp");
                    command.Parameters.AddWithValue("@Id_Emp", Empresa);
                    command.CommandType = CommandType.Text;

                    var datos = _dbHelper.EjecutarSPConResultado(command);

                    bool b = false;

                    if (datos.Rows.Count == 0 || string.IsNullOrEmpty(datos.Rows[0]["TicketAcceso"].ToString()))
                    {
                        b = f.f1ObtenerTicketAcceso();
                    }
                    else
                    {
                        string ticket = datos.Rows[0]["TicketAcceso"].ToString();
                        b = f.f1RestaurarTicketAcceso(ticket);

                        if (!f.f1TicketEsValido || !b)
                        {
                            Log.Instance.EscribirEnLog("Voy a f1ObtenerTicketAcceso(). ¿Ticket Es Valido? " + f.f1TicketEsValido + " B: " + b);
                            b = f.f1ObtenerTicketAcceso();
                        }
                    }

                    Log.Instance.EscribirEnLog("Salí de obtener ticket, el resultado fue " + b);

                    if (!String.IsNullOrEmpty(f.UltimoMensajeError))
                    {
                        Log.Instance.EscribirEnLog("ERROR EN TICKET" + f.UltimoMensajeError);
                    }

                    Log.Instance.EscribirEnLog("El ticket es válido?" + f.f1TicketEsValido);
                    Log.Instance.EscribirEnLog("Hora de vencimiento: " + f.f1TicketHoraVencimiento);
                    Log.Instance.EscribirEnLog("Hora ticket: " + f.f1TicketHora);

                    if (b)
                    {
                        Log.Instance.EscribirEnLog("Ticket válido.");
                        Log.Instance.EscribirEnLog("Ultimo mensaje Error: " + f.UltimoMensajeError);

                        using var updateCommand = new SqlCommand("Update Empresa_Datos set TicketAcceso = @TicketAcceso where Id_Emp = @Id_Emp");
                        updateCommand.Parameters.AddWithValue("@TicketAcceso", f.f1GuardarTicketAcceso());
                        updateCommand.Parameters.AddWithValue("@Id_Emp", Empresa);
                        updateCommand.CommandType = CommandType.Text;

                        _dbHelper.EjecutarNonQuery(updateCommand);
                        Log.Instance.EscribirEnLog("TicketAcceso actualizado correctamente en la base de datos.");

                        if (factura.tipoComprobante == "Factura A")
                        {
                            int tipoComprobanteXML = 1;

                            //empezamos a rellenar datos del XML
                            f.F1CabeceraCantReg = 1;
                            f.F1CabeceraPtoVta = this.PuntoVenta;
                            f.f1Indice = 0;
                            f.F1DetalleConcepto = 1;
                            f.F1DetalleDocTipo = this.tipoDocCliente; // 80 cuit, 99 cons final, 86 cuil 96 dni     

                            int ultimoAutorizado = f.F1CompUltimoAutorizado(this.PuntoVenta, tipoComprobanteXML);
                            int numeroEsperado = ultimoAutorizado + 1;

                            if (factura.numero != numeroEsperado.ToString())
                            {
                                string mensaje = $"Número de factura inválido. Se espera {numeroEsperado} para el tipo {factura.tipoComprobante} y punto de venta {this.PuntoVenta}.";
                                Log.Instance.EscribirEnLog(mensaje);

                                factura.numero = numeroEsperado.ToString();
                                Log.Instance.EscribirEnLog($"Número de factura corregido automáticamente a {numeroEsperado}");
                                throw new Exception(mensaje);
                            }

                            f.F1CabeceraCbteTipo = tipoComprobanteXML;


                            this.Identificador = numeroEsperado.ToString();

                            //numero prox factura
                            //this.Identificador = (f.F1CompUltimoAutorizado(this.PuntoVenta, Convert.ToInt32(tipoF)) + 1).ToString();//ultimo + 1
                            f.F1DetalleCbteDesde = Convert.ToInt32(this.Identificador);
                            f.F1DetalleCbteHasta = Convert.ToInt32(this.Identificador);
                            //fecha factura
                            f.F1DetalleCbteFch = DateTime.Now.ToString("yyyyMMdd");

                            f.F1DetalleImpTotal = (double)Decimal.Round((decimal)(this.Neto + this.Iva + this.OtrosImpuestos + this.ConceptosNoGravados), 2);
                            f.F1DetalleImpTotalConc = this.ConceptosNoGravados;
                            f.F1DetalleImpNeto = this.Neto;
                        }
                        f.F1DetalleImpOpEx = 0;
                        //otros percepciones                        
                        f.F1DetalleImpTrib = this.OtrosImpuestos;
                        if (this.OtrosImpuestos > 0)
                        {
                            f.F1DetalleTributoId = 2;
                            f.F1DetalleTributoItemCantidad = 1;
                            f.F1DetalleTributoDesc = "Perc. IIBB provincia Buenos Aires";
                            f.F1DetalleTributoBaseImp = Math.Round(this.Neto + this.ConceptosNoGravados, 2);
                            f.F1DetalleTributoAlic = Math.Round(this.PorcentajePerc, 2);
                            f.F1DetalleTributoImporte = Math.Round(this.OtrosImpuestos, 2);

                            //seteo moneda y cotizacion
                            f.F1DetalleMonId = "PES";
                            f.F1DetalleMonCotiz = 1;

                            f.F1DetalleCanMisMonExt = this.CanMisMonExt;
                            f.F1DetalleCondicionIvaReceptor = this.CondicionIVAReceptorId;

                            int contador = 0;

                            f.F1DetalleCbtesAsocItemCantidad = 0;
                            f.F1DetalleIvaItemCantidad = this.CantAlicuotas;//cantidad alicuotas de iva 
                                                                            //iva factura
                            f.F1DetalleImpIva = this.Iva;

                            if (this.ImporteNeto0 > 0)//verifico sumatoria de los iva y los guardo
                            {
                                f.f1IndiceItem = contador;
                                f.F1DetalleIvaId = 3;
                                f.F1DetalleIvaBaseImp = this.ImporteNeto0;
                                f.F1DetalleIvaImporte = 0;
                                contador += 1;
                            }
                            if (this.ImporteIva10 > 0)
                            {
                                f.f1IndiceItem = contador;
                                f.F1DetalleIvaId = 4;
                                //f.F1DetalleIvaBaseImp = (double)Decimal.Round((decimal)(this.ImporteIva10 / 1.105), 2);
                                f.F1DetalleIvaBaseImp = this.ImporteNeto10;
                                f.F1DetalleIvaImporte = this.ImporteIva10;
                                contador += 1;
                            }
                            if (this.ImporteIva21 > 0)
                            {
                                f.f1IndiceItem = contador;
                                f.F1DetalleIvaId = 5;
                                //f.F1DetalleIvaBaseImp = (double)Decimal.Round((decimal)(this.ImporteIva21 / 1.21), 2);
                                f.F1DetalleIvaBaseImp = this.ImporteNeto21; //TODO 
                                f.F1DetalleIvaImporte = this.ImporteIva21;
                                contador += 1;
                            }
                            if (this.ImporteIva27 > 0)
                            {
                                f.f1IndiceItem = contador;
                                f.F1DetalleIvaId = 6;
                                //f.F1DetalleIvaBaseImp = (double)Decimal.Round((decimal)(this.ImporteIva27 / 1.27), 2);
                                f.F1DetalleIvaBaseImp = this.ImporteNeto27;
                                f.F1DetalleIvaImporte = this.ImporteIva27;
                                contador += 1;
                            }

                            f.F1DetalleOpcionalItemCantidad = 0;

                            //Archivo recibido
                            f.ArchivoXMLRecibido = PathXML + "Recibido_" + this.idFactura + "_" + this.TipoFactura + "_" + this.NroFactura + ".xml";
                            //Archivo enviado
                            f.ArchivoXMLEnviado = PathXML + "Enviado_" + this.idFactura + "_" + this.TipoFactura + "_" + this.NroFactura + ".xml";


                            if (!String.IsNullOrEmpty(f.UltimoMensajeError))
                            {
                                Log.Instance.EscribirEnLog("Ultimo error antes de envíar Factura: " + f.UltimoMensajeError);
                            }
                            //mando la factura a la afip                        
                            if (f.F1CAESolicitar())
                            {
                                Log.Instance.EscribirEnLog("Pude solicitar CAE.");

                                //correcto
                                this.CAE = "CAE: " + f.F1RespuestaDetalleCae + "_" + "Motivo: " + f.F1RespuestaDetalleResultado + "_Proceso: " + f.F1RespuestaDetalleObservacionMsg1;
                                this.CAE += "_Numero: " + f.F1RespuestaDetalleCbteDesdeS;

                                Log.Instance.EscribirEnLog("Respuesta de Factura " + this.NroFactura + ". CAE: " + this.CAE);

                                //verifico que el CAE no venga vacio
                                if (!string.IsNullOrEmpty(f.F1RespuestaDetalleCae))
                                {
                                    //bien
                                    bool reproceso = false;
                                    //verifico reproceso
                                    if (f.F1RespuestaReProceso == "S")
                                    {
                                        //reproceso
                                        reproceso = true;
                                    }
                                    if (!reproceso)
                                    {
                                        //No hay que reprocesar
                                        this.Respuesta = "00," + f.F1RespuestaDetalleCae + "," + f.F1RespuestaDetalleCbteDesde.ToString();
                                        Log.Instance.EscribirEnLog("Respuesta de Factura aprobada de factura " + this.Respuesta);
                                    }
                                    else
                                    {
                                        //Hay que reprocesar
                                        this.Respuesta = "01," + f.F1RespuestaDetalleCae;
                                    }
                                }
                                else
                                {
                                    //Error que no viene CAE
                                    this.Respuesta = "-01,Se Produjo un error y no se recibio CAE " + this.CAE;
                                    //no vino CAE
                                    Log.Instance.EscribirEnLog(this.Respuesta);
                                }
                            }
                            else
                            {
                                try
                                {
                                    this.CAE = "CAE: " + f.F1RespuestaDetalleCae + "_Motivo: " + f.F1RespuestaDetalleResultado + "_Proceso: " + f.F1RespuestaDetalleObservacionMsg1;
                                    this.CAE += "_Numero: " + f.F1RespuestaDetalleCbteDesdeS.ToString();
                                }
                                catch
                                {

                                }
                                if (!String.IsNullOrEmpty(this.CAE))
                                {
                                    //error con cae

                                    this.Respuesta = "-02,Se Produjo un error registrando factura electronica en AFIP " + this.CAE;
                                    Log.Instance.EscribirEnLog(this.Respuesta);
                                    this.Respuesta = "-02,Respuesta detalle motivo-" + f.F1RespuestaDetalleResultado + "_MEnsaje-" + f.Permsg + "_" + "Ultimo_Mensaje_Error" + f.F1RespuestaDetalleObservacionMsg1;
                                    Log.Instance.EscribirEnLog(this.Respuesta);
                                }
                                else
                                {
                                    //error sin cae
                                    this.Respuesta = "-02,Se Produjo un error registrando factura electronica en AFIP ";
                                    Log.Instance.EscribirEnLog(this.Respuesta);
                                }
                            }

                        }
                        else
                        {
                            //no se pudo obtener ticket de acceso
                            this.Respuesta = "-03,No se Pudo obtener Ticket de acceso. ";
                            Log.Instance.EscribirEnLog(this.Respuesta);

                            if (!String.IsNullOrEmpty(f.UltimoMensajeError))
                            {
                                Log.Instance.EscribirEnLog(f.UltimoMensajeError);
                                Log.Instance.EscribirEnLog(f.f1ErrorMsg);
                            }

                            b = f.f1RestaurarTicketAcceso(TicketAcceso);

                            try
                            {
                                //Gestion_Api.Modelo.Log.EscribirSQL(1, "ERROR", "XMLResponse: " + f.ul);
                                Log.Instance.EscribirEnLog(f.F1RespuestaDetalleObservacionMsg1);
                            }
                            catch { }
                            //Gestion_Api.Modelo.Log.EscribirSQL(1, "ERROR", f.xRespuestaResultado);
                            //Gestion_Api.Modelo.Log.EscribirSQL(1, "ERROR", f.ToString());

                        }
                    }
                    else
                    {
                        //no se pudo iniciar
                        this.Respuesta = "-04,Error No se pudo iniciar factura electronica ";
                        Log.Instance.EscribirEnLog(this.Respuesta);
                    }
                }
            }
            catch (Exception ex)
            {
                this.Respuesta = "-05,Excepcion No se pudo iniciar factura electronica ";
                Log.Instance.EscribirEnLog(this.Respuesta + ". " + ex.Message);
            }
            return this.Respuesta;
        }
    }
}
