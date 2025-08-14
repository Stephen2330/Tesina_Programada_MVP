using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;
using System.Linq;

namespace Soporte_averias.Models
{
	public class CasoProductosViewModel
	{
		public int IdCaso { get; set; } // ID del caso asociado

		// Lista de productos disponibles para selección (usado en un dropdown o tabla)
		public List<SelectListItem> ProductosDisponibles { get; set; } = new List<SelectListItem>();

		// Lista de productos seleccionados por el usuario
		public List<ProductoSeleccionadoViewModel> ProductosSeleccionados { get; set; } = new List<ProductoSeleccionadoViewModel>();

		[Display(Name = "Monto de Mano de Obra")]
		public decimal MontoManoObra { get; set; } // Monto de mano de obra

		// Monto total del servicio (calculado dinámicamente)
		public decimal MontoTotalServicio => ProductosSeleccionados.Sum(p => p.MontoTotal) + MontoManoObra;
	}
}
