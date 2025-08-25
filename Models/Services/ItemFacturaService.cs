//using Microsoft.Data.SqlClient;
//using QuierojugarService.Models.Entities;

//namespace QuierojugarService.Models.Services
//{
//    public class ItemFacturaService
//    {
//        private readonly DbHelper _dbHelper;

//        public ItemFacturaService(DbHelper dbHelper)
//        {
//            _dbHelper = dbHelper;
//        }

//        public int AgregarItemsFactura(List<ItemFactura> items, int facturaId, SqlTransaction transaction)
//        {
//            try
//            {
//                foreach (var item in items)
//                {
//                    var cmd = new SqlCommand(@"
//                        INSERT INTO items_facturas 
//                        (Factura, Articulo, descripcion, cantidad, precioUnitario, precioSinIva, porcentajeIva, 
//                         porcentajeIIBB, porcentajeOImp, costo, costoReal, costoImponible, descuento, total)
//                        VALUES
//                        (@Factura, @Articulo, @Descripcion, @Cantidad, @PrecioUnitario, @PrecioSinIva, @PorcentajeIva, 
//                         @PorcentajeIIBB, @PorcentajeOImp, @Costo, @CostoReal, @CostoImponible, @Descuento, @Total)");

//                    cmd.Parameters.AddWithValue("@Factura", facturaId);
//                    cmd.Parameters.AddWithValue("@Articulo", item.Articulo);
//                    cmd.Parameters.AddWithValue("@Descripcion", item.Descripcion ?? "");
//                    cmd.Parameters.AddWithValue("@Cantidad", item.Cantidad);
//                    cmd.Parameters.AddWithValue("@PrecioUnitario", item.PrecioUnitario);
//                    cmd.Parameters.AddWithValue("@PrecioSinIva", item.PrecioSinIva);
//                    cmd.Parameters.AddWithValue("@PorcentajeIva", item.PorcentajeIva);
//                    cmd.Parameters.AddWithValue("@PorcentajeIIBB", item.PorcentajeIIBB);
//                    cmd.Parameters.AddWithValue("@PorcentajeOImp", item.PorcentajeOImp);
//                    cmd.Parameters.AddWithValue("@Costo", item.Costo);
//                    cmd.Parameters.AddWithValue("@CostoReal", item.CostoReal);
//                    cmd.Parameters.AddWithValue("@CostoImponible", item.CostoImponible);
//                    cmd.Parameters.AddWithValue("@Descuento", item.Descuento);
//                    cmd.Parameters.AddWithValue("@Total", item.Total);

//                    cmd.Connection = transaction.Connection;
//                    cmd.Transaction = transaction;

//                    cmd.ExecuteNonQuery();
//                }

//                return 1;
//            }
//            catch (Exception ex)
//            {
//                Log.Instance.EscribirEnLog("Error al guardar ítems de factura: " + ex.Message);
//                return -1;
//            }
//        }
//    }
//}