using System;
using System.ComponentModel.DataAnnotations;

namespace Soporte_averias.Models
{
	public class ProductoSeleccionadoViewModel
	{

		[Required(ErrorMessage ="Debe seleccionar un producto válido")]
		public int IdProducto { get; set; } // ID del producto
		public string NombreProducto { get; set; } // Nombre del producto
		public decimal PrecioUnitario { get; set; } // Precio unitario del producto
		public int Cantidad { get; set; } // Cantidad seleccionada
		public decimal MontoTotal => Cantidad * PrecioUnitario; // Calculado dinámicamente
	}
}
