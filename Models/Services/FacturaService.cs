using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.Data.SqlClient;
using QRCoder;
using QuierojugarService.Models.Entities;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net.Mail;
using WSAFIPFE;
using static WSAFIPFE.Factura;
using Microsoft.Reporting.NETCore;
using System.IO;






namespace QuierojugarService.Models.Services
{
    public class FacturaService
    {
        private readonly IConfiguration _configuration;

        public FacturaService(IConfiguration configuration)
        {
            _configuration = configuration;
        }




        public FacturaXML GenerarFacturaElectronica(Factura factura)
        {
            var dbHelper = new DbHelper(_configuration);
            FacturaXML fe = new FacturaXML(dbHelper);

            //fe.Cuit = CUIT EMPRESA emp.cuil.Replace("-", "");
            fe.Empresa = factura.empresa;

            string basePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Facturas",
                factura.empresa.ToString(),
                factura.sucursal.ToString(),
                factura.puntoVenta.ToString());

            fe.Certificado = Path.Combine(basePath, "certificado.pfx");
            fe.Licencia = Path.Combine(basePath, "WSAFIPFE.lic");

            //if (!System.IO.File.Exists(fe.Certificado))
            //{
            //    Log.Instance.EscribirEnLog("No se encontró el certificado");
            //    throw new FileNotFoundException("No se encontró el certificado");
            //}

            //if (!System.IO.File.Exists(fe.Licencia))
            //{
            //    Log.Instance.EscribirEnLog("No se encontró la licencia");
            //    throw new FileNotFoundException("No se encontró la licencia");
            //}

            Log.Instance.EscribirEnLog("Certificado y licencia encontrados correctamente:");

            if (!Directory.Exists(basePath))
            {
                Directory.CreateDirectory(basePath);
            }

            fe.PathXML = basePath;

            fe.CantRegistros = 1;

            fe.Neto = (double)Math.Round(factura.subTotal, 2);
            fe.Iva = (double)Math.Round(factura.neto21, 2);
            fe.Total = (double)Math.Round(factura.total, 2);
            fe.OtrosImpuestos = (double)Math.Round(factura.impTrib, 2);
            fe.ConceptosNoGravados = (double)Math.Round(factura.netoNoGravado, 2);

            fe.CuitCliente = factura.cuitCliente.ToString();
            fe.tipoDocCliente = factura.docTipo;

            var condicionIVA = factura.tipoCliente?.Trim() ?? ""; // Nueva regulación ARCA
            int condicionIVAReceptorId = condicionIVA switch
            {
                "Cliente del Exterior" => 9,
                "Consumidor Final" => 5,
                "IVA Liberado - Ley 19.640" => 10,
                "IVA No Alcanzado" => 15,
                "Monotributista Social" => 13,
                "Pequeño Contribuyente Eventual" => 12,
                "Pequeño Contribuyente Eventual Social" => 14,
                "Proveedor del Exterior" => 8,
                "Responsable Inscripto" => 1,
                "Responsable Monotributo" => 6,
                "Sujeto Exento" => 4,
                _ => 5 // Default consumidor final
            };

            fe.CanMisMonExt = "N";

            fe.NroFactura = factura.numero.ToString();
            fe.TipoFactura = factura.tipoComprobante;
            fe.PuntoVenta = factura.puntoVenta;

            //sumatoria de los netos de diferentes alicuotas. Comento por falta de info en Articulos
            //factura.Neto10 = 0;
            //factura.Neto21 = 0;
            //factura.Iva10 = 0;
            //factura.Iva21 = 0;

            fe.CantAlicuotas = 0; //minimo hay 1 alicuota

            if (fe.ImporteNeto0 > 0)
                fe.CantAlicuotas += 1;

            if (fe.ImporteIva10 > 0)
                fe.CantAlicuotas += 1;

            if (fe.ImporteIva21 > 0)
                fe.CantAlicuotas += 1;

            if (fe.ImporteIva27 > 0)
                fe.CantAlicuotas += 1;

            fe.idFactura = factura.id; // el id de factura de la bd
            string respuesta = "";

            if (!string.IsNullOrWhiteSpace(factura.tipoComprobante))
            {
                //genero la factura electronica 
                respuesta = fe.generar_FC(factura);
                Log.Instance.EscribirEnLog("Respuesta generar_FC: " + respuesta);
            }

