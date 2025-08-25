using QuierojugarService.Models;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using WSAFIPFE;


namespace QuierojugarService.Models.Entities
{
    public class FacturaElectronica
    {
        public int EmpresaId { get; set; }
        public int SucursalId { get; set; }
        public int PuntoVenta { get; set; }
        public string TipoComprobante { get; set; }
        public string TipoCliente { get; set; } // Condición IVA
        public ClienteFactura Cliente { get; set; }
        public List<ItemFactura> Items { get; set; }

    }

    public class ClienteFactura
    {
        
        public string RazonSocial { get; set; }
        public string Domicilio { get; set; }
        public string? MailCliente { get; set; }
        public string DocNro { get; set; } // cuit cliente

        [JsonIgnore]
        public int FacturaId;
        [JsonIgnore]
        public string TipoCliente;
    }
    public class ItemFactura
    {
        public string Codigo { get; set; }
        public string Descripcion { get; set; }
        public decimal Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal PorcentajeIVA { get; set; }

        [JsonIgnore]
        public decimal Total { get; set; }



        // Falta área de nota de crédito 
    }
}
    

     