            if (!string.IsNullOrEmpty(fe.CAE))
            {
                fe.Respuesta = "Factura generada correctamente con CAE: " + fe.CAE;
                Log.Instance.EscribirEnLog(fe.Respuesta);
                return fe;
            }
            else
            {
                string error = "Error al generar la factura. No se obtuvo CAE. Último mensaje: " + fe.Respuesta;
                Log.Instance.EscribirEnLog(error);

                // Cargar mensaje de error para devolverlo en el JSON
                fe.Respuesta = error;

                return fe;

                //Log.Instance.EscribirEnLog("Campos de FacturaXML pasados correctamente");
            }
        }

        public int EnviarFacturaMail(Factura f)
        {
            try
            {
                string destinatarios = f.mailCliente;
                if (string.IsNullOrEmpty(destinatarios))
                    return 0;

                String path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Facturas", f.empresa + f.numero + "_" + f.id + ".pdf");

                int i = this.GenerarImpresionPDF(f, path);

            }
            catch { }

        }


        private int GenerarImpresionPDF(Factura f, string pathGenerar)
        {
            var dbHelper = new DbHelper(_configuration);

            try
            {
                if (f.tipoComprobante == "Factura A" || f.tipoComprobante == "Recibo A")
                {

                    //datos del emisor
                    String razonSoc = String.Empty;
                    String direComer = String.Empty;
                    String condIVA = String.Empty;
                    String ingBrutos = String.Empty;
                    String fechaInicio = String.Empty;
                    String cuitEmpresa = String.Empty;
                    String nroFactura = String.Empty;
                    String tipoDoc = String.Empty;
                    String letraDoc = String.Empty;
                    String CodigoDoc = String.Empty;
                    String CAE = String.Empty;
                    String ptoVta = String.Empty;
                    String codBarra = String.Empty;
                    String fechaVto = string.Empty;
                    String cotizacionFecha = String.Empty;


                    var datosEmpresa = Factura.ObtenerDatosEmpresa(f.empresa, _configuration); // consigo los datos de la emp guardados en bd
                    if (datosEmpresa != null)
                    {
                        razonSoc = datosEmpresa.RazonSocial;
                        cuitEmpresa = datosEmpresa.Cuit;
                        ingBrutos = datosEmpresa.IngresosBrutos;
                        fechaInicio = datosEmpresa.FechaInicio;
                        condIVA = datosEmpresa.CondicionIVA;
                        direComer = datosEmpresa.Direccion;
                    }

                    //cuerpo
                    Factura facturaDatos = Factura.ObtenerDetalleFactura(f.id, _configuration); // traigo los datos de la fc

                    if (facturaDatos != null)
                    {
                        nroFactura = facturaDatos.numero;
                        CAE = facturaDatos.CAE ?? "-";
                        f.CAE = CAE;

                        ptoVta = facturaDatos.puntoVenta.ToString();
                        fechaVto = facturaDatos.fecha.AddDays(10).ToString("ddMMyyyy");

                        //codBarra = Factura.GenerarCodigoBarra(cuitEmpresa, ptoVta, CAE, fechaVto);

                        // Tipo y código documento
                        tipoDoc = "Factura A";
                        letraDoc = "A";
                        CodigoDoc = "Cod. 01";

                        // datos cliente
                        var cliente = Factura.ObtenerClienteFactura(f.id, _configuration);
                        if (cliente == null)
                            throw new Exception("No se encontraron datos del cliente para esta factura.");

                        string clienteRazonSocial = f.razonSocial;
                        string clienteCUIT = f.cuitCliente;
                        string clienteIVA = f.tipoCliente;
                        string clienteDireccion = f.Domicilio;


                        var articulos = Factura.ObtenerItemsFactura(f.id, _configuration);

                        if (articulos == null || articulos.Count == 0)
                            throw new Exception("No se encontraron artículos para esta factura.");

                        //  Articulos a DataTable
                        DataTable dtItems = new DataTable();
                        dtItems.Columns.Add("Descripcion");
                        dtItems.Columns.Add("Cantidad", typeof(decimal));
                        dtItems.Columns.Add("PrecioUnitario", typeof(decimal));
                        dtItems.Columns.Add("Subtotal", typeof(decimal));

                        foreach (var item in articulos)
                        {
                            dtItems.Rows.Add(item.Descripcion, item.Cantidad, item.PrecioUnitario, item.Total);
                        }

                        // Defino importes 
                        DataTable dtTotales = Factura.ObtenerTotalesFactura(f.id, _configuration);
                        DataRow dr = dtTotales.Rows[0];
                        ;
                        decimal iva21 = Convert.ToDecimal(dr["iva21"]);
                        decimal iva10 = Convert.ToDecimal(dr["iva10"]);
                        decimal noGravado = Convert.ToDecimal(dr["netoNoGrabado"]);
                        decimal subtotal = Convert.ToDecimal(dr["subtotal"]);
                        decimal total = Convert.ToDecimal(dr["total"]);

                        // codigo QR
                        string textQrCode = Factura.GenerarCadenaCodigoQr(f, cuitEmpresa);

                        QRCoder.QRCodeGenerator qRCodeGenerator = new QRCoder.QRCodeGenerator();
                        QRCoder.QRCodeData qRCodeData = qRCodeGenerator.CreateQrCode(textQrCode, QRCoder.QRCodeGenerator.ECCLevel.Q);
                        QRCoder.QRCode qRCode = new QRCoder.QRCode(qRCodeData);
                        System.Drawing.Bitmap bmp = qRCode.GetGraphic(7);

                        // Cargar QR como DataTable
                        DataTable dtCodigoQr = new DataTable();
                        dtCodigoQr.Columns.Add("Imagen", typeof(byte[]));

                        using (MemoryStream ms = new MemoryStream())
                        {
                            bmp.Save(ms, ImageFormat.Bmp);
                            DataRow row = dtCodigoQr.NewRow();
                            row["Imagen"] = ms.ToArray();
                            dtCodigoQr.Rows.Add(row);
                        }

                        string logo = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Facturas", f.id.ToString(), "Logo.jpg"); // logo de la empresa
                        DataTable dtImagen = new DataTable();
                        dtImagen.Columns.Add("Imagen", typeof(byte[]));
                        if (File.Exists(logo))
                        {
                            byte[] logoBytes = File.ReadAllBytes(logo);
                            dtImagen.Rows.Add(logoBytes);
                        }

                        LocalReport report = new LocalReport();
                        report.ReportPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Reportes", "FacturaR.rdlc");
                        report.EnableExternalImages = true;

                        report.DataSources.Clear();
                        report.DataSources.Add(new ReportDataSource("DetalleFactura", dtItems));
                        report.DataSources.Add(new ReportDataSource("TotalesFactura", dtTotales));
                        report.DataSources.Add(new ReportDataSource("dtImagen", dtImagen));
                        report.DataSources.Add(new ReportDataSource("dtCodigoQr", dtCodigoQr));

                        // Parámetros
                        report.SetParameters(new ReportParameter("ParamRazonSoc", razonSoc));
                        report.SetParameters(new ReportParameter("ParamCuitEmp", cuitEmpresa));
                        report.SetParameters(new ReportParameter("ParamCondIva", condIVA));
                        report.SetParameters(new ReportParameter("ParamDomComer", direComer));
                        report.SetParameters(new ReportParameter("ParamIngresosBrutos", ingBrutos));
                        report.SetParameters(new ReportParameter("ParamFechaIni", fechaInicio));
                        report.SetParameters(new ReportParameter("ParamNroFac", nroFactura));
                        report.SetParameters(new ReportParameter("ParamTipoDoc", tipoDoc));
                        report.SetParameters(new ReportParameter("ParamCodDoc", CodigoDoc));
                        report.SetParameters(new ReportParameter("ParamCAE", CAE));
                        report.SetParameters(new ReportParameter("ParamPtoVta", ptoVta));
                        report.SetParameters(new ReportParameter("ParamLetra", letraDoc));

                        // Cliente
                        report.SetParameters(new ReportParameter("ParamNombreCliente", f.razonSocial));
                        report.SetParameters(new ReportParameter("ParamCUITCliente", f.cuitCliente));
                        report.SetParameters(new ReportParameter("ParamIVACliente", f.tipoCliente));
                        report.SetParameters(new ReportParameter("ParamDomCliente", f.Domicilio));

                        // Totales
                        report.SetParameters(new ReportParameter("ParamSubtotal", subtotal.ToString("C")));
                        report.SetParameters(new ReportParameter("ParamIVA21", iva21.ToString("C")));
                        report.SetParameters(new ReportParameter("ParamIVA10", iva10.ToString("C")));
                        report.SetParameters(new ReportParameter("ParamNetoNoGravado", noGravado.ToString("C")));
                        report.SetParameters(new ReportParameter("ParamTotal", total.ToString("C")));

                        // Render PDF
                        Warning[] warnings;
                        string[] streams;
                        string mimeType, encoding, fileNameExtension;
                        byte[] pdfContent = report.Render("PDF", null, out mimeType, out encoding, out fileNameExtension, out streams, out warnings);

                        File.WriteAllBytes(pathGenerar, pdfContent);

                        return 1;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Instance.EscribirEnLog("Error en generacion de PDF. MSJ: " + ex.Message);
                return 0;
            }

            return 0;
        }
    }
}

